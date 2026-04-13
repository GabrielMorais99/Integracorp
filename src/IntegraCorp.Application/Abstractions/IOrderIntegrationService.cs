// =============================================================================
// IOrderIntegrationService — Orquestra o caso de uso “pedido via integração”.
// correlationId e idempotencyKey vêm da camada HTTP mas são só metadados de rastreio.
// =============================================================================
using IntegraCorp.Application.Orders;

namespace IntegraCorp.Application.Abstractions;

public interface IOrderIntegrationService
{
    Task<CreateOrderResult> CreateOrderAsync(
        CreateOrderCommand command,
        string correlationId,
        string? idempotencyKey,
        CancellationToken cancellationToken);
}
