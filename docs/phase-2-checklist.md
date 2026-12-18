# Phase 2 Delivery Checklist

**Deadline:** 18 December 2026
**Team:** Ahmed, Sherif, Abo Bakr, Fares
**Last updated:** 18 December 2026

> This checklist began as a Phase 2 planning snapshot and contains historical tasks that no longer reflect the repository. Use [`phase-2-grading-map.md`](phase-2-grading-map.md) for the current evidence-based status; keep this file as the original team task allocation unless the team reviews and reconciles every row.

Use `[x]` only when the work is implemented and checked. Use `[~]` for work in progress. Add a short note and date when changing a task's status. This checklist tracks implementation; it does not replace commit history, test output, or submission evidence.

## Status key

- `[ ]` Not started
- `[~]` In progress
- `[x]` Done and checked

## 1. Core system

- [x] **1.1 Payment lifecycle domain model** — Ahmed — Added lifecycle transitions and amount validation in `src/PayLink.Domain/Payments/Payment.cs` and `PaymentStatus.cs`. Domain project build succeeded on 14 Dec; automated tests still needed.
- [x] **1.2 Ledger-based wallet domain model** — Ahmed — Added ledger entries, derived available/held balances, hold/release/capture/refund operations in `src/PayLink.Domain/Wallet/`. Domain project build succeeded on 14 Dec; automated tests and persistence still needed.
- [~] **1.3 Wallet persistence and database schema/migrations (10+ tables)** — Abo Bakr
- [~] **1.4 Account registration, verification, wallet view, top-up, history APIs** — Abo Bakr
- [~] **1.5 Payment application service, idempotency, and payment API** — Ahmed — Idempotent create/replay service, EF Core store, unique customer/key index, and `POST /payments` response handling are implemented. Wallet/biller processing and runtime migration setup remain.
- [ ] **1.6 Biller catalog API and configurable catalog** — Fares
- [ ] **1.7 Fee rules, promotions, limits, and commissions** — Fares
- [ ] **1.8 ElectroCo, AquaCo, and TopUpNet mock integrations** — Fares
- [ ] **1.9 Apply ElectroCo v2 (renamed fields, piasters, request signing)** — Ahmed
- [ ] **1.10 Notifications with retry and undelivered state** — Sherif
- [ ] **1.11 Reconciliation report and event-driven/service split in Docker Compose** — Sherif
- [ ] **1.12 OpenAPI documentation for at least 20 REST endpoints** — Ahmed + Fares

## 2. Required tests and evidence

- [ ] **2.1 Unit tests for payment transitions and wallet ledger rules** — Ahmed
- [ ] **2.2 API/database integration tests** — Abo Bakr
- [~] **2.3 Hard case: duplicate payment request produces one charge** — Ahmed — Service-level retry/concurrency tests and HTTP retry/conflict tests pass; verify one wallet debit and biller call when payment orchestration is implemented.
- [ ] **2.4 Hard case: 12-second ElectroCo response leaves payment Unknown and funds held** — Ahmed + Fares
- [ ] **2.5 Hard case: AquaCo refusal fails payment, releases hold, and sends clear notice** — Fares + Sherif
- [ ] **2.6 Hard case: concurrent payments cannot create a negative balance** — Abo Bakr
- [ ] **2.7 Hard case: SMS outage does not fail payment; retries then marks undelivered** — Sherif
- [ ] **2.8 Hard case: duplicate TopUpNet success callback is ignored and logged** — Fares + Sherif
- [ ] **2.9 Hard case: settlement mismatch is flagged for support** — Sherif
- [ ] **2.10 Hard case: adding a biller changes only integration/configuration** — Fares
- [ ] **2.11 TDD commit evidence for at least three features (failing test → implementation → cleanup)** — All; Ahmed coordinates
- [ ] **2.12 Domain logic line coverage above 70%, reported by CI** — Abo Bakr + all feature owners

## 3. Architecture and patterns

- [ ] **3.1 ADR: architecture style, with at least two options and trade-offs** — Ahmed
- [ ] **3.2 ADR: module communication, with at least two options and trade-offs** — Sherif
- [ ] **3.3 ADR: data ownership, with at least two options and trade-offs** — Abo Bakr
- [ ] **3.4 One-page performance, availability, and modifiability analysis** — Ahmed + Sherif
- [ ] **3.5 Document five design patterns and map each to repository folders** — Fares coordinates; each owner documents patterns used in their work
- [ ] **3.6 For each pattern, record problem, before code, AI prompt/answer, critique, and final code** — All pattern owners

## 4. Pipeline, deployment, and submission

- [ ] **4.1 Docker Compose runs API, database, three mock billers, and event-driven components** — Abo Bakr + Sherif
- [ ] **4.2 CI builds, lints, tests, reports coverage, and builds images on every push** — Abo Bakr
- [ ] **4.3 Main-branch local deployment, health check, and documented rollback** — Abo Bakr
- [ ] **4.4 Deployment comparison: local plus two cloud options (cost, scaling, risk)** — Abo Bakr
- [ ] **4.5 Final report (maximum 15 pages)** — Ahmed + Sherif
- [ ] **4.6 README lets a new user start the system with two commands** — Ahmed
- [ ] **4.7 Add at least five new Phase 2 prompt-log entries, including five rejected/fixed suggestions and reasons** — All; Sherif coordinates
- [ ] **4.8 Eight-minute demo: successful bill payment, failed payment/refund, pipeline deployment** — All; Fares coordinates
- [ ] **4.9 Final clean-start review, `final` tag, and PDF submission** — Ahmed

## 5. Historical next actions (14 December snapshot)

1. Ahmed: add payment and wallet domain-rule tests, connect the payment API to wallet/biller orchestration, and preserve red/green/refactor commits as TDD evidence.
2. Abo Bakr: implement database persistence and migrations, then connect the wallet model.
3. Fares: implement biller catalog, fee rules, and mock biller adapters against agreed interfaces.
4. Sherif: implement notifications/retries and draft the event-driven Notifications/Reconciliation ADR and flow.
5. Ahmed: coordinate module interfaces and integrate working pull requests daily.
