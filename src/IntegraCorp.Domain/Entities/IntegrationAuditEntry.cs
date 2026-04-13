// =============================================================================
// IntegrationAuditEntry — Registro de auditoria por tentativa de integração.
// Guarda correlation, operação, parceiro, duração e resumo (sucesso ou falha).
// Útil para suporte, conformidade e reconciliação (“o que foi tentado quando?”).
// =============================================================================
namespace IntegraCorp.Domain.Entities;

public class IntegrationAuditEntry
{
    public Guid Id { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string Partner { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? RequestSummary { get; set; }
    public string? ResponseSummary { get; set; }
    public string? ErrorDetail { get; set; }
    public int DurationMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
