# PayLink Requirements

**Status:** Draft for team review  
**Version:** 0.1  
**Last updated:** 24 November 2026  
**Project stack:** C#, ASP.NET Core, .NET 10, PostgreSQL, Entity Framework Core, xUnit, Docker Compose, GitHub Actions

## 1. Project summary

PayLink is a backend for paying electricity, water, mobile, and internet bills from a customer wallet. A customer can inquire about a bill, see the fee and total, and submit a payment. PayLink checks the account and payment limits, reserves the money, sends the payment to a biller, records the result, and notifies the customer. The system also supports agents, support staff, audit records, and settlement reconciliation.

Correct handling of money and uncertain biller responses is central to the project. Every balance change must be recorded in a ledger. Repeated requests must not charge a customer twice. When a biller response times out, the payment remains `Unknown` and the reserved funds stay held until the result is known.

## 2. Scope

### In scope

- Customer and agent accounts, verification levels, wallet balances, top-ups, holds, ledger entries, and refunds.
- A configurable catalog of billers and their services and required input fields.
- Bill inquiry, fee calculation, payment processing, fraud checks, idempotency, retries, and payment history.
- Separate integrations for ElectroCo, AquaCo, and TopUpNet mock billers.
- Notifications, audit logging, and support payment lookup.
- Reconciliation from a biller settlement file and a report of differences.
- A documented REST API, relational database schema and migrations, automated tests, and local Docker Compose deployment.

### Out of scope for the required first release

- Connecting to real banks, card processors, SMS providers, or utility companies; these are simulated or mocked.
- NetCo's daily CSV integration is optional for this project and is not part of the minimum three-biller scope.
- A production mobile application. A simple web page or command-line client is sufficient; backend behavior is the priority.

## 3. Stakeholders

| Stakeholder | Need |
|---|---|
| Customer | Pay bills safely, see fees before paying, view wallet activity, and receive clear payment results. |
| Agent | Pay on behalf of a customer and receive the configured commission after a successful payment. |
| Administrator | Manage billers, services, fee rules, limits, promotions, and account settings. |
| Support employee | Find a payment, understand its full history, review reconciliation differences, and manage account blocks or refund requests. |
| Biller | Receive valid inquiries and payments in its own protocol and return success, refusal, delayed, or failure results. |
| PayLink engineering team | Deliver a testable, maintainable backend with safe money handling and repeatable local deployment. |

## 4. Terms and definitions

| Term | Meaning |
|---|---|
| Biller | A company that issues a bill and receives a payment, such as an electricity or water company. |
| Bill inquiry | A request to a biller to find the amount due before payment. |
| Wallet | An account that tracks a customer's available and held money in EGP. |
| Ledger | Append-only records of wallet money movements. Wallet balances are calculated from ledger activity. |
| Hold | Money reserved for a payment while the biller result is pending. |
| Idempotency key | A request identifier that makes a retry return the original result instead of creating another payment. |
| Unknown | A payment state used when PayLink has sent a payment but does not yet know whether the biller accepted it. |
| Reconciliation | Comparing PayLink payment records with the biller's settlement file and reporting differences. |

## 5. Business rules

| Rule | Required value or behavior |
|---|---|
| Daily payment limit | Basic account: 5,000 EGP; verified account: 30,000 EGP. |
| Single payment amount | Minimum 5 EGP; maximum 10,000 EGP. |
| Electricity and water fee | Fixed 2.50 EGP. |
| Mobile top-up fee | 1.5% of amount, with a minimum fee of 1 EGP. |
| Internet fee | 2 EGP for amounts up to and including 200 EGP; 4 EGP above 200 EGP. |
| Promotion | Fee is zero for one configured biller during configured start and end dates. |
| Agent commission | 40% of the service fee, credited to the agent wallet only when the payment completes. |
| Velocity limit | More than five payments in 60 seconds from an account blocks it for 10 minutes. |
| Live-biller timeout | 10 seconds; if no definite answer arrives, payment becomes `Unknown`. |
| Unknown payment retries | Re-query after 1, 5, and 15 minutes, up to three retries, then await reconciliation. |
| Notification retry | Retry a failed SMS or email three times; after that mark it undelivered. |
| Money representation | Use exact decimal types for monetary calculations; do not use binary floating-point types. |
| Hold and refund | Hold funds before calling a biller. Release the hold only when failure is known. Never automatically refund an `Unknown` payment. |

## 6. Functional requirements and user stories

Each acceptance criterion uses Given/When/Then language so it can be turned into a test. Priorities retain the course brief's Must, Should, and Could labels.

### Accounts and wallets

#### FR-1 — Customer registration (Must)

As a customer, I want to register with a basic verification level so that I can use PayLink.

- **Given** valid registration details, **when** I register, **then** the system creates a customer account with the basic verification level.
- **Given** a required detail is missing or invalid, **when** I submit registration, **then** the system rejects the request with a clear validation error and creates no account.

#### FR-2 — Upgrade verification (Should)

As a customer, I want my account upgraded to verified so that I can use the higher daily payment limit.

- **Given** an eligible basic account, **when** an authorized verification action approves the upgrade, **then** the account level changes to verified.
- **Given** a verified account, **when** the daily limit is checked, **then** the configured verified limit of 30,000 EGP is used.

#### FR-3 — View wallet and history (Must)

As a customer, I want to view available funds, held funds, and wallet history so that I can understand my money and transactions.

- **Given** an authenticated customer, **when** they request their wallet, **then** the response shows available and held balances separately.
- **Given** the customer has ledger activity, **when** they request transaction history, **then** the system returns only that customer's entries in a useful order.

#### FR-4 — Top up wallet (Must)

As a customer, I want to top up my wallet using a simulated card or agent cash so that I can fund bill payments.

- **Given** a valid simulated-card top-up, **when** it succeeds, **then** the wallet receives a credit and a ledger entry is created.
- **Given** an agent records a cash top-up for a customer, **when** it is accepted, **then** the customer's wallet is credited and the agent and action are recorded.

#### FR-5 — Ledger records every balance change (Must)

As a customer and auditor, I want every wallet balance change recorded in a ledger so that balances can be explained and checked.

- **Given** a wallet credit, debit, hold, release, or refund, **when** it is committed, **then** the system writes the corresponding ledger entry.
- **Given** a wallet has ledger entries, **when** its balance is requested, **then** available and held balances are derived from the entries rather than overwritten independently.

### Biller catalog and inquiry

#### FR-6 — Manage billers and services (Must)

As an administrator, I want to add, edit, and disable billers and their services so that the catalog reflects available payment options.

- **Given** valid biller and service details, **when** an authorized administrator saves them, **then** the catalog stores the changes.
- **Given** a biller or service is disabled, **when** a customer requests the catalog or tries to pay it, **then** it is unavailable for new payments.

#### FR-7 — View billers and required inputs (Must)

As a customer, I want to see available billers and the fields each requires so that I can provide the right account details.

- **Given** enabled billers and services exist, **when** I request the catalog, **then** the system lists them and their required input fields.
- **Given** a service is disabled, **when** I request the catalog, **then** it is not offered for a new payment.

#### FR-8 — Inquire about a bill (Must)

As a customer, I want to see the bill amount, service fee, and total before paying so that I can decide whether to continue.

- **Given** valid biller inputs, **when** I request an inquiry, **then** the system returns the bill amount, calculated fee, and total payable.
- **Given** the biller refuses the inquiry or returns invalid data, **when** the inquiry completes, **then** the system reports a clear error and does not debit or hold wallet funds.

### Payments and biller integrations

#### FR-9 — Pay from wallet (Must)

As a customer, I want to pay an inquired bill from my wallet so that PayLink can submit it to the biller.

- **Given** a valid inquiry, sufficient funds, and passing checks, **when** I confirm payment, **then** PayLink starts one payment using the displayed amount and fee.
- **Given** the payment is accepted by the biller, **when** PayLink processes the confirmation, **then** it completes the payment and provides a payment reference.

#### FR-10 — Idempotent payment request (Must)

As a customer, I want a repeated request with the same idempotency key to return the original result so that a network retry cannot charge me twice.

- **Given** a payment request has already been processed with key `K`, **when** the same customer submits key `K` again, **then** PayLink returns the original payment result.
- **Then** the retry creates no second payment, wallet debit, biller payment, fee, or commission.

#### FR-11 — Enforce payment lifecycle (Must)

As the payment service, I want each payment to follow the defined lifecycle so that impossible state changes cannot occur.

- **Given** an initiated payment passes fraud checks and has sufficient funds, **when** processing begins, **then** it can transition to `FundsHeld`.
- **Given** an initiated payment fails a check or lacks funds, **when** processing begins, **then** it transitions to `Rejected`.
- **Given** funds are held, **when** the request is sent to the biller, **then** it transitions to `SentToBiller`.
- **Given** a biller confirms or refuses, **when** the result is processed, **then** `SentToBiller` transitions to `Completed` or `Failed` respectively.
- **Given** a live-biller request times out, **when** no definite response arrives within 10 seconds, **then** it transitions to `Unknown`.
- **Given** a payment is `Unknown`, **when** a later callback, retry, or settlement result confirms or refuses it, **then** it transitions to `Completed` or `Failed` respectively.
- **Given** a failed payment's hold is released, **when** release is recorded, **then** it transitions to `Refunded`; `Completed`, `Rejected`, and `Refunded` are final payment states.

#### FR-12 — Hold and release funds (Must)

As a customer, I want funds held before the biller is called and released after a confirmed failure so that my available balance reflects pending payments safely.

- **Given** a payment passes checks, **when** PayLink begins biller submission, **then** the total is moved from available to held balance before the biller call.
- **Given** the biller definitively refuses the payment, **when** failure is recorded, **then** the hold is released and the release appears in the ledger.
- **Given** the biller result is still unknown, **when** retries or reconciliation are pending, **then** funds remain held.

#### FR-13 — Handle timeouts and unknown payments (Must)

As a customer, I want a timed-out payment to remain in progress while PayLink checks with the biller so that my money is not returned while the biller may have been paid.

- **Given** a live-biller request has no definite answer after 10 seconds, **when** the timeout is handled, **then** the payment becomes `Unknown`, its funds remain held, and the customer is told it is processing.
- **Given** a payment is `Unknown`, **when** retry times arrive, **then** PayLink re-queries after 1, 5, and 15 minutes, at most three times.
- **Given** all three retries produce no definite result, **when** the final retry ends, **then** the payment waits for reconciliation and is not automatically refunded.

#### FR-14 — Process asynchronous callbacks safely (Must)

As PayLink, I want to process TopUpNet callbacks and ignore duplicates so that delayed results update a payment only once.

- **Given** a valid callback for a pending TopUpNet payment, **when** it reports success or failure, **then** PayLink records the corresponding result and applies the correct ledger action.
- **Given** the same callback is delivered more than once, **when** a duplicate arrives, **then** it causes no duplicate charge, release, commission, or notification and is logged.

#### FR-15 — Support three billers with different formats (Must)

As a product administrator, I want PayLink to support ElectroCo, AquaCo, and TopUpNet through separate integrations so that different biller protocols do not leak into payment logic.

- **Given** an electricity inquiry or payment, **when** PayLink calls ElectroCo, **then** it uses REST and JSON and handles an immediate confirmation.
- **Given** a water inquiry or payment, **when** PayLink calls AquaCo, **then** it uses SOAP-style XML over HTTP and translates its fields and error codes.
- **Given** a mobile top-up, **when** PayLink calls TopUpNet, **then** it handles the initial accepted response and later success or failure callback.
- **Given** a new biller is added, **when** its adapter and configuration are added, **then** existing payment and catalog modules need no biller-specific changes.

### Fees, fraud checks, and agents

#### FR-16 — Calculate service fees (Must)

As a customer, I want the service fee calculated according to the biller rules so that I see the correct total before paying.

- **Given** an electricity or water bill, **when** the fee is calculated, **then** it is 2.50 EGP unless an active promotion waives it.
- **Given** a mobile top-up, **when** the fee is calculated, **then** it is 1.5% of the amount with a 1 EGP minimum unless an active promotion waives it.
- **Given** an internet payment, **when** the fee is calculated, **then** it is 2 EGP for an amount up to 200 EGP or 4 EGP above 200 EGP unless an active promotion waives it.
- **Given** a promotion is configured for one biller, **when** a payment occurs within its start and end dates, **then** that biller's fee is zero.

#### FR-17 — Agent pays and earns commission (Should)

As an agent, I want to pay on behalf of a customer and receive commission after a successful payment so that the agent channel is supported.

- **Given** an authorized agent submits a payment for a customer, **when** the payment completes, **then** the payment records both parties and credits the agent with 40% of the service fee.
- **Given** the payment fails or remains unknown, **when** the result is processed, **then** no commission is credited yet.

#### FR-18 — Enforce payment limits (Must)

As a customer, I want payments outside my limits rejected with a clear reason so that I know why I cannot continue.

- **Given** a payment is below 5 EGP or above 10,000 EGP, **when** PayLink validates it, **then** it is rejected before funds are held.
- **Given** a basic customer would exceed the 5,000 EGP daily limit, **when** they submit a payment, **then** it is rejected with the limit reason.
- **Given** a verified customer would exceed the 30,000 EGP daily limit, **when** they submit a payment, **then** it is rejected with the limit reason.

#### FR-19 — Apply velocity blocking (Should)

As PayLink, I want to block an account that exceeds the payment velocity rule so that bursts of payment attempts can be stopped.

- **Given** an account makes more than five payment attempts within 60 seconds, **when** the sixth attempt is evaluated, **then** the account is blocked for 10 minutes.
- **Given** an account is blocked, **when** it attempts another payment during the block, **then** the payment is rejected with a clear reason.
- **Given** the 10-minute block expires, **when** the account is checked again, **then** it may attempt payment subject to the other checks.

### Support, notifications, and reconciliation

#### FR-20 — Search payment history (Must)

As a support employee, I want to search for a payment by reference and view its full history so that I can investigate customer issues.

- **Given** a valid payment reference, **when** an authorized support employee searches for it, **then** the system returns its current state and chronological history, including relevant attempts and ledger actions.
- **Given** no payment has that reference, **when** support searches, **then** the system returns a clear not-found result.

#### FR-21 — Block or unblock accounts (Should)

As a support employee, I want to block or unblock an account so that suspected misuse can be handled.

- **Given** an authorized support employee blocks an account, **when** the action is saved, **then** new payment attempts are rejected while the block is active.
- **Given** an authorized support employee unblocks the account, **when** the action is saved, **then** new attempts can proceed through normal checks.
- **Then** both actions are written to the audit log with the actor, time, and reason.

#### FR-22 — Notify customers of payment results (Must)

As a customer, I want an SMS and push notification on payment completion or failure so that I know the result.

- **Given** a payment completes or definitively fails, **when** the result is recorded, **then** PayLink creates the corresponding SMS and push notification using a clear message template.
- **Given** a payment is only `Unknown`, **when** its timeout is handled, **then** the customer receives a processing notice rather than a success or failure notice.

#### FR-23 — Retry failed notifications (Should)

As PayLink, I want failed notifications retried and eventually marked undelivered so that temporary provider outages do not lose messages silently.

- **Given** an SMS or email send fails, **when** retry processing runs, **then** it retries up to three times after the initial attempt.
- **Given** all three retries fail, **when** the last failure is recorded, **then** the message is marked undelivered and the failure is available for support or audit review.
- **Given** a notification provider is unavailable, **when** a payment completes, **then** the payment remains completed regardless of notification status.

#### FR-24 — Edit fees and limits without redeployment (Should)

As an administrator, I want to edit fee and limit values without redeploying the application so that approved business-rule changes can take effect through configuration.

- **Given** an authorized administrator submits a valid fee or limit change, **when** it is saved, **then** subsequent calculations use the new value without rebuilding or redeploying the application.
- **Then** the change, actor, time, old value, new value, and reason are recorded in the audit log.

#### FR-25 — Audit money movements and admin actions (Must)

As an auditor, I want every money movement and administrative action recorded so that important activity can be traced.

- **Given** any wallet movement or administrative change occurs, **when** it is committed, **then** an audit record includes who performed it, when it happened, and why.
- **Given** an auditor or authorized support employee reviews a record, **when** they search by relevant account or payment, **then** the record can be found and is not silently overwritten.

#### FR-26 — Reconcile settlement files (Should)

As a support employee, I want a daily reconciliation report from a settlement file so that mismatches can be investigated.

- **Given** a valid settlement file, **when** reconciliation runs, **then** PayLink compares file entries with its payment records and produces a report of matches and differences.
- **Given** the settlement file lists a payment PayLink records as failed, **when** reconciliation completes, **then** the discrepancy is flagged for support review and does not silently change the payment state.

#### FR-27 — Request a refund for a completed payment (Could)

As a customer, I want to request a refund for a completed payment so that support can review an exceptional case.

- **Given** a completed payment, **when** the customer requests a refund, **then** PayLink records a refund request without immediately crediting the wallet.
- **Given** authorized support approves the request, **when** the refund is processed, **then** the wallet receives a ledger-backed credit and the approval is audited.
- **Given** support rejects the request, **when** the decision is recorded, **then** no wallet credit is made and the decision is available to the customer or support.

#### FR-28 — View daily operational totals (Could)

As an administrator, I want to view daily payment, fee, commission, and failure totals by biller so that I can monitor operations.

- **Given** payment activity exists for a date, **when** an administrator requests the daily totals, **then** the report includes payment count, fees earned, commissions paid, and failures grouped by biller.
- **Given** there is no activity for the date, **when** the report is requested, **then** the system returns zero totals rather than an error.

## 7. Non-functional requirements

| ID | Quality | Target | How it will be checked |
|---|---|---|---|
| NFR-1 | Correctness | Zero duplicate charges and zero negative wallet balances in duplicate-request and simultaneous-payment tests. | Automated tests submit the same idempotency key twice and submit two concurrent payments when funds cover only one. |
| NFR-2 | Performance | Sustain 100 payments per second for one minute against mock billers. | A documented load-test run reports throughput and errors; test environment and request mix are recorded. |
| NFR-3 | Resilience | An outage at one biller does not prevent payments to the other billers. | Stop or fail one mock biller and verify another biller's inquiry/payment still completes. |
| NFR-4 | Modifiability | Adding a biller requires changes only in Biller Integration and configuration. | Add a sample adapter and review the changed-file list; existing modules should not need biller-specific edits. |
| NFR-5 | Auditability | 100% of money movements have an audit record containing actor, time, and reason. | Automated tests or a report compare recorded ledger movements with audit records. |
| NFR-6 | Testability | At least 70% line coverage on domain logic, reported by CI. | CI publishes a coverage report and calculates coverage for the domain logic scope. |

## 8. Technical and delivery constraints

| Area | Requirement |
|---|---|
| Language and framework | C# with ASP.NET Core on .NET 10. Record the team's final choice here; after Phase 1, keep the stack fixed. |
| Architecture | Start with a layered or hexagonal modular monolith. Keep module boundaries and public interfaces clear. In Phase 2, evolve Notifications and Reconciliation to an event-driven or service-based style and document the choice. |
| Modules | Provide separate packages/projects or clearly separated modules for Accounts and Wallet, Biller Catalog, Payment Processing, Biller Integration, Fees and Commissions, and Notifications. Fraud Checks and Reconciliation are additional modules. Each module has tests and a clear public interface. |
| Database | Use a relational database with at least 10 tables. Store schema migrations in the repository. PostgreSQL is the selected project database. |
| API | Document at least 20 REST endpoints with OpenAPI. Include at least one asynchronous flow; begin with in-application events if needed and use a broker or equivalent service split for the Phase 2 architecture evolution. |
| Biller integrations | Provide an adapter per biller. The required mock billers are ElectroCo (REST/JSON), AquaCo (SOAP-style XML over HTTP), and TopUpNet (asynchronous callback). NetCo's settlement CSV is optional. |
| Design patterns | Apply at least five patterns for real design needs. Candidate mapping: Adapter/Factory for billers, Strategy for fees, State for payment lifecycle, Chain of Responsibility for fraud checks, Observer for notifications, and Command for retries. Document the problem, AI suggestion, critique, and final code for each selected pattern. |
| Containers | Provide a Dockerfile for each runnable component and a Docker Compose file that starts the application, database, and mock billers. Phase 1's empty application and database must start from a clean clone. |
| CI/CD | On every push, build, lint/format-check, run tests, report coverage, and build images. On `main`, deploy the full stack locally, run a health check, and document rollback. |
| Testing | Include unit tests and API/database integration tests. Automate each of the eight hard cases in the brief. Show test-first commit evidence for at least three features and domain-logic coverage above 70% in CI. |
| Deployment analysis | Compare local deployment with two cloud options in cost, scaling, and risk. |
| Final documentation | Final report is at most 15 pages and covers architecture, patterns, tests/coverage, pipeline, and lessons from AI use. README must let a new user run the system with two commands. |
| Demo and discussion | Prepare an 8-minute demo covering a bill payment, a failed payment/refund, and pipeline deployment. Each team member must be able to explain their work and handle an individual code change with a test. |
| Phase submissions | Tag Phase 1 as `phase-1` and the final release as `final`; upload a PDF report for each phase. The graded version is the tagged version. |

## 9. Questions, ambiguities, and decisions

The brief leaves some implementation details open. The following are proposed decisions for team review; replace `Proposed — confirm` with the team's agreed decision before Phase 1 submission.

| Question / ambiguity | Proposed decision | Status |
|---|---|---|
| Does a timed-out payment release the customer's money? | No. Keep it `Unknown` with funds held until a callback, retry, or reconciliation result establishes whether the biller received it. | Specified by brief |
| What happens when the same idempotency key is retried? | Return the original result and perform no additional money movement or biller call. Scope keys to a customer unless the team chooses otherwise. | Behavior specified; key scope proposed — confirm |
| Does the daily limit count bill amount or total including fee? | Count the total wallet debit (bill amount plus fee) so the wallet cannot exceed the limit through fees. | Proposed — confirm |
| Do the 5 EGP minimum and 10,000 EGP maximum apply to the bill amount or the full amount including fees? | Apply the bounds to the bill amount; show and validate the fee-inclusive wallet debit separately against available funds and the daily limit. | Proposed — confirm |
| How should a completed payment refund interact with final payment states? | Keep the original payment `Completed`; model an approved refund as a separate audited refund operation and ledger credit. | Proposed — confirm |
| What authentication mechanism is required for the student backend? | Use a simple local development identity/role setup for the project unless the course requires a specific authentication design. Never use real credentials or personal data in examples. | Proposed — confirm |
| Is NetCo required for the minimum system? | No. Implement ElectroCo, AquaCo, and TopUpNet; NetCo is optional and may be added if time allows. | Specified by brief |
| What happens if AquaCo rejects a payment above the bill amount? | Map its biller error to a clear failed-payment reason, release the hold, and notify the customer. | Specified by brief behavior; exact error mapping to confirm in mock contract |

## 10. Traceability to design artifacts

The editable Mermaid source diagrams under `docs/design/` are:

- `Use Case Diagram – PayLink System.mmd` — actors and main use cases.
- `Class Diagram – PayLink System.mmd` — domain classes and relationships.
- `sequence-pay-bill.mmd` — bill inquiry and payment flow.
- `sequence-refund-payment.mmd` — failure and hold-release flow.
- `payment-state.mmd` — allowed payment states and transitions.
- `er-database.mmd` — relational tables and relationships.

These source files must be reviewed and corrected by the team; generated diagrams alone are not the final design.

## 11. Review checklist

- [ ] Team has checked every FR against the brief and preserved every Must requirement.
- [ ] Team has confirmed or changed every proposed decision in Section 8.
- [ ] Acceptance criteria are understandable and can be tested.
- [ ] Six design diagram source files exist and agree with these requirements.
- [ ] Requirements PDF has been exported from this reviewed Markdown content.
- [ ] Team members can explain the requirements and the decisions in the individual discussion.
