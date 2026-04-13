# IntegraCorp

Portfólio **.NET 8** simulando **integração corporativa**: API de mediação (idempotência, auditoria, ERP simulado), **Worker** com **RabbitMQ** (retry/DLQ), **Prometheus**, **OpenTelemetry**, **Docker** e **CI**.

## Início rápido

```bash
# Stack completa (SQL + RabbitMQ + API + Worker)
docker compose up --build
```

| Recurso | URL |
|---------|-----|
| Swagger | http://localhost:8080/swagger |
| Health | http://localhost:8080/health |
| Métricas (API) | http://localhost:8080/metrics |
| Métricas (Worker) | http://localhost:9091/metrics |
| RabbitMQ UI | http://localhost:15672 (`guest` / `guest`) |

Só a API (SQL à parte): `dotnet run --project src/IntegraCorp.Api`

## Projetos

- **IntegraCorp.Api** — REST, EF Core, Serilog, OTel, Prometheus  
- **IntegraCorp.Worker** — consumidor de fila + métricas  
- **IntegraCorp.Publisher** — CLI para publicar mensagens de teste na fila  

## Licença

Uso educacional / portfólio.
