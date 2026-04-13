// =============================================================================
// Configuração do pipeline assíncrono: fila RabbitMQ + URL da IntegraCorp.Api.
// Ajuste via appsettings ou variáveis de ambiente (Docker: OrderPipeline__ApiBaseUrl).
// =============================================================================
namespace IntegraCorp.Worker.Configuration;

public sealed class OrderPipelineOptions
{
    public const string SectionName = "OrderPipeline";

    public string RabbitHostName { get; set; } = "localhost";
    public string RabbitUserName { get; set; } = "guest";
    public string RabbitPassword { get; set; } = "guest";

    /// <summary>Fila principal de pedidos a processar (integração assíncrona).</summary>
    public string QueueName { get; set; } = "integration.orders";

    /// <summary>Fila de mensagens “esgotadas” após várias tentativas (análise manual / reprocessamento).</summary>
    public string DeadLetterQueueName { get; set; } = "integration.orders.dlq";

    /// <summary>Base URL da API de mediação (ex.: http://localhost:5069 ou http://api:8080 no Docker).</summary>
    public string ApiBaseUrl { get; set; } = "http://localhost:5069/";

    /// <summary>Máximo de tentativas de negócio (republicar na fila após falha transitória).</summary>
    public int MaxMessageAttempts { get; set; } = 5;

    /// <summary>Porta do servidor Prometheus (/metrics). Use 0 para desligar.</summary>
    public int MetricsPort { get; set; } = 9091;
}
