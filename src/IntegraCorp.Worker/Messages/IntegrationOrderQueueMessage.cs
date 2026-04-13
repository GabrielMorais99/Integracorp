// =============================================================================
// Contrato JSON publicado na fila (produtor pode ser outro sistema ou script de teste).
// MessageId alimenta Idempotency-Key na API; RetryCount controla reprocessamento.
// =============================================================================
using System.Text.Json.Serialization;

namespace IntegraCorp.Worker.Messages;

public sealed class IntegrationOrderQueueMessage
{
    [JsonPropertyName("messageId")]
    public string MessageId { get; set; } = string.Empty;

    [JsonPropertyName("correlationId")]
    public string? CorrelationId { get; set; }

    [JsonPropertyName("customerId")]
    public string CustomerId { get; set; } = string.Empty;

    [JsonPropertyName("sku")]
    public string Sku { get; set; } = string.Empty;

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [JsonPropertyName("retryCount")]
    public int RetryCount { get; set; }
}
