# Eight-minute demo plan

**Status:** Script only. No recording is present in the repository. The current Compose stack does not include the required mock billers or pipeline deployment, so those items need implementation before this script can be recorded as specified.

| Time | Segment | What to show |
|---|---|---|
| 0:00–0:40 | System overview | Start the stack, show API/database health, identify the team member roles and module boundaries. |
| 0:40–2:50 | Successful bill payment | Use the ElectroCo mock, show inquiry amount/fee/total, submit once, show the payment reference, wallet ledger/capture, audit record, and notification outbox/delivery. |
| 2:50–4:45 | Failed payment and refund | Simulate a definite biller refusal, show that funds are released only after failure is known, inspect ledger and audit history, then show the customer-facing status. Do not use an Unknown timeout as a refund demonstration. |
| 4:45–6:20 | Tests and design | Show the eight hard-case tests, the domain coverage report, and one pattern/ADR with its trade-offs. Only state results visible in the current run. |
| 6:20–7:35 | Pipeline and deployment | Push or select the approved commit, show CI build/test/coverage/image results, then health-check the local deployment and show rollback instructions. |
| 7:35–8:00 | Close | Summarize what is implemented and name any known limitation without claiming unverified integrations. |

## Recording checklist

- Seed or mock data contains no real personal data or credentials.
- The stack starts cleanly from the tagged commit.
- The mock billers, broker/workers, database, API, tests, and pipeline run are available.
- Capture the entire eight-minute run; keep the submitted clip at or below eight minutes.
- Each teammate rehearses their segment and can answer questions about their own code.
