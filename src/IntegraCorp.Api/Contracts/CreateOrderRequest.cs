// =============================================================================
// CreateOrderRequest — Contrato da API (entrada HTTP).
// DataAnnotations habilitam validação automática com [ApiController].
// =============================================================================
using System.ComponentModel.DataAnnotations;

namespace IntegraCorp.Api.Contracts;

public sealed class CreateOrderRequest
{
    [Required]
    [MaxLength(64)]
    public string CustomerId { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string Sku { get; set; } = string.Empty;

    [Range(1, 1_000_000)]
    public int Quantity { get; set; }
}
