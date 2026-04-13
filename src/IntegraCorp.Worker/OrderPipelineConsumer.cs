// =============================================================================
// Consumidor RabbitMQ — padrão “integração assíncrona” da vaga:
// mensagem na fila → chama a API REST de mediação → ack / retry / DLQ.
//
// Fluxo resumido:
//   1) Deserializa o corpo JSON
//   2) POST /api/v1/integrations/orders com Idempotency-Key + CorrelationId
//   3) 2xx → BasicAck
//      5xx/timeout → incrementa RetryCount, republica na fila ou envia à DLQ
//      4xx (exceto conflitos tratados) → em geral ack + log (mensagem inválida)
// =============================================================================
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using IntegraCorp.Worker.Configuration;
using IntegraCorp.Worker.Metrics;
using IntegraCorp.Worker.Messages;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace IntegraCorp.Worker;

public sealed class OrderPipelineConsumer : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<OrderPipelineOptions> _options;
    private readonly ILogger<OrderPipelineConsumer> _logger;

    public OrderPipelineConsumer(
        IHttpClientFactory httpClientFactory,
        IOptions<OrderPipelineOptions> options,
        ILogger<OrderPipelineConsumer> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opt = _options.Value;
        var factory = new ConnectionFactory
        {
            HostName = opt.RabbitHostName,
            UserName = opt.RabbitUserName,
            Password = opt.RabbitPassword,
            DispatchConsumersAsync = true
        };

        // Aguarda o broker subir (Docker Compose sobe serviços em ordem variável).
        using var connection = await ConnectWithRetryAsync(factory, stoppingToken).ConfigureAwait(false);
        using var channel = connection.CreateModel();

        channel.QueueDeclare(opt.QueueName, durable: true, exclusive: false, autoDelete: false);
        channel.QueueDeclare(opt.DeadLetterQueueName, durable: true, exclusive: false, autoDelete: false);
        channel.BasicQos(0, prefetchCount: 1, global: false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += (_, ea) => HandleDeliveredAsync(channel, opt, ea, stoppingToken);

        channel.BasicConsume(opt.QueueName, autoAck: false, consumer);

        _logger.LogInformation(
            "Consumindo fila {Queue}. DLQ: {Dlq}. API: {Api}",
            opt.QueueName,
            opt.DeadLetterQueueName,
            opt.ApiBaseUrl);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // shutdown
        }
    }

    private async Task HandleDeliveredAsync(
        IModel channel,
        OrderPipelineOptions opt,
        BasicDeliverEventArgs ea,
        CancellationToken ct)
    {
        IntegrationOrderQueueMessage? message;
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.Span);
            message = JsonSerializer.Deserialize<IntegrationOrderQueueMessage>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "JSON inválido; descartando mensagem (ack).");
            WorkerMetrics.InvalidJson();
            channel.BasicAck(ea.DeliveryTag, multiple: false);
            return;
        }

        if (message is null || string.IsNullOrWhiteSpace(message.MessageId))
        {
            _logger.LogWarning("Mensagem sem messageId; ack.");
            WorkerMetrics.InvalidPayload();
            channel.BasicAck(ea.DeliveryTag, multiple: false);
            return;
        }

        var client = _httpClientFactory.CreateClient("IntegraCorpApi");
        var correlation = string.IsNullOrWhiteSpace(message.CorrelationId)
            ? Guid.NewGuid().ToString("N")
            : message.CorrelationId;

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/integrations/orders");
        request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlation);
        request.Headers.TryAddWithoutValidation("Idempotency-Key", message.MessageId);
        request.Content = JsonContent.Create(
            new
            {
                customerId = message.CustomerId,
                sku = message.Sku,
                quantity = message.Quantity
            });

        try
        {
            using var response = await client.SendAsync(request, ct).ConfigureAwait(false);
            var code = (int)response.StatusCode;

            if (code is >= 200 and < 300)
            {
                _logger.LogInformation(
                    "Pedido integrado com sucesso. MessageId={MessageId} HTTP={Code}",
                    message.MessageId,
                    code);
                WorkerMetrics.Success();
                channel.BasicAck(ea.DeliveryTag, multiple: false);
                return;
            }

            // 409 = idempotência com payload diferente — não adianta retry infinito.
            if (code == 409)
            {
                _logger.LogWarning(
                    "Conflito de idempotência (409) para MessageId={MessageId}. Encaminhando à DLQ.",
                    message.MessageId);
                PublishToDlq(channel, opt, message, reason: "http_409");
                WorkerMetrics.DeadLetter("http_409");
                channel.BasicAck(ea.DeliveryTag, multiple: false);
                return;
            }

            // 4xx restante: em geral payload/validação — não reprocessa automaticamente.
            if (code is >= 400 and < 500)
            {
                _logger.LogWarning(
                    "Erro cliente {Code} para MessageId={MessageId}. Encaminhando à DLQ.",
                    code,
                    message.MessageId);
                var r = $"http_{code}";
                PublishToDlq(channel, opt, message, reason: r);
                WorkerMetrics.DeadLetter(r);
                channel.BasicAck(ea.DeliveryTag, multiple: false);
                return;
            }

            // 5xx ou outros: trata como falha transitória do parceiro/API.
            _logger.LogWarning(
                "Falha HTTP {Code} para MessageId={MessageId}. Retry.",
                code,
                message.MessageId);
            RequeueOrDeadLetter(channel, opt, ea, message, reason: $"http_{code}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Falha de rede ao chamar API para MessageId {MessageId}", message.MessageId);
            RequeueOrDeadLetter(channel, opt, ea, message, reason: "network");
        }
    }

    private void RequeueOrDeadLetter(
        IModel channel,
        OrderPipelineOptions opt,
        BasicDeliverEventArgs ea,
        IntegrationOrderQueueMessage message,
        string reason)
    {
        message.RetryCount++;
        if (message.RetryCount >= opt.MaxMessageAttempts)
        {
            _logger.LogError(
                "Esgotado MaxMessageAttempts para MessageId={MessageId}. DLQ. Motivo={Reason}",
                message.MessageId,
                reason);
            var dlqReason = $"max_retries:{reason}";
            PublishToDlq(channel, opt, message, reason: dlqReason);
            WorkerMetrics.DeadLetter(dlqReason);
            channel.BasicAck(ea.DeliveryTag, multiple: false);
            return;
        }

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, JsonOptions));
        var props = channel.CreateBasicProperties();
        props.Persistent = true;
        props.Headers = new Dictionary<string, object> { ["x-last-failure"] = reason };

        channel.BasicPublish(
            exchange: string.Empty,
            routingKey: opt.QueueName,
            basicProperties: props,
            body: body);

        channel.BasicAck(ea.DeliveryTag, multiple: false);
        WorkerMetrics.Requeued();
        _logger.LogInformation(
            "Reenfileirado MessageId={MessageId} tentativa {Retry}",
            message.MessageId,
            message.RetryCount);
    }

    private void PublishToDlq(IModel channel, OrderPipelineOptions opt, IntegrationOrderQueueMessage message, string reason)
    {
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, JsonOptions));
        var props = channel.CreateBasicProperties();
        props.Persistent = true;
        props.Headers = new Dictionary<string, object> { ["x-failure-reason"] = reason };

        channel.BasicPublish(string.Empty, opt.DeadLetterQueueName, props, body);
    }

    private async Task<IConnection> ConnectWithRetryAsync(ConnectionFactory factory, CancellationToken stoppingToken)
    {
        const int maxAttempts = 30;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return factory.CreateConnection();
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                _logger.LogWarning(ex, "RabbitMQ indisponível ({Attempt}/{Max}). Nova tentativa em 2s...", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken).ConfigureAwait(false);
            }
        }

        throw new InvalidOperationException("Não foi possível conectar ao RabbitMQ após várias tentativas.");
    }
}
