# Pattern catalogue

**Draft:** pattern mapping is based on the current source tree. The course also requires an honest before-code excerpt and an actual AI refactoring prompt/answer/critique for each pattern. Those interaction records are not present for these five examples; do not treat the prompt ideas below as historical prompts.

| Pattern | Problem and current use | Code locations |
|---|---|---|
| Command/Handler | Names a use-case request and keeps orchestration/validation out of HTTP endpoint code. Payment, top-up, refund, audit, and reconciliation operations use command/query records and handlers. | `src/PayLink.Application/Payments/`, `Wallets/`, `Refunds/`, `Auditing/`, `Reconciliation/` |
| Repository / Ports and Adapters | Keeps application workflows independent from EF persistence; interfaces describe the required operation and Infrastructure supplies adapters. | `src/PayLink.Application/**/Services/I*Repository.cs`; `src/PayLink.Infrastructure/Payments/EfPaymentExecutionRepository.cs`, `Notifications/EfNotificationRepository.cs`, `Reconciliation/EfReconciliationRepository.cs` |
| State Machine | Protects payment lifecycle transitions and records history rather than allowing arbitrary status assignment. The code uses guarded transition methods and an enum; it is a state-machine approach, not a polymorphic GoF State object hierarchy. | `src/PayLink.Domain/Entities/Payment.cs`, `src/PayLink.Domain/Enums/PaymentStatus.cs` |
| Transactional Outbox | Persists notification work in the same payment transaction, then dispatches after commit so provider errors do not roll back payment state. The current dispatcher polls PostgreSQL; broker delivery remains future work. | `src/PayLink.Infrastructure/Payments/EfPaymentExecutionRepository.cs`, `src/PayLink.Infrastructure/Notifications/EfNotificationRepository.cs`, `src/PayLink.API/BackgroundServices/NotificationDispatchWorker.cs` |
| Adapter | Implements channel-neutral application ports using HTTP integrations. The notification adapter translates a `Notification` to provider JSON; the bill-inquiry adapter translates the application request into the configured biller `/inquire` contract. | `src/PayLink.Application/Notifications/Services/INotificationSender.cs`, `src/PayLink.Infrastructure/Notifications/HttpNotificationSender.cs`, `src/PayLink.Application/Billers/Services/IBillerInquiryProvider.cs`, `src/PayLink.Infrastructure/Billers/HttpBillerInquiryProvider.cs` |

## Required evidence to complete this catalogue

For each pattern, add:

1. A brief problem statement and the actual code before the refactor, retrieved from the repository history where possible.
2. The exact AI prompt used and a short summary of the answer. Prompts below are suggestions only and must not be copied into the log as if already used.
3. A critique written by the teammate who reviewed the answer, including what was wrong, unnecessary, or risky.
4. The final code location and tests that show the pattern solves the stated problem.

Suggested prompts to run and log honestly:

- **Command/Handler:** “Review this payment endpoint and application code. Suggest a command/handler split that keeps HTTP concerns out of the use case. Preserve idempotency and wallet transaction boundaries; identify risks before proposing edits.”
- **Repository:** “Review this persistence code and identify a repository port that fits the application boundary. Keep EF types out of Application and explain the trade-offs versus direct DbContext use.”
- **State Machine:** “Review the payment state transitions against the requirements. Find invalid transitions and suggest a small state-machine design. Never release funds while status is Unknown.”
- **Transactional Outbox:** “Review how payment completion queues notifications. Propose an outbox design that is atomic with payment persistence, retryable, idempotent, and safe when the provider times out after accepting a message.”
- **Adapter:** “Review the HTTP notification sender against the sender port. Identify provider-specific concerns that should stay in the adapter, and risks around credentials, retries, timeouts, and duplicate delivery.”

The first three patterns are architectural patterns already visible in the code. The outbox and HTTP adapter are implemented for notifications only. Do not claim a biller Adapter/Factory pattern: the biller payment gateway is currently simulated and there are no ElectroCo/AquaCo/TopUpNet adapters.
