# Phase 3 — Application Layer Checklist

**Team:** Ahmed, Sherif, Abo Bakr, Fares
**Last updated:** 17 December 2026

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

- [ ] **3.11 Fee, promotion, limit, fraud, and commission policies** — Keep business decisions in Application/domain contracts and configuration (FR-10–FR-14, FR-24).
- [ ] **3.12 Notification and audit ports/use cases** — Payment completion must not fail when notification delivery fails; record money movement and administrative actions (FR-23, FR-25).
- [ ] **3.13 Reconciliation and daily totals queries** — Produce discrepancies and biller-grouped operational totals (FR-26, FR-28).
- [ ] **3.14 Application validation and error mapping** — Consistent validation failures and domain error translation across implemented workflows.
- [ ] **3.15 Application workflow tests** — Unit tests for handlers, validation, and business orchestration; integration testing is tracked separately.
