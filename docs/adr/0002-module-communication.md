# ADR-0002: Module communication and asynchronous work

**Status:** Proposed; team review and implementation required  
**Date:** 18 December 2026

## Context

Payment completion must not depend on notification provider availability. Settlement imports and reconciliation can be slow and should be retried independently. The current payment repository writes notification rows in the payment transaction, then a hosted worker polls the database every 30 seconds. Reconciliation currently runs synchronously in the API request. Compose has no broker or independent worker service.

## Options

| Option | Benefits | Costs and risks |
|---|---|---|
| Synchronous in-process calls | Few moving parts, simple local debugging. | A slow or unavailable consumer can hold up the request; retries and delivery state become entangled with business operations. |
| Database outbox polling | Atomic write with the business transaction; no broker required; durable retry source. | Polling adds latency and database load; concurrent workers need leasing/claiming to avoid duplicate work. It is not the event-bus evolution requested by the brief on its own. |
| Transactional outbox plus RabbitMQ event bus and worker services | Durable event publication; workers scale independently; explicit retry/dead-letter handling; meets the brief's broker/event-bus direction. | Adds broker operations, message contracts, idempotent consumers, and more Compose/CI work. |

## Proposed decision

Keep the transactional database outbox as the source of truth and publish events through **RabbitMQ** to separate Notification and Reconciliation consumers. Consumers must be idempotent. A broker outage must leave messages in the outbox and must not roll back a completed payment. Reconciliation requests should be acknowledged only after durable publication; results and discrepancies remain persisted in PostgreSQL.

## Consequences and gap

- The existing notification outbox and polling worker are a useful first step, but they do not satisfy the required broker/event-bus evolution by themselves.
- Reconciliation is currently synchronous, so it needs a queued command, worker, and result status.
- Add the broker and worker services to Compose, health checks, and CI; document retry and dead-letter behavior.
- This proposal needs team approval before claiming it as an accepted ADR.
