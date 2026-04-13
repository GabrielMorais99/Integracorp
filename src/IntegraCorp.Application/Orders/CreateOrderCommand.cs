// =============================================================================
// CreateOrderCommand — Entrada da regra de negócio (camada Application).
// Independente de HTTP: o mesmo comando pode vir de API, fila ou job batch.
// =============================================================================
namespace IntegraCorp.Application.Orders;

public sealed record CreateOrderCommand(
    string CustomerId,
    string Sku,
    int Quantity);
