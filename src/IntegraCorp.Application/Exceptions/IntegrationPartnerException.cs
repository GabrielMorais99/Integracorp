// =============================================================================
// IntegrationPartnerException — Falha atribuível ao sistema externo (ERP/parceiro).
// Mapeada para HTTP 502 no GlobalExceptionHandler (Bad Gateway).
// =============================================================================
namespace IntegraCorp.Application.Exceptions;

public sealed class IntegrationPartnerException : Exception
{
    public IntegrationPartnerException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
