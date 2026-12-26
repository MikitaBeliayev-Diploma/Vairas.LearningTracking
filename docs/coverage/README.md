# Vairas.LearningTracking — code coverage

**Line coverage 83.18 %** (7120/8560 executable lines), branch coverage 60.84 % — threshold 70 % **met**. Generated 2026-12-26.

| Assembly | Line % | Lines | Branch % |
|---|---:|---:|---:|
| Vairas.LearningTracking | 62.29 | 1645/2641 | 33.43 |
| Vairas.LearningTracking.Business | 92.3 | 3993/4326 | 69.43 |
| Vairas.LearningTracking.Domain | 99.2 | 747/753 | 79.46 |
| Vairas.LearningTracking.Persistence | 87.5 | 735/840 | 52.27 |

## How it was measured

- Tool: coverlet (`XPlat Code Coverage`) driven by `Backend/local/coverage.py`; settings `Vairas.LearningTracking/coverage.runsettings` (migrations and test assemblies excluded).
- Test projects: `Vairas.LearningTracking.Business.Tests`, `Vairas.LearningTracking.Domain.Tests`, `Vairas.LearningTracking.Tests`; line hits of all test projects of the service are merged (maximum per line), so shared code is never counted twice.
- Filter: `TestCategory!=Broker`. Broker tests need the Service Bus emulator and are executed (and passed) separately by `local/test_all.py`.
- The numbers are measured line coverage, not a statement about functional completeness; acceptance status is tracked in `Verification/ba-traceability.md` of the project workspace.

## Reproduce

```powershell
cd Backend
py -3 local/coverage.py --services Vairas.LearningTracking --filter "TestCategory!=Broker" --threshold 70
```

## Files

`coverage-summary.json` (machine-readable, per file) and `index.html` (per-file table, lowest coverage first) are in this folder.

## Least covered files

| File | Line % | Lines |
|---|---:|---:|
| `Configuration/Options/HttpsOrigin.cs` | 0.0 | 0/3 |
| `Controllers/Notifications/NotificationSourceController.cs` | 0.0 | 0/4 |
| `Mappings/NotificationMappings.cs` | 0.0 | 0/15 |
| `Security/ConfirmedActions/LessonActions.cs` | 0.0 | 0/61 |
| `Vairas.LearningTracking.Business/Interfaces/ILearningOwners.cs` | 0.0 | 0/3 |
| `Vairas.LearningTracking.Business/Services/NotificationSourceService.cs` | 0.0 | 0/24 |
| `Vairas.LearningTracking.Persistence/DataAccess/DesignTimeFactory.cs` | 0.0 | 0/10 |
| `Vairas.LearningTracking.Persistence/Repositories/ReconciliationQueueRepository.cs` | 0.0 | 0/32 |
