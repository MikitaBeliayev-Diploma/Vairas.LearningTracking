namespace Vairas.LearningTracking.Business.Services;

public sealed class TrainingEvidenceReader(
    ITrainingProgramRepository programRepository,
    IPracticalRecordRepository practicalRepository,
    ITrainingEvidenceRepository evidenceRepository,
    ITrainingCreditCalculator creditCalculator
) : ITrainingEvidenceReader
{
    public async Task<(TrainingEvidenceItem[] Items, TrainingEvidenceCheck[] Checks)> BuildBasisAsync(
        CreditState c,
        Guid snapshot,
        EvidenceKind kind,
        CancellationToken ct
    )
    {
        var school = c.Training.SchoolId;
        var enrollment = c.Training.Id;
        var items = new List<TrainingEvidenceItem>();
        var checks = new List<TrainingEvidenceCheck>();
        void Check(string code, CheckOutcome outcome, string explanation, string field = "*", Guid? item = null)
        {
            checks.Add(
                new()
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    SnapshotId = snapshot,
                    EnrollmentId = enrollment,
                    CheckCode = code,
                    FieldCode = field,
                    CheckScope = item is null ? CheckScope.Snapshot : CheckScope.EvidenceItem,
                    EvidenceItemId = item,
                    Outcome = outcome,
                    Explanation = explanation,
                }
            );
        }

        var definitionIds = (await programRepository.ListRequiredDefinitionVersionsAsync(c.Version.Id, ct))
            .Select(x => x.Id)
            .ToArray();
        var completeAssessments = definitionIds.All(id =>
            c.Results.Any(r =>
                r.Attempt.DefinitionVersionId == id
                && r.Status == ResultStatus.Recorded
                && r.Version.Outcome == Outcome.Passed
            )
        );
        var practicalComplete = c.Practical.All(x => x.Eligible);
        var theoryComplete = c.Theory.All(x =>
            x.Version.ConfirmedAt is not null
            && x.Version.Validation == Validation.Valid
            && (x.Attendance.Attendance == Attendance.Absent || x.Eligible)
        );
        Check(
            "POLICY",
            c.Policy is null ? CheckOutcome.Unverified : CheckOutcome.Satisfied,
            c.Policy is null
                ? "Applicable verified checklist is unavailable."
                : "Exact configured checklist version verified."
        );
        Check(
            "SOURCES",
            c.SourcesVerified ? CheckOutcome.Satisfied : CheckOutcome.Unverified,
            "Physical sources and programme applicability must be current."
        );
        Check(
            "PRACTICAL_CONFIRMATIONS",
            practicalComplete ? CheckOutcome.Satisfied : CheckOutcome.Unsatisfied,
            "Every included practical version requires both participant confirmations and no dispute."
        );
        Check(
            "THEORY_CONFIRMATIONS",
            theoryComplete ? CheckOutcome.Satisfied : CheckOutcome.Unsatisfied,
            "Teacher confirmation and the verified full roster are required."
        );
        Check(
            "RESULT_REVIEWS",
            c.Results.All(x => x.Status != ResultStatus.ReviewRequired)
                ? CheckOutcome.Satisfied
                : CheckOutcome.Unverified,
            "Unresolved assessment review blocks release."
        );
        foreach (var p in c.Practical)
        {
            var item = new TrainingEvidenceItem
            {
                Id = Guid.NewGuid(),
                SchoolId = school,
                SnapshotId = snapshot,
                EnrollmentId = enrollment,
                LessonId = p.Record.LessonId,
                PracticalRecordVersionId = p.Version.Id,
                RecordResponseSequence = p.Responses.Length == 0 ? 0 : p.Responses.Max(x => x.Sequence),
                CreditedMinutesAtSnapshot = p.Eligible ? p.Version.TrainingMinutes : 0,
                ObservedState =
                    p.Eligible ? "Confirmed"
                    : p.Responses.Any(x => x.Response == ResponseKind.Dispute) ? "Disputed"
                    : "Pending",
                Explanation = "Exact practical version and response sequence observed at preparation.",
            };
            items.Add(item);
            foreach (var field in c.Policy?.PracticalFields ?? [])
            {
                var valid = field switch
                {
                    "Identity" => p.Record.EnrollmentId == enrollment
                        && p.Version.ProgramVersionId == c.Training.ProgramVersionId,
                    "TeachingMinutes" => p.Version.TrainingMinutes > 0,
                    "Distance" => p.Version.DistanceKm >= 0,
                    "Topics" => (await practicalRepository.ListTopicsAsync(p.Version.Id, ct)).Count > 0,
                    "ActualInterval" => p.Eligible,
                    _ => (bool?)null,
                };
                Check(
                    "PRACTICAL_FIELD",
                    valid is null ? CheckOutcome.Unverified
                        : valid.Value ? CheckOutcome.Satisfied
                        : CheckOutcome.Unsatisfied,
                    valid is null
                        ? "No verified evaluator exists for this required field."
                        : "Required practical fact checked.",
                    field,
                    item.Id
                );
            }
        }
        foreach (var t in c.Theory)
        {
            items.Add(
                new TrainingEvidenceItem
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    SnapshotId = snapshot,
                    EnrollmentId = enrollment,
                    LessonId = t.Record.LessonId,
                    TheoryAttendanceId = t.Attendance.Id,
                    CreditedMinutesAtSnapshot = t.Eligible ? t.Version.TrainingMinutes : 0,
                    ObservedState = t.Attendance.Attendance.ToString(),
                    Explanation = "Exact own-enrollment attendance row; other learners are excluded.",
                }
            );
        }

        foreach (var r in c.Results)
        {
            items.Add(
                new TrainingEvidenceItem
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    SnapshotId = snapshot,
                    EnrollmentId = enrollment,
                    ResultVersionId = r.Version.Id,
                    ObservedState = r.Status.ToString(),
                    Explanation =
                        "Latest version of this performed attempt; historical validity is evaluated separately.",
                }
            );
        }

        foreach (var code in c.Policy?.JournalChecks ?? [])
        {
            bool? satisfied = code switch
            {
                "Programme" => c.Policy is not null,
                "Sources" => c.SourcesVerified,
                "ConfirmedPracticalRecords" => practicalComplete,
                "ConfirmedTheoryAttendance" => theoryComplete,
                "NoPendingReviews" => c.Results.All(x => x.Status != ResultStatus.ReviewRequired),
                "TrainingMinutes" => c.TheoryMinutes >= c.Version.RequiredTheoryMinutes
                    && c.PracticalMinutes >= c.Version.RequiredPracticalMinutes,
                "RequiredAssessments" => completeAssessments,
                _ => null,
            };
            Check(
                "CONFIGURED_CHECK",
                satisfied is null ? CheckOutcome.Unverified
                    : satisfied.Value ? CheckOutcome.Satisfied
                    : CheckOutcome.Unsatisfied,
                satisfied is null
                    ? "Unsupported mandatory policy check requires verified implementation."
                    : "Configured mandatory checklist condition evaluated.",
                code
            );
        }
        if (kind == EvidenceKind.CompletionReport)
        {
            Check(
                "COMPLETION_MINUTES",
                c.TheoryMinutes >= c.Version.RequiredTheoryMinutes
                && c.PracticalMinutes >= c.Version.RequiredPracticalMinutes
                    ? CheckOutcome.Satisfied
                    : CheckOutcome.Unsatisfied,
                "Both configured training requirements must be satisfied."
            );
            Check(
                "COMPLETION_ASSESSMENTS",
                completeAssessments ? CheckOutcome.Satisfied : CheckOutcome.Unsatisfied,
                "All configured required assessments need eligible passed results."
            );
        }
        return (items.ToArray(), checks.ToArray());
    }

    public async Task<TrainingEvidenceDto> CurrentAsync(TrainingEvidenceSnapshot snapshot, CancellationToken ct)
    {
        var c = await creditCalculator.CalculateAsync(snapshot.EnrollmentId, ct);
        var checks = await evidenceRepository.ListChecksAsync(snapshot.Id, ct);
        var currentBasis = await BuildBasisAsync(c, snapshot.Id, snapshot.Kind, ct);
        var current =
            snapshot.DependencyRevision == c.Training.DependencyRevision
            && snapshot.ChecklistVersionId == c.Policy?.VersionId
            && c.SourcesVerified
            && checks.All(x => x.Outcome == CheckOutcome.Satisfied)
            && currentBasis.Checks.All(x => x.Outcome == CheckOutcome.Satisfied);
        return TrainingEvidenceMappings.ToDto(snapshot, checks, current);
    }
}
