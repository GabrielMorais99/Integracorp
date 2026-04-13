// =============================================================================
// GlobalExceptionHandler — Centraliza o mapeamento exceção → HTTP.
// Evita try/catch em todo controller e garante resposta JSON consistente (integração/API).
// =============================================================================
using IntegraCorp.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace IntegraCorp.Api.Exceptions;

public sealed class GlobalExceptionHandler(IHostEnvironment environment, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Requisição falhou: {Path}", httpContext.Request.Path);

        // Códigos HTTP escolhidos para refletir “quem falhou”:
        // 409 = regra de negócio do cliente (idempotência quebrada)
        // 502 = falha do sistema externo (ERP / parceiro) — padrão comum em BFF/integração
        // 500 = erro inesperado nosso
        var (status, title, detail) = exception switch
        {
            IdempotencyConflictException ex => (StatusCodes.Status409Conflict, "Conflito de idempotência", ex.Message),
            IntegrationPartnerException ex => (StatusCodes.Status502BadGateway, "Falha no parceiro de integração", ex.Message),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno", environment.IsDevelopment() ? exception.Message : "Ocorreu um erro inesperado.")
        };

        httpContext.Response.StatusCode = status;

        await httpContext.Response
            .WriteAsJsonAsync(
                new ProblemDetailsResponse(title, detail, httpContext.TraceIdentifier),
                cancellationToken)
            .ConfigureAwait(false);

        // true = “tratei a exceção”; o pipeline não propaga outro handler.
        return true;
    }

    private sealed record ProblemDetailsResponse(string Title, string Detail, string TraceId);
}
