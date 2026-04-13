// =============================================================================
// AppDbContext — Contexto EF Core: mapeia entidades de domínio para tabelas SQL Server.
// OnModelCreating define tipos, tamanhos de coluna e índices (performance + unicidade).
// =============================================================================
using IntegraCorp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IntegraCorp.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<IntegrationAuditEntry> IntegrationAuditEntries => Set<IntegrationAuditEntry>();
    public DbSet<IdempotencyEntry> IdempotencyEntries => Set<IdempotencyEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Trilha de auditoria por requisição/operação (integrações corporativas).
        modelBuilder.Entity<IntegrationAuditEntry>(e =>
        {
            e.ToTable("IntegrationAuditEntries");
            e.HasKey(x => x.Id);
            e.Property(x => x.CorrelationId).HasMaxLength(64).IsRequired();
            e.Property(x => x.Operation).HasMaxLength(128).IsRequired();
            e.Property(x => x.Partner).HasMaxLength(64).IsRequired();
            e.Property(x => x.Status).HasMaxLength(32).IsRequired();
            e.Property(x => x.RequestSummary).HasMaxLength(2000);
            e.Property(x => x.ResponseSummary).HasMaxLength(2000);
            e.Property(x => x.ErrorDetail).HasMaxLength(4000);
            e.HasIndex(x => x.CorrelationId);
            e.HasIndex(x => x.CreatedAt);
        });

        // Armazena respostas idempotentes (evita reexecutar efeito colateral no parceiro).
        modelBuilder.Entity<IdempotencyEntry>(e =>
        {
            e.ToTable("IdempotencyEntries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Key).HasMaxLength(128).IsRequired();
            e.Property(x => x.Operation).HasMaxLength(128).IsRequired();
            e.Property(x => x.RequestHash).HasMaxLength(128).IsRequired();
            e.HasIndex(x => new { x.Key, x.Operation }).IsUnique();
            e.HasIndex(x => x.ExpiresAt);
        });
    }
}
