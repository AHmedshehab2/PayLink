# Architecture quality analysis

**Draft for team review — one-page summary**

## Performance

The layered modular monolith avoids internal network hops and uses PostgreSQL for transactional writes. Payment risk checks, idempotency lookup, wallet ledger mutation, payment persistence, and outbox records run through the same application and database boundary. That supports correctness but makes database query count, lock duration, and indexes the main performance constraints. The project requirement is 100 payments/second for one minute; no load-test result is currently recorded, so that target is **unverified**. The simulated biller gateway returns immediately and is not representative of real biller latency.

The notification worker polls every 30 seconds in batches of 100. This is simple for a student deployment but adds delivery latency and polling load. A broker with separate consumers is the proposed next step. No throughput or latency numbers should be presented until measured with a repeatable workload and environment description.

## Availability

The API and PostgreSQL are single deployment components in the current Compose file. The database health check gates API startup, but there is no high-availability database, multi-instance API, broker, or automated production rollback. Provider failures are isolated from the payment transaction through persisted notifications and retries; however, production delivery, broker recovery, and database failover are not demonstrated. The current design is appropriate for local coursework, not evidence of production availability.

## Modifiability

Domain/Application/Infrastructure/API boundaries and Application repository/provider interfaces make it possible to substitute persistence and provider implementations. The notification sender is behind an interface, and payment state changes are centralized in the `Payment` entity. These are useful seams for tests and integrations.

The most important current limitation is that the `SimulatedBillerPaymentGateway` stands in for ElectroCo, AquaCo, and TopUpNet. A real adapter per biller and the ElectroCo v2 change are not present. The API exposes only a small number of routes, while account and wallet persistence/API wiring remains incomplete. The shared EF context also means data ownership is a convention rather than a hard boundary.

## Evidence still needed

- Run and record the required 100-payments/second load test, with software versions, host sizing, request mix, and results.
- Measure notification delivery delay and behavior during provider outage/recovery.
- Add and run CI coverage reporting for Domain; report the actual percentage.
- Demonstrate local deployment from a clean clone, health check, and rollback.
- Team-review these conclusions and revise them after the broker and biller integrations are implemented.
