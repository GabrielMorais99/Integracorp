// =============================================================================
// OrdersController — Camada HTTP (adaptador de entrada).
// Recebe JSON da API, lê headers (correlation, idempotência) e delega a regra
// de negócio para IOrderIntegrationService (camada Application/Infra).
// =============================================================================
using IntegraCorp.Api.Contracts;
using IntegraCorp.Api.Middleware;
using IntegraCorp.Application.Abstractions;
using IntegraCorp.Application.Orders;
using Microsoft.AspNetCore.Mvc;

namespace IntegraCorp.Api.Controllers;

[ApiController]
// Rota versionada: v1 deixa explícito evolução de contrato em integrações corporativas.
[Route("api/v1/integrations/[controller]")]
public sealed class OrdersController(IOrderIntegrationService orderIntegration) : ControllerBase
{
    /// <summary>Cria pedido mediado pelo ERP simulado (integração corporativa).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreateOrderResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<CreateOrderResult>> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        // CorrelationId veio do middleware (header X-Correlation-Id ou gerado) — rastreia toda a operação nos logs.
        var correlationId = HttpContext.GetRequiredCorrelationId();

        // Idempotency-Key (opcional): cliente pode repetir o POST com a mesma chave sem duplicar efeito no ERP.
        var idempotencyKey = Request.Headers["Idempotency-Key"].FirstOrDefault();

        // Converte o contrato HTTP (Request) no comando de aplicação (Command) — separação API vs domínio.
        var command = new CreateOrderCommand(request.CustomerId, request.Sku, request.Quantity);
        var result = await orderIntegration
            .CreateOrderAsync(command, correlationId, idempotencyKey, cancellationToken)
            .ConfigureAwait(false);

        return Ok(result);
    }
}
