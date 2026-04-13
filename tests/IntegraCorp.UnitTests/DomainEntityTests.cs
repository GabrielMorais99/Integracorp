// =============================================================================
// Testes de exemplo — validam comportamento mínimo das entidades (CI).
// Em um projeto maior, haveria testes de integração (API + SQL + Testcontainers).
// =============================================================================
using IntegraCorp.Domain.Entities;

namespace IntegraCorp.UnitTests;

public sealed class DomainEntityTests
{
    [Fact]
    public void IntegrationAuditEntry_pode_ser_instanciada()
    {
        var entry = new IntegrationAuditEntry
        {
            Id = Guid.NewGuid(),
            CorrelationId = "abc",
            Operation = "Order.Create",
            Partner = "ERP",
            Status = "Success",
            CreatedAt = DateTimeOffset.UtcNow
        };

        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal("Order.Create", entry.Operation);
    }
}
