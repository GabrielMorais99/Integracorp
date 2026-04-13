// =============================================================================
// IdempotencyConflictException — Cliente reutilizou Idempotency-Key com corpo diferente.
// Mapeada para HTTP 409 (Conflict) — regra de negócio violada, não bug interno.
// =============================================================================
namespace IntegraCorp.Application.Exceptions;

public sealed class IdempotencyConflictException : Exception
{
    public IdempotencyConflictException(string message)
        : base(message)
    {
    }
}
