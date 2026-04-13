// =============================================================================
// DesignTimeDbContextFactory — Usado apenas pelo CLI "dotnet ef migrations ...".
// Quando você roda migrations, não existe host web; o EF chama esta factory
// para criar o DbContext e gerar os arquivos em Persistence/Migrations.
// A connection string aqui pode ser a do seu SQL local (ajuste se necessário).
// =============================================================================
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IntegraCorp.Infrastructure.Persistence;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost,1433;Database=IntegraCorp;User Id=sa;Password=Your_password123;TrustServerCertificate=True;");
        return new AppDbContext(optionsBuilder.Options);
    }
}
