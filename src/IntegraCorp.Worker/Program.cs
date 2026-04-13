// =============================================================================
// Host genérico (Worker) — mesmo padrão usado em serviços Windows/Linux e containers.
// Registra opções, HttpClient com BaseUrl da API, consumidor RabbitMQ e métricas Prometheus.
// =============================================================================
using IntegraCorp.Worker;
using IntegraCorp.Worker.Configuration;
using IntegraCorp.Worker.Metrics;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<OrderPipelineOptions>(builder.Configuration.GetSection(OrderPipelineOptions.SectionName));

// Métricas em /metrics (porta MetricsPort) — deve iniciar antes do consumidor para o scrape não falhar.
builder.Services.AddHostedService<PrometheusMetricServerHostedService>();

builder.Services.AddHttpClient(
    "IntegraCorpApi",
    (sp, client) =>
    {
        var o = sp.GetRequiredService<IOptions<OrderPipelineOptions>>().Value;
        var baseUrl = o.ApiBaseUrl.TrimEnd('/') + "/";
        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromSeconds(60);
    });

builder.Services.AddHostedService<OrderPipelineConsumer>();

var host = builder.Build();
host.Run();
