// =============================================================================
// IntegraCorp.Publisher — utilitário de linha de comando para ENFILEIRAR pedidos.
// Simula um sistema legado/satélite publicando JSON na mesma fila que o Worker consome.
//
// Uso:
//   dotnet run --project src/IntegraCorp.Publisher
//   dotnet run -- --count 5
//
// Variáveis de ambiente (Docker): Rabbit__HostName=rabbitmq, etc.
// =============================================================================
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var rabbitSection = configuration.GetSection("Rabbit");
var hostName = rabbitSection["HostName"] ?? "localhost";
var userName = rabbitSection["UserName"] ?? "guest";
var password = rabbitSection["Password"] ?? "guest";
var queueName = rabbitSection["QueueName"] ?? "integration.orders";

var customerId = configuration["SampleMessage:CustomerId"] ?? "C-DEMO";
var sku = configuration["SampleMessage:Sku"] ?? "SKU-DEMO";
var quantity = configuration.GetValue("SampleMessage:Quantity", 3);

var count = 1;
for (var i = 0; i < args.Length - 1; i++)
{
    if (string.Equals(args[i], "--count", StringComparison.OrdinalIgnoreCase) && int.TryParse(args[i + 1], out var parsed))
    {
        count = parsed;
        break;
    }
}

Console.WriteLine($"Publicando {count} mensagem(ns) em {hostName}/{queueName}...");

var factory = new ConnectionFactory
{
    HostName = hostName,
    UserName = userName,
    Password = password
};

using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();
channel.QueueDeclare(queueName, durable: true, exclusive: false, autoDelete: false);

var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

for (var n = 0; n < count; n++)
{
    var messageId = $"pub-{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}-{n}-{Guid.NewGuid():N}";
    var payload = new
    {
        messageId,
        correlationId = (string?)$"corr-{n}",
        customerId,
        sku,
        quantity,
        retryCount = 0
    };

    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, jsonOptions));
    var props = channel.CreateBasicProperties();
    props.Persistent = true;
    props.MessageId = messageId;

    channel.BasicPublish(
        exchange: string.Empty,
        routingKey: queueName,
        basicProperties: props,
        body: body);

    Console.WriteLine($" OK messageId={messageId}");
}

Console.WriteLine("Concluído. O Worker deve consumir e chamar a IntegraCorp.Api.");
