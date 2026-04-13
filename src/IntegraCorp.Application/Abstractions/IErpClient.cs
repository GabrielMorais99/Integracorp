// =============================================================================
// IErpClient — Abstração do sistema parceiro (ERP). A API não conhece HTTP real;
// só chama esta interface. Troca fácil: simulador → cliente REST real.
// =============================================================================
namespace IntegraCorp.Application.Abstractions;

public interface IErpClient
{
    Task<ErpSubmitResult> SubmitOrderAsync(ErpOrderPayload payload, CancellationToken cancellationToken);
}

public sealed record ErpOrderPayload(string CustomerId, string Sku, int Quantity);

public sealed record ErpSubmitResult(string ErpOrderId, string Status);
