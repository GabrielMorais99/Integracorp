// =============================================================================
// OrderIntegrationService — Caso de uso principal: “criar pedido via integração”.
// Orquestra: idempotência (evita duplicar efeito), chamada ao parceiro (IErpClient),
// auditoria no SQL e persistência da resposta para replays futuros.
//
// Fluxo (ASCII) — leia de cima para baixo:
//
//   [Cliente/API]  CreateOrderAsync(command, correlationId, idempotencyKey)
//        |
//        v
//   Idempotency-Key informada?
//        | sim
//        +---> Já existe registro (Key + Operation)?
//        |           | sim
//        |           +---> Hash do comando == RequestHash salvo?
//        |                     | sim ----> devolve ResponseJson (cache) [FIM sucesso replay]
//        |                     | nao ---> throw IdempotencyConflictException (409)
//        |           | nao
//        |           + (continua abaixo)
//        | nao
//        + (continua abaixo)
//        v
//   Chama IErpClient.SubmitOrderAsync ................. sucesso?
//        |                                                    |
//        | nao (IntegrationPartnerException)                | sim
//        v                                                    v
//   Audita Failed + rethrow (502)              Audita Success + grava Idempotency (se Key)
//                                                      + SaveChanges [FIM sucesso novo]
//
// =============================================================================
using System.Diagnostics;
using System.Text.Json;
using IntegraCorp.Application.Abstractions;
using IntegraCorp.Application.Exceptions;
using IntegraCorp.Application.Orders;
using IntegraCorp.Domain.Entities;
using IntegraCorp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IntegraCorp.Infrastructure.Integration;

public sealed class OrderIntegrationService(
    AppDbContext db,
    IErpClient erpClient,
    TimeProvider timeProvider,
    ILogger<OrderIntegrationService> logger) : IOrderIntegrationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<CreateOrderResult> CreateOrderAsync(
        CreateOrderCommand command,
        string correlationId,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        // Nome lógico da operação — usado na tabela de idempotência e em relatórios.
        var operation = "Order.Create";

        // Hash do payload: se o cliente reenviar a mesma Idempotency-Key com corpo diferente, detectamos conflito.
        var requestHash = RequestHash.Compute(command);
        var now = timeProvider.GetUtcNow();

        // --- Caminho idempotente: já processamos esta chave antes?
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await db.IdempotencyEntries
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Key == idempotencyKey && x.Operation == operation,
                    cancellationToken)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
                {
                    throw new IdempotencyConflictException(
                        "Chave de idempotência reutilizada com payload diferente.");
                }

                var cached = JsonSerializer.Deserialize<CreateOrderResult>(existing.ResponseJson, JsonOptions);
                if (cached is null)
                {
                    throw new InvalidOperationException("Cache de idempotência inválido.");
                }

                logger.LogInformation(
                    "Resposta reutilizada por idempotência {IdempotencyKey} para {CorrelationId}",
                    idempotencyKey,
                    correlationId);

                // Mesma resposta de antes, sem chamar o ERP de novo.
                return cached with { FromIdempotencyCache = true };
            }
        }

        var sw = Stopwatch.StartNew();
        try
        {
            // Chamada ao “ERP” (aqui simulado). Em produção seria HTTP real, fila, etc.
            var erpResult = await erpClient
                .SubmitOrderAsync(
                    new ErpOrderPayload(command.CustomerId, command.Sku, command.Quantity),
                    cancellationToken)
                .ConfigureAwait(false);

            sw.Stop();
            var result = new CreateOrderResult(erpResult.ErpOrderId, erpResult.Status, FromIdempotencyCache: false);

            // Auditoria de sucesso: prova para negócio/auditoria de que a integração completou.
            db.IntegrationAuditEntries.Add(
                new IntegrationAuditEntry
                {
                    Id = Guid.NewGuid(),
                    CorrelationId = correlationId,
                    Operation = operation,
                    Partner = "ERP",
                    Status = "Success",
                    RequestSummary = $"{command.CustomerId}/{command.Sku}x{command.Quantity}",
                    ResponseSummary = $"{erpResult.ErpOrderId}:{erpResult.Status}",
                    DurationMs = (int)sw.ElapsedMilliseconds,
                    CreatedAt = now
                });

            // Grava resultado idempotente para replays (TTL de 24h — ver ExpiresAt).
            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                db.IdempotencyEntries.Add(
                    new IdempotencyEntry
                    {
                        Id = Guid.NewGuid(),
                        Key = idempotencyKey,
                        Operation = operation,
                        RequestHash = requestHash,
                        ResponseJson = JsonSerializer.Serialize(result, JsonOptions),
                        CreatedAt = now,
                        ExpiresAt = now.AddHours(24)
                    });
            }

            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch (Exception ex) when (ex is IntegrationPartnerException or OperationCanceledException)
        {
            // Falha do parceiro ou cancelamento: ainda assim auditamos para operação saber “tentamos e falhou”.
            sw.Stop();
            db.IntegrationAuditEntries.Add(
                new IntegrationAuditEntry
                {
                    Id = Guid.NewGuid(),
                    CorrelationId = correlationId,
                    Operation = operation,
                    Partner = "ERP",
                    Status = ex is OperationCanceledException ? "Cancelled" : "Failed",
                    RequestSummary = $"{command.CustomerId}/{command.Sku}x{command.Quantity}",
                    ErrorDetail = ex.Message,
                    DurationMs = (int)sw.ElapsedMilliseconds,
                    CreatedAt = now
                });

            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            throw;
        }
    }
}
