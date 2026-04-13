// =============================================================================
// CreateOrderResult — Saída da integração após sucesso (ou replay idempotente).
// FromIdempotencyCache indica se veio do banco sem chamar o ERP de novo.
// =============================================================================
namespace IntegraCorp.Application.Orders;

public sealed record CreateOrderResult(
    string ErpOrderId,
    string Status,
    bool FromIdempotencyCache);
