// =============================================================================
// Sobe um servidor HTTP mínimo só para /metrics (sem Kestrel completo).
// Desative com OrderPipeline:MetricsPort = 0 (ou negativo).
// =============================================================================
using IntegraCorp.Worker.Configuration;
using Microsoft.Extensions.Options;
using Prometheus;

namespace IntegraCorp.Worker.Metrics;

internal sealed class PrometheusMetricServerHostedService : IHostedService, IDisposable
{
    private readonly IOptions<OrderPipelineOptions> _options;
    private readonly ILogger<PrometheusMetricServerHostedService> _logger;
    private MetricServer? _server;

    public PrometheusMetricServerHostedService(
        IOptions<OrderPipelineOptions> options,
        ILogger<PrometheusMetricServerHostedService> logger)
    {
        _options = options;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var port = _options.Value.MetricsPort;
        if (port <= 0)
        {
            _logger.LogInformation("Métricas Prometheus desligadas (MetricsPort <= 0).");
            return Task.CompletedTask;
        }

        _server = new MetricServer(port);
        _server.Start();
        _logger.LogInformation(
            "Prometheus: endpoint http://0.0.0.0:{Port}/metrics (scrape no Grafana).",
            port);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _server?.Stop();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _server?.Dispose();
    }
}
