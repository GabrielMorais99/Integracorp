// =============================================================================
// Extensões sobre HttpContext — pequenos helpers para não repetir código nos controllers.
// =============================================================================
namespace IntegraCorp.Api.Middleware;

public static class HttpContextExtensions
{
    /// <summary>
    /// Obtém o CorrelationId definido pelo <see cref="CorrelationIdMiddleware"/>.
    /// Fallback com GUID evita null em cenários atípicos (ex.: teste sem o middleware).
    /// </summary>
    public static string GetRequiredCorrelationId(this HttpContext context)
    {
        if (context.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var value) && value is string id && !string.IsNullOrWhiteSpace(id))
        {
            return id;
        }

        return Guid.NewGuid().ToString("N");
    }
}
