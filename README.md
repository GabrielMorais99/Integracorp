# IntegraCorp

[![CI](https://github.com/GabrielMorais99/Integracorp/actions/workflows/ci.yml/badge.svg)](https://github.com/GabrielMorais99/Integracorp/actions/workflows/ci.yml) [![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)

Simulação de integração corporativa com um ERP em **.NET 8**. Um sistema legado publica pedidos numa fila, um worker consome e chama uma API de mediação, e a API fala com um ERP que falha de propósito de vez em quando. O objetivo é exercitar o que costuma dar errado em integração: mensagens repetidas, parceiro instável, payload inválido e falta de rastreio.

## Arquitetura

```mermaid
flowchart LR
    P[Publisher<br/>sistema legado] -->|integration.orders| Q[(RabbitMQ)]
    Q --> W[Worker]
    W -->|POST + Idempotency-Key<br/>+ X-Correlation-Id| A[API de mediação]
    A --> E[ERP simulado<br/>latência + 8% de falha]
    A --> DB[(SQL Server<br/>auditoria + idempotência)]
    W -->|5xx / rede: reenfileira| Q
    W -->|4xx, 409 ou tentativas esgotadas| D[(integration.orders.dlq)]
    W -.->|/metrics :9091| M[Prometheus]
    A -.->|/metrics :8080| M
```

## Decisões de projeto

| Problema | Como foi tratado |
|---|---|
| Mesma mensagem processada duas vezes | O worker envia o `MessageId` como `Idempotency-Key`. A API guarda a chave, o hash do payload e a resposta por 24h: repetição devolve a resposta salva sem chamar o ERP de novo. |
| Mesma chave com payload diferente | A API responde **409** e o worker manda direto para a DLQ, porque tentar de novo não resolveria. |
| ERP fora do ar ou lento | Erro 5xx ou de rede faz o worker republicar a mensagem com `RetryCount + 1`. Após 5 tentativas (`MaxMessageAttempts`), vai para a DLQ com o motivo no header `x-failure-reason`. |
| Mensagem inválida | JSON quebrado ou sem `messageId` é descartado com log e métrica. Outros 4xx vão para a DLQ. |
| Rastrear um pedido de ponta a ponta | `X-Correlation-Id` atravessa fila, worker e API, e fica nos logs (Serilog) e na tabela de auditoria. |
| Saber o que aconteceu com cada chamada ao ERP | Toda tentativa grava uma linha de auditoria com status (`Success`, `Failed`, `Cancelled`), duração e erro. |
| Acompanhar a saúde da fila | O contador `integracorp_worker_outcomes_total{outcome, reason}` separa sucesso, reenfileiramento, DLQ e inválidos. |

## Como rodar

Requer Docker. Para rodar fora do container, .NET 8 SDK.

```bash
docker compose up --build
```

| Recurso | URL |
|---------|-----|
| Swagger | http://localhost:8080/swagger |
| Health | http://localhost:8080/health |
| Métricas (API) | http://localhost:8080/metrics |
| Métricas (Worker) | http://localhost:9091/metrics |
| RabbitMQ UI | http://localhost:15672 (`guest` / `guest`) |

Com a stack no ar, publique pedidos de teste na fila e acompanhe o worker pelos logs e pela UI do RabbitMQ:

```bash
dotnet run --project src/IntegraCorp.Publisher -- --count 20
```

Para ver a DLQ em ação, aumente a taxa de falha do ERP simulado em `ErpSimulation:FailureRate` (padrão `0.08`) no `appsettings.json` da API.

Só a API, com o SQL Server à parte: `dotnet run --project src/IntegraCorp.Api`

## Estrutura

| Projeto | Papel |
|---|---|
| `IntegraCorp.Api` | REST versionada (`/api/v1/integrations/orders`), middleware de correlation id, tratamento global de exceções, Serilog, OpenTelemetry, Prometheus |
| `IntegraCorp.Application` | Contratos, comandos e exceções de negócio |
| `IntegraCorp.Domain` | Entidades de auditoria e idempotência |
| `IntegraCorp.Infrastructure` | EF Core, migrations, serviço de integração e ERP simulado |
| `IntegraCorp.Worker` | Consumidor RabbitMQ com retry, DLQ e métricas |
| `IntegraCorp.Publisher` | CLI que simula o sistema legado publicando pedidos |

## Licença

[MIT](LICENSE)
