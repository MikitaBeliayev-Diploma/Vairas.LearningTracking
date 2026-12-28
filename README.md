# Vairas Learning Tracking

Owner of learning programmes, student training progress, confirmed practical/theory evidence, journal records,
readiness, completion and document-source facts (ASP.NET Core 10, PostgreSQL, EF Core/Npgsql). It consumes
Scheduling and School events and publishes learning events through an outbox. School owns tenancy; Scheduling owns
lessons; Documents renders certificates from Learning's authoritative facts.

## Readiness approval invalidation

An approval is withdrawn only for the enrollment a change concerns: its own facts, confirmations or requirement
version, a change of the enrollment itself in School (group, programme, status), or its approver losing assessor
authority. A School revision that concerns other learners leaves it untouched. On `SchoolLearningAuthorityChanged`
the service re-checks every enrollment that still holds an approval against School's current state (one authority
read and one approver check per such enrollment), so missed revisions and redelivered events are harmless. Without
the broker, School changes are noticed when a command touches the enrollment and when evidence or readiness is
evaluated.

Only an answer of School withdraws an approval. While School is unavailable the approval stands, a command that needs
the check answers 503 and writes nothing, and the check is repeated: by the redelivered event and, when that is given
up, by the reconciliation (`Reconciliation:Enabled`), which visits every enrollment in turn.

The same holds for Scheduling. While a lesson cannot be read, it is not credited and the approval cannot be used: a
final assessment is neither planned nor recorded. When Scheduling answers again and the lesson is unchanged, the
approval is usable as before; a lesson that changed or that Scheduling no longer has withdraws it. For as long as
the lessons cannot be verified, readiness is shown with the status `ReevaluationRequired` instead of `Approved`; the
decision itself is still named and is not marked as invalidated.

## Reporting declarations

An administrator can declare a completion report as reported only when Learning Tracking accepted its publication for
the same evidence snapshot and the evidence is still current. Document Management asks for that decision only after an
administrator reviewed the document. Otherwise the answer is 422 `PUBLISHED_COMPLETION_REPORT_REQUIRED`. Decisions
made before migration `ReleaseDecisionSubject` do not name their snapshot, so a report published earlier has to be
generated, reviewed and published again.

When an administrator withdraws a published document, Document Management tells Learning Tracking with a decision of
purpose `Withdrawal`. It is recorded as told, without a look at the evidence. The latest accepted publication or
withdrawal of a snapshot counts, so a withdrawn report cannot be declared until the same evidence is published again.

## Projects

| Project | Responsibility |
|---|---|
| `Vairas.LearningTracking` | HTTP API: `Controllers/<Subject>` with their requests and responses, `Configuration/`, `Middleware/`, `Security/`, typed clients of the owner services in `Integrations/`, `Workers/` |
| `Vairas.LearningTracking.Business` | Services by subject, commands, DTOs, repository interfaces, events |
| `Vairas.LearningTracking.Domain` | Entities with their state changes, rules, exceptions, the vocabulary of refusal reasons |
| `Vairas.LearningTracking.Persistence` | `LearningDbContext`, entity configurations, repositories, unit of work, migrations |
| `Vairas.LearningTracking.Domain.Tests` | Unit tests of entities, rules and the reason vocabulary |
| `Vairas.LearningTracking.Business.Tests` | Unit tests of the services on Moq doubles; no Docker |
| `Vairas.LearningTracking.Tests` | The services on PostgreSQL (Testcontainers), five services over HTTP, unit tests of API classes |

## Dependencies

PostgreSQL 17, Authentication, User Management, School Management, Scheduling; Service Bus for the outbox/inbox
(emulator locally). Local origin `https://localhost:7500`.

## Essential configuration

Options are bound and validated at startup (`Configuration/OptionsConfiguration.cs`). Use `__` in environment variables.
Outside Testing the runtime database role must be `v_learning_tracking_runtime` and dependency origins must be HTTPS.

| Section | Notes |
|---|---|
| `ConnectionStrings:LearningTracking` | restricted runtime role |
| `ConnectionStrings:Delivery` | separate worker role; required when `ServiceBus:Enabled` or `Reconciliation:Enabled` |
| `Authentication` | HTTPS `Authority`/`Issuer`, audiences, `WorkloadClients` allowlist |
| `Dependencies` | HTTPS owner origins; workload `ClientId`/`ClientSecret`/`Scope` |
| `ChecklistFile`, `Checklist` | external, verified checklist policies; `SyntheticMode` only in Development/Testing |
| `ServiceBus`, `Reconciliation` | disabled integrations need no credentials |

## Run locally

```powershell
dotnet run --project Vairas.LearningTracking --launch-profile https
```

The complete local stack is started from `../local/Start.ps1`. Database roles and grants: `database/`;
migrations are applied by the migration role, never on startup.

## Tests

```powershell
./scripts/verify.ps1 -SkipIntegration           # build, unit tests of three projects, 70 % coverage gates; no Docker
./scripts/verify.ps1                            # the same and the PostgreSQL / five-service tests (Docker)
./scripts/test-broker.ps1 -AcceptMicrosoftEula  # Service Bus emulator test
```

Domain is measured by `Domain.Tests` and Business by `Business.Tests`; each must reach 70 % of lines.

Contract notes: [CONTRACT-NOTES.md](CONTRACT-NOTES.md). API exports: `api/`. Extended notes, policy documentation,
validation reports and evidence: `../../Documentation/Communication/Api/learning-tracking.openapi.yaml` (published contract) and `../../Documentation/Database/learning-tracking/` (database).

## Tests and coverage

Requirements: .NET SDK 10; Docker for `Vairas.LearningTracking.Tests` (a throw-away PostgreSQL container).

```powershell
dotnet test Vairas.LearningTracking.slnx --filter "TestCategory!=Broker"     # all three test projects
dotnet test Vairas.LearningTracking.Business.Tests --collect:"XPlat Code Coverage" --settings coverage.runsettings --results-directory TestResults   # measure coverage
```

Broker tests (category `Broker`) need the Azure Service Bus emulator (Docker, Microsoft EULA): run `./scripts/test-broker.ps1 -AcceptMicrosoftEula` or set `VAIRAS_TEST_SERVICEBUS_CONNECTION`; exclude them with `--filter "TestCategory!=Broker"`.

**Coverage report:** [docs/coverage/README.md](docs/coverage/README.md) (summary, per-assembly table, least covered files); machine-readable `docs/coverage/coverage-summary.json` and `docs/coverage/index.html` (per-file table). The raw cobertura XML of a local run is written to `TestResults/`.