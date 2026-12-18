# ADR-0001: Architecture style

**Status:** Proposed; team review required  
**Date:** 18 December 2026

## Context

PayLink has accounts and wallets, biller catalog, payments, fees, notifications, audit, and reconciliation. Money operations need clear transaction boundaries. The team also needs to deliver and run the system locally in a short course project. The current repository is a .NET solution with Domain, Application, Infrastructure, API, and Tests projects, backed by one PostgreSQL database.

## Options

| Option | Benefits | Costs and risks |
|---|---|---|
| Layered/hexagonal modular monolith | One deployment and local database; domain and application ports can isolate integrations; transactions across payment and wallet state are straightforward. | Module boundaries can erode without ownership rules; one deployment scales as a unit. |
| Microservices from the start | Independent deploy/scale and stronger runtime boundaries. | Adds network failures, distributed transactions, service discovery, and deployment burden before the core workflows are stable. |
| Traditional layered monolith with direct Infrastructure calls | Simple structure and low setup cost. | Domain/application code can become coupled to EF and external protocols; harder to substitute adapters in tests. |

## Proposed decision

Use a **layered modular monolith with hexagonal boundaries**. Domain holds business invariants. Application owns use cases and ports. Infrastructure implements persistence and external adapters. API handles HTTP and hosting. Keep one deployable API and one PostgreSQL database for the course delivery; evolve notification dispatch and reconciliation through the separate communication ADR.

## Consequences

- The project structure already follows the proposed layers.
- Cross-module calls should use Application contracts, and each feature should own its tables and migrations by module.
- The current application does not yet have the required three real mock biller adapters; the simulated gateway is a placeholder.
- This ADR is a proposal until the team records approval and updates the decision status.
