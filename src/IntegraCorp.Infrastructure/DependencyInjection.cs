// =============================================================================
// DependencyInjection — “Composition root” da camada Infrastructure.
// Registra DbContext, opções de configuração e implementações das interfaces
// definidas em Application (inversão de dependência).
// =============================================================================
using IntegraCorp.Application.Abstractions;
using IntegraCorp.Infrastructure.Integration;
using IntegraCorp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IntegraCorp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // EF Core + SQL Server: connection string vem de appsettings ou variáveis de ambiente (Docker).
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        // IOptions<ErpSimulationOptions> — parâmetros do “ERP fake” (latência, taxa de falha) sem hardcode.
        services.Configure<ErpSimulationOptions>(configuration.GetSection(ErpSimulationOptions.SectionName));

        // Scoped = uma instância por requisição HTTP (DbContext também é scoped).
        services.AddScoped<IErpClient, SimulatedErpClient>();
        services.AddScoped<IOrderIntegrationService, OrderIntegrationService>();

        return services;
    }
}
