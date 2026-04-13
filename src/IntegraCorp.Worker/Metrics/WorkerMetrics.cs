// =============================================================================
// Métricas Prometheus (prometheus-net) — expostas no MetricServer (porta configurável).
// Use no Grafana: taxa de sucesso vs DLQ vs reenfileiramento; label "reason" em DLQs.
// =============================================================================
namespace IntegraCorp.Worker.Metrics;

internal static class WorkerMetrics
{
    private static readonly Prometheus.Counter Outcomes = Prometheus.Metrics.CreateCounter(
        "integracorp_worker_outcomes_total",
        "Resultado do processamento de cada mensagem da fila de integração.",
        new Prometheus.CounterConfiguration { LabelNames = new[] { "outcome", "reason" } });

    public static void Success() =>
        Outcomes.WithLabels("success", "none").Inc();

    public static void InvalidJson() =>
        Outcomes.WithLabels("invalid", "bad_json").Inc();

    public static void InvalidPayload() =>
        Outcomes.WithLabels("invalid", "missing_message_id").Inc();

    public static void Requeued() =>
        Outcomes.WithLabels("requeued", "transient_failure").Inc();

    public static void DeadLetter(string reason) =>
        Outcomes.WithLabels("dlq", reason).Inc();
}
