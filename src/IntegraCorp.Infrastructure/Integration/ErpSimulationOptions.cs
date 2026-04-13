// =============================================================================
// ErpSimulationOptions — Configuração do cliente ERP simulado (appsettings: ErpSimulation).
// Ajuste FailureRate para ver mais ou menos erros 502 durante testes.
// =============================================================================
namespace IntegraCorp.Infrastructure.Integration;

public sealed class ErpSimulationOptions
{
    public const string SectionName = "ErpSimulation";

    /// <summary>Probabilidade de falha em cada chamada (0.0 a 1.0).</summary>
    public double FailureRate { get; set; } = 0.08;

    /// <summary>Latência base em ms; o código ainda soma jitter.</summary>
    public int BaseLatencyMs { get; set; } = 45;
}
