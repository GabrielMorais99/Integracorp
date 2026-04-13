// =============================================================================
// CorrelationIdMiddleware — Propaga um ID único por requisição.
// Em integrações, isso liga: log da API → log do worker → trace no APM,
// facilitando achar “o que aconteceu com o pedido X”.
// =============================================================================
using Serilog.Context;

namespace IntegraCorp.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";
    public const string ItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        // Se o cliente já enviou o header, reutilizamos (ex.: gateway upstream gerou o ID).
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N");
        }

        // Garante que a resposta também carrega o mesmo ID (útil para suporte reproduzir o fluxo).
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        // Disponível para controllers e outros middlewares no mesmo request.
        context.Items[ItemKey] = correlationId;

        // Serilog: todas as linhas de log dentro deste bloco incluem CorrelationId automaticamente.
        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context).ConfigureAwait(false);
        }
    }
}
