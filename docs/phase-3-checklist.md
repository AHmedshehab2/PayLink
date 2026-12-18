# Phase 3 — Application Layer Checklist

**Team:** Ahmed, Sherif, Abo Bakr, Fares
**Last updated:** 18 December 2026

Use `[x]` only when implemented and checked, `[~]` while active, and `[ ]` when not started. This checklist tracks application workflows and their contracts; it does not replace tests or PR review.

## Foundation and catalog

- [x] **3.1 Application dependency injection** — `AddApplication` registers the backed catalog workflow; account and wallet handlers have separate opt-in registration methods until their Infrastructure ports are implemented.
- [x] **3.2 Biller catalog query** — Query, handler, and response DTO use a repository port; Infrastructure implements the port and API calls the handler. API build succeeds (17 Dec); automated tests remain.
- [x] **3.3 Catalog response includes active services and required input fields** — `/api/billers` now returns active services and structured required-field JSON (17 Dec); API build succeeds. Automated tests remain.

## Account and wallet workflows

- [x] **3.4 Registration and verification use cases** — Added Application commands/handlers, validation, password-hasher and user-repository ports; registration requests atomic customer+wallet persistence, verification is limited to active Admin/Support approvers and active Basic customers (17 Dec). Persistence/API adapters and automated tests remain.
- [x] **3.5 Wallet view and transaction history queries** — Added customer-scoped Application queries, DTOs, paging/validation, and ledger-derived balance calculation (17 Dec). Persistence adapter, authenticated API routes, and automated tests remain.
- [x] **3.6 Top-up commands** — Added Application command/handler for simulated-card and agent-cash top-ups, validation and actor checks; delegates successful credits to the domain wallet ledger operation (17 Dec). Card/persistence adapters, authenticated API route, idempotency policy, and automated tests remain.

## Bill payment workflows

- [x] **3.7 Bill inquiry query and validation** — Added active-service lookup, required-input validation, biller inquiry provider port, refusal/invalid-amount errors, and amount/fee/total response using the domain fee calculation (17 Dec). No wallet mutation is part of inquiry. Biller adapter, HTTP route, and automated tests remain.
- [x] **3.8 Payment command and idempotency** — Added inquiry-backed payment initiation, customer/agent and amount checks, daily-limit/risk-check ports, domain wallet hold, and an atomic idempotency repository contract (17 Dec). The Infrastructure transaction, fraud adapter, biller payment submission and result/callback workflow, API route, and automated tests remain.
- [x] **3.9 Payment history and status query** — Added customer-scoped paged history and reference lookup with chronological state and ledger actions, including pending/unknown states (FR-20 and payment status requirements; 17 Dec). Read adapter, authenticated API routes, support-role search, and automated tests remain.
- [x] **3.10 Refund request and decision workflows** — Added completed-payment refund requests and Support/Admin approval or rejection; approval credits the payment total through the wallet ledger, and both decisions require an atomic audit/persistence port (17 Dec). Persistence adapter, API routes, and automated tests remain.

## Supporting workflows and completion

- [~] **3.11 Fee, promotion, limit, fraud, and commission policies** — Latest `main` adds fee/promotion calculation, configurable daily limits, and idempotent agent commissions with service tests. A concrete fraud/risk checker and integration with the inquiry-backed payment workflow remain.
- [~] **3.12 Notification and audit ports/use cases** — Added notification dispatch/retry and audit recording use cases and repository/sender ports. Payment execution stores audit records and pending SMS/push notifications in its transaction; notification sender/repository adapters and post-commit dispatch remain.
- [~] **3.13 Reconciliation and daily totals queries** — Added settlement comparison and daily totals query handlers/DTOs/contracts. Settlement file parsing/import, repository implementation, operational API, and tests remain.
- [x] **3.14 Application validation and error mapping** — Added request validation in the new workflows and centralized API ProblemDetails mapping for validation, domain, not-found, conflict, forbidden, and upstream biller failures. Release build and API smoke test pass.
- [~] **3.15 Application workflow tests** — Latest `main` includes tests for fees, limits, commissions, system configuration, and biller service rules. Added focused notification failure/retry, audit append, settlement reconciliation, validation, and daily totals tests. All 35 current tests pass; tests for inquiry, payment, account/wallet, refund, and exception mapping remain; integration testing is tracked separately.

Phase 3 has the core workflows and contracts in place. Remaining work is primarily adapters, API wiring, and automated workflow coverage; those are tracked with Phase 4 and 3.15.
