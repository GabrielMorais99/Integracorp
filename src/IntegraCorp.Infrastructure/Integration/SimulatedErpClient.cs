// =============================================================================
// SimulatedErpClient — Substitui um ERP real em desenvolvimento/portfólio.
// Introduz latência variável e falhas aleatórias para exercitar retries,
// logs e HTTP 502 no fluxo completo (comportamento típico de integração).
// =============================================================================
using IntegraCorp.Application.Abstractions;
using IntegraCorp.Application.Exceptions;
using Microsoft.Extensions.Options;

namespace IntegraCorp.Infrastructure.Integration;

public sealed class SimulatedErpClient(IOptions<ErpSimulationOptions> options) : IErpClient
{
    private readonly ErpSimulationOptions _options = options.Value;

    public async Task<ErpSubmitResult> SubmitOrderAsync(ErpOrderPayload payload, CancellationToken cancellationToken)
    {
        // Simula tempo de rede + processamento no ERP (não determinístico).
        var jitter = Random.Shared.Next(15, 90);
        await Task.Delay(_options.BaseLatencyMs + jitter, cancellationToken).ConfigureAwait(false);

        // Simula indisponibilidade transitória (como timeout/503 do parceiro).
        if (Random.Shared.NextDouble() < _options.FailureRate)
        {
            throw new IntegrationPartnerException("ERP simulado retornou indisponibilidade temporária.");
        }

        var erpOrderId = $"ERP-{Guid.NewGuid():N}"[..16];
        return new ErpSubmitResult(erpOrderId, "Accepted");
    }
}
