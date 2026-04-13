// =============================================================================
// IdempotencyEntry — Cache do resultado de uma operação por chave lógica.
// Key + Operation são únicos; RequestHash garante que o corpo não mudou.
// ResponseJson guarda a resposta serializada para devolver igual em retries.
// =============================================================================
namespace IntegraCorp.Domain.Entities;

public class IdempotencyEntry
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
