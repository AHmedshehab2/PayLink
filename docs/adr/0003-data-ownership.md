# ADR-0003: Data ownership

**Status:** Proposed; team review required  
**Date:** 18 December 2026

## Context

Payments touch payment state, wallet holds, ledger entries, commissions, audit records, and notification outbox entries. Atomicity matters for money movement. The current implementation uses one PostgreSQL database and an EF Core `PayLinkDbContext` with entities from multiple workflows.

## Options

| Option | Benefits | Costs and risks |
|---|---|---|
| Shared database with module-owned tables | Preserves local ACID transactions for payment/wallet and outbox; simplest for this project; clear module ownership can be enforced in code. | A shared context can blur ownership; modules can couple through direct table access. |
| Separate schema per module in one PostgreSQL instance | Stronger naming and ownership boundary while retaining one database server. | Cross-schema migrations and transactional joins still need coordination; more configuration. |
| Separate database per service | Strong isolation and independent scaling/deployment. | Cross-service payment/wallet operations become distributed workflows; high setup and consistency burden. |

## Proposed decision

Use a **shared PostgreSQL database with explicit module ownership of tables and repository ports** for this course system. Payment owns payment/state history; Wallet owns wallets, holds, top-ups, and ledger entries; Notifications owns notification/outbox state; Reconciliation owns settlement files and discrepancies; Audit owns append-only audit records. A transaction may include multiple owned tables only through the application workflow responsible for that business operation.

## Consequences

- Keep EF mappings/repositories close to their owning Infrastructure module and avoid direct cross-module writes.
- Payment completion may atomically persist payment, wallet ledger, audit, and notification outbox data.
- The current single `PayLinkDbContext` is a pragmatic implementation but does not yet enforce these ownership boundaries. Document any cross-module query as read-only.
- This proposal needs team review and should be aligned with the ER diagram before acceptance.
