// =============================================================================
// Program.cs — Ponto de entrada da API (host ASP.NET Core).
// Aqui você configura: logging (Serilog), DI, observabilidade (OpenTelemetry,
// Prometheus), pipeline HTTP (middlewares na ordem correta) e migrations.
// =============================================================================
using IntegraCorp.Api.Exceptions;
using IntegraCorp.Api.Middleware;
using IntegraCorp.Infrastructure;
using IntegraCorp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Instrumentation.AspNetCore;
using OpenTelemetry.Instrumentation.Http;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Prometheus;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// --- Logging: Serilog lê appsettings.json + enriquece com propriedades do LogContext
// (ex.: CorrelationId definido no middleware).
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// TimeProvider: abstração de relógio (útil para testes e para timestamps consistentes na camada de integração).
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Registra EF Core, DbContext, clientes de integração e serviços de aplicação (Infrastructure).
builder.Services.AddInfrastructure(builder.Configuration);

// OpenTelemetry — tracing distribuído: instrumenta requisições HTTP entrantes e chamadas HttpClient.
// Em Development também exporta para o console (visível no docker logs / terminal).
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService(serviceName: "IntegraCorp.Api", serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString()))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        if (builder.Environment.IsDevelopment())
        {
            tracing.AddConsoleExporter();
        }
    });

// Tratamento global de exceções (IExceptionHandler) — respostas JSON padronizadas por tipo de erro.
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Health check que valida se o SQL Server responde via EF (útil para Kubernetes/Docker).
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

// HttpClient factory — preparado para futuras integrações HTTP reais (ERP, WMS, etc.).
builder.Services.AddHttpClient();

var app = builder.Build();

// Aplica migrations pendentes na subida (evita “subir API sem banco atualizado”).
await ApplyDatabaseMigrationsAsync(app);

// Ordem do pipeline importa: o que está “por fora” envolve o que está “por dentro”.
app.UseExceptionHandler();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    // Injeta CorrelationId no contexto de diagnóstico do Serilog para cada linha de log da requisição.
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set(
            "CorrelationId",
            httpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var id) ? id : null);
    };
});

app.UseRouting();

// Métricas HTTP no formato Prometheus (endpoint /metrics).
app.UseHttpMetrics();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "IntegraCorp Mediation API v1");
    });
}

app.MapControllers();
app.MapHealthChecks("/health");
app.MapMetrics("/metrics");

await app.RunAsync();

// --- Migrations com retry: no Docker o SQL pode aceitar conexão alguns segundos depois da API.
static async Task ApplyDatabaseMigrationsAsync(WebApplication application)
{
    using var scope = application.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Database");

    const int maxAttempts = 15;
    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            await db.Database.MigrateAsync().ConfigureAwait(false);
            return;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            logger.LogWarning(
                ex,
                "Falha ao aplicar migrations (tentativa {Attempt}/{Max}). Aguardando SQL Server...",
                attempt,
                maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        }
    }
}
