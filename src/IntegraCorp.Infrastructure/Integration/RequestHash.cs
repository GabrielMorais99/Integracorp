// =============================================================================
// RequestHash — Gera impressão digital estável do comando (idempotência).
// Mesmo comando serializado em JSON Web → mesmo hash → mesmo efeito esperado.
// =============================================================================
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegraCorp.Application.Orders;

namespace IntegraCorp.Infrastructure.Integration;

internal static class RequestHash
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string Compute(CreateOrderCommand command)
    {
        var payload = JsonSerializer.Serialize(command, JsonOptions);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes);
    }
}
