# Grading deliverables and evidence map

**Source:** PayLink Year Work Project Student Brief, grading section.  
**Prepared:** 18 December 2026  
**State:** Working map; team review is still required.

This map separates an implemented feature from the evidence the brief asks the team to submit. A checkbox is only complete when the named artifact exists and has been reviewed or verified.

## Phase 1 — 30 points

| Criterion | Points | What the submission needs | Repository status |
|---|---:|---|---|
| Requirements | 10 | PDF and `/docs/requirements.md`; project summary; stakeholders; at least 25 prioritized Given/When/Then stories; six measurable NFRs; ambiguities and decisions. | Markdown and PDF exist with 28 stories and six NFRs. Both still say draft/proposed decisions; resolve and review before calling complete. |
| Diagrams | 10 | Six editable source diagrams: use cases, domain class, pay bill, failed-payment refund, payment state, ER; mutually consistent; AI errors documented and corrected. | Six Mermaid files exist and the Markdown traceability list now names them. The existing PDF still has the old `.puml` list and must be regenerated; team review and consistency evidence remain. |
| Docker and first CI | 5 | Clean-clone Docker startup for app + database and a GitHub Actions workflow that builds, lints, and runs a test. | Dockerfile, Compose, and CI exist. Compose currently starts only API and PostgreSQL; clean-clone startup and pipeline must be run and captured. |
| Prompt log | 5 | At least five honest entries, including two cases where an incorrect first answer was improved with a follow-up prompt. | Five Phase 1 entries are present. Team should confirm authorship and that the two correction sequences meet the brief. |

## Phase 2 — 60 points plus 10 individual points

| Criterion | Points | What the submission needs | Repository status |
|---|---:|---|---|
| Working system, API, eight hard cases | 10 | Accounts/wallet, catalog, payments, three mock billers, fees/commissions, notifications, database, OpenAPI, and one automated test for each hard case. | Compose includes API, PostgreSQL, and three biller mocks. Added a bill-inquiry HTTP adapter and mock `/inquire` route to repair a missing DI dependency. Baseline had 94 tests (84 passed, 10 failed due to missing `IBillerInquiryProvider` registration); the fix has not yet been verified. The eight hard cases still need individual traceable tests and callback handling. |
| TDD evidence and coverage above 70% | 10 | Preserve test-first (red → green → refactor) commit evidence for at least three features, and report Domain line coverage above 70% from CI. | CI now configures Cobertura Domain-only collection with a 70% line threshold and artifact upload. Actual coverage is not measured yet; TDD commit history is not provided. No commits were requested, so no test-first sequence was created in this work. |
| Design patterns: right pattern for a real problem; critique of AI refactoring | 10 | For five real design problems, explain why the chosen pattern fits, include before-code, the actual AI refactoring prompt and answer, a teammate's critique, final code, tests, and a pattern-to-folder map. | `pattern-catalogue.md` maps five patterns to code and describes their problem. Historical before-code and teammate critiques are still required. This session's AI-assisted suggestions/fixes are being recorded in the prompt log; team review remains. |
| Architecture decision records, quality analysis, and event-driven evolution | 10 | Three ADRs each compare at least two options; a one-page performance/availability/modifiability analysis; and an event-driven or service-based Notifications/Reconciliation evolution running in Compose. | Three proposed ADRs and `architecture-quality-analysis.md` exist. They need team review. Notifications still use PostgreSQL polling and reconciliation runs in-process; no broker or distinct worker service is configured in Compose. |
| ElectroCo v2 change | 5 | Apply field/piaster/signing change, report exact changed files, show other modules unchanged. | Explicitly excluded from this task. Existing ElectroCo v2 implementation was left untouched; no additional changes made. |
| Pipeline, local deploy, health, rollback, cloud comparison | 10 | CI builds, lints, tests, reports coverage, builds images; main deployment runs locally with health check and rollback; compare local plus two clouds on cost/scaling/risk. | CI now runs on every push, checks formatting, tests with coverage settings, builds solution and Compose images; main push starts Compose on an ephemeral runner, health-checks, and rolls back/cleans up. Workflow has not been run here. Comparison draft exists in `deployment-comparison.md`; its assumptions need team validation. |
| Final report, README, demo | 5 | Final report <=15 pages covering architecture, patterns, test/coverage, pipeline, AI lessons; README starts system in two commands; 8-minute demo video. | README now gives two startup commands and health/OpenAPI URLs. Final report and demo video were explicitly excluded; the existing report draft was not edited. |
| Individual discussion | 10 | Each member performs a live change with a test and answers questions about commits and decisions. | Preparation is team work; add a rehearsal plan and ensure every member can explain the implementation. |

## Documents currently present

- `adr/0001-architecture-style.md`, `adr/0002-module-communication.md`, `adr/0003-data-ownership.md` (proposals awaiting team approval)
- `architecture-quality-analysis.md`
- `pattern-catalogue.md`
- `electroco-v2-change-report.md`
- `deployment-comparison.md`
- `final-report.md` and `demo-script.md`
- README startup instructions

These documents do not replace team approval, runtime evidence, actual test/coverage results, the event-broker implementation, the ElectroCo v2 evidence, or the demo recording.
