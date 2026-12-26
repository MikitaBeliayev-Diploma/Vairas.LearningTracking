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
        var assessmentsComplete = await RequiredAssessmentsPassedAsync(c, ct);
        var items = new List<TrainingEvidenceItem>();
        var checks = new List<TrainingEvidenceCheck>();
        checks.AddRange(SnapshotChecks(c, snapshot));
        foreach (var p in c.Practical)
        {
            var item = PracticalItem(c, snapshot, p);
            items.Add(item);
            foreach (var field in c.Policy?.PracticalFields ?? [])
            {
                checks.Add(
                    PracticalFieldCheck(c, snapshot, field, await PracticalFieldHoldsAsync(c, p, field, ct), item)
                );
            }
        }

        items.AddRange(c.Theory.Select(t => TheoryItem(c, snapshot, t)));
        items.AddRange(c.Results.Select(r => ResultItem(c, snapshot, r)));
        checks.AddRange(ConfiguredChecks(c, snapshot, assessmentsComplete));
        if (kind == EvidenceKind.CompletionReport)
        {
            checks.AddRange(CompletionChecks(c, snapshot, assessmentsComplete));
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

    private async Task<bool> RequiredAssessmentsPassedAsync(CreditState c, CancellationToken ct)
    {
        var definitionIds = (await programRepository.ListRequiredDefinitionVersionsAsync(c.Version.Id, ct))
            .Select(x => x.Id)
            .ToArray();
        return definitionIds.All(id =>
            c.Results.Any(r =>
                r.Attempt.DefinitionVersionId == id
                && r.Status == ResultStatus.Recorded
                && r.Version.Outcome == Outcome.Passed
            )
        );
    }

    private static bool PracticalConfirmed(CreditState c)
    {
        return c.Practical.All(x => x.Eligible);
    }

    private static bool TheoryConfirmed(CreditState c)
    {
        return c.Theory.All(x =>
            x.Version.ConfirmedAt is not null
            && x.Version.Validation == Validation.Valid
            && (x.Attendance.Attendance == Attendance.Absent || x.Eligible)
        );
    }

    private static bool NoPendingReviews(CreditState c)
    {
        return c.Results.All(x => x.Status != ResultStatus.ReviewRequired);
    }

    private static bool MinutesComplete(CreditState c)
    {
        return c.TheoryMinutes >= c.Version.RequiredTheoryMinutes
            && c.PracticalMinutes >= c.Version.RequiredPracticalMinutes;
    }

    /// <summary>The checks every snapshot carries, whatever the checklist of the programme asks for.</summary>
    private static TrainingEvidenceCheck[] SnapshotChecks(CreditState c, Guid snapshot)
    {
        return
        [
            Check(
                c,
                snapshot,
                "POLICY",
                c.Policy is null ? CheckOutcome.Unverified : CheckOutcome.Satisfied,
                c.Policy is null
                    ? "Applicable verified checklist is unavailable."
                    : "Exact configured checklist version verified."
            ),
            Check(
                c,
                snapshot,
                "SOURCES",
                c.SourcesVerified ? CheckOutcome.Satisfied : CheckOutcome.Unverified,
                "Physical sources and programme applicability must be current."
            ),
            Check(
                c,
                snapshot,
                "PRACTICAL_CONFIRMATIONS",
                PracticalConfirmed(c) ? CheckOutcome.Satisfied : CheckOutcome.Unsatisfied,
                "Every included practical version requires both participant confirmations and no dispute."
            ),
            Check(
                c,
                snapshot,
                "THEORY_CONFIRMATIONS",
                TheoryConfirmed(c) ? CheckOutcome.Satisfied : CheckOutcome.Unsatisfied,
                "Teacher confirmation and the verified full roster are required."
            ),
            Check(
                c,
                snapshot,
                "RESULT_REVIEWS",
                NoPendingReviews(c) ? CheckOutcome.Satisfied : CheckOutcome.Unverified,
                "Unresolved assessment review blocks release."
            ),
        ];
    }

    private static TrainingEvidenceItem PracticalItem(CreditState c, Guid snapshot, PracticalCredit p)
    {
        return new TrainingEvidenceItem
        {
            Id = Guid.NewGuid(),
            SchoolId = c.Training.SchoolId,
            SnapshotId = snapshot,
            EnrollmentId = c.Training.Id,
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
    }

    /// <summary>Whether a field the checklist requires holds for a practical record; null when nothing can evaluate it.</summary>
    private async Task<bool?> PracticalFieldHoldsAsync(
        CreditState c,
        PracticalCredit p,
        string field,
        CancellationToken ct
    )
    {
        return field switch
        {
            "Identity" => p.Record.EnrollmentId == c.Training.Id
                && p.Version.ProgramVersionId == c.Training.ProgramVersionId,
            "TeachingMinutes" => p.Version.TrainingMinutes > 0,
            "Distance" => p.Version.DistanceKm >= 0,
            "Topics" => (await practicalRepository.ListTopicsAsync(p.Version.Id, ct)).Count > 0,
            "ActualInterval" => p.Eligible,
            _ => null,
        };
    }

    private static TrainingEvidenceCheck PracticalFieldCheck(
        CreditState c,
        Guid snapshot,
        string field,
        bool? holds,
        TrainingEvidenceItem item
    )
    {
        return Check(
            c,
            snapshot,
            "PRACTICAL_FIELD",
            OutcomeOf(holds),
            holds is null
                ? "No verified evaluator exists for this required field."
                : "Required practical fact checked.",
            field,
            item.Id
        );
    }

    private static TrainingEvidenceItem TheoryItem(CreditState c, Guid snapshot, TheoryCredit t)
    {
        return new TrainingEvidenceItem
        {
            Id = Guid.NewGuid(),
            SchoolId = c.Training.SchoolId,
            SnapshotId = snapshot,
            EnrollmentId = c.Training.Id,
            LessonId = t.Record.LessonId,
            TheoryAttendanceId = t.Attendance.Id,
            CreditedMinutesAtSnapshot = t.Eligible ? t.Version.TrainingMinutes : 0,
            ObservedState = t.Attendance.Attendance.ToString(),
            Explanation = "Exact own-enrollment attendance row; other learners are excluded.",
        };
    }

    private static TrainingEvidenceItem ResultItem(CreditState c, Guid snapshot, ResultCredit r)
    {
        return new TrainingEvidenceItem
        {
            Id = Guid.NewGuid(),
            SchoolId = c.Training.SchoolId,
            SnapshotId = snapshot,
            EnrollmentId = c.Training.Id,
            ResultVersionId = r.Version.Id,
            ObservedState = r.Status.ToString(),
            Explanation = "Latest version of this performed attempt; historical validity is evaluated separately.",
        };
    }

    /// <summary>The conditions the checklist of the programme names; one it names and nothing evaluates stays unverified.</summary>
    private static IEnumerable<TrainingEvidenceCheck> ConfiguredChecks(
        CreditState c,
        Guid snapshot,
        bool assessmentsComplete
    )
    {
        foreach (var code in c.Policy?.JournalChecks ?? [])
        {
            bool? satisfied = code switch
            {
                "Programme" => c.Policy is not null,
                "Sources" => c.SourcesVerified,
                "ConfirmedPracticalRecords" => PracticalConfirmed(c),
                "ConfirmedTheoryAttendance" => TheoryConfirmed(c),
                "NoPendingReviews" => NoPendingReviews(c),
                "TrainingMinutes" => MinutesComplete(c),
                "RequiredAssessments" => assessmentsComplete,
                _ => null,
            };
            yield return Check(
                c,
                snapshot,
                "CONFIGURED_CHECK",
                OutcomeOf(satisfied),
                satisfied is null
                    ? "Unsupported mandatory policy check requires verified implementation."
                    : "Configured mandatory checklist condition evaluated.",
                code
            );
        }
    }

    private static TrainingEvidenceCheck[] CompletionChecks(CreditState c, Guid snapshot, bool assessmentsComplete)
    {
        return
        [
            Check(
                c,
                snapshot,
                "COMPLETION_MINUTES",
                MinutesComplete(c) ? CheckOutcome.Satisfied : CheckOutcome.Unsatisfied,
                "Both configured training requirements must be satisfied."
            ),
            Check(
                c,
                snapshot,
                "COMPLETION_ASSESSMENTS",
                assessmentsComplete ? CheckOutcome.Satisfied : CheckOutcome.Unsatisfied,
                "All configured required assessments need eligible passed results."
            ),
        ];
    }

    private static CheckOutcome OutcomeOf(bool? holds)
    {
        return holds is null ? CheckOutcome.Unverified
            : holds.Value ? CheckOutcome.Satisfied
            : CheckOutcome.Unsatisfied;
    }

    private static TrainingEvidenceCheck Check(
        CreditState c,
        Guid snapshot,
        string code,
        CheckOutcome outcome,
        string explanation,
        string field = "*",
        Guid? item = null
    )
    {
        return new TrainingEvidenceCheck
        {
            Id = Guid.NewGuid(),
            SchoolId = c.Training.SchoolId,
            SnapshotId = snapshot,
            EnrollmentId = c.Training.Id,
            CheckCode = code,
            FieldCode = field,
            CheckScope = item is null ? CheckScope.Snapshot : CheckScope.EvidenceItem,
            EvidenceItemId = item,
            Outcome = outcome,
            Explanation = explanation,
        };
    }
}
