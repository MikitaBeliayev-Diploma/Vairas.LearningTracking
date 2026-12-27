namespace Vairas.LearningTracking.Domain.Rules;

public static class LearningRules
{
    /// <summary>A broken rule is a refusal the caller can act on, not a failure of the service.</summary>
    public static void Require(bool value, FailureReason reason)
    {
        if (!value)
        {
            throw new UnprocessableEntityException(reason);
        }
    }

    public static bool SourceShape(LessonSourceSnapshot source)
    {
        if (
            source.SchoolId == Guid.Empty
            || source.LessonId == Guid.Empty
            || source.LessonRevision < 1
            || source.InstructorId == Guid.Empty
            || !Enum.IsDefined(source.Kind)
        )
        {
            return false;
        }

        if ((source.ActualStart is null) != (source.ActualEnd is null))
        {
            return false;
        }

        if (source.ActualStart is not null && source.ActualEnd <= source.ActualStart)
        {
            return false;
        }

        if (source.PhysicallyCompleted && source.SourceValid && source.ActualStart is null)
        {
            return false;
        }

        return source.Kind == TrainingKind.Practical
            ? source.EnrollmentId is Guid e
                && e != Guid.Empty
                && source.StudentId is Guid st
                && st != Guid.Empty
                && source.VehicleId is Guid v
                && v != Guid.Empty
                && source.GroupId is null
                && source.MembershipRevision is null
            : source.EnrollmentId is null
                && source.StudentId is null
                && source.VehicleId is null
                && source.GroupId is Guid g
                && g != Guid.Empty
                && source.MembershipRevision > 0;
    }

    public static bool SameSource(LessonSourceSnapshot a, LessonSourceSnapshot b)
    {
        return a.SchoolId == b.SchoolId
            && a.LessonId == b.LessonId
            && a.LessonRevision == b.LessonRevision
            && a.Kind == b.Kind
            && a.InstructorId == b.InstructorId
            && a.EnrollmentId == b.EnrollmentId
            && a.StudentId == b.StudentId
            && a.VehicleId == b.VehicleId
            && a.GroupId == b.GroupId
            && a.MembershipRevision == b.MembershipRevision
            && a.ActualStart == b.ActualStart
            && a.ActualEnd == b.ActualEnd
            && a.PhysicallyCompleted == b.PhysicallyCompleted
            && a.SourceValid == b.SourceValid;
    }

    public static void TeachingMinutes(LessonSourceSnapshot source, int minutes, string? explanation)
    {
        Require(
            SourceShape(source) && source.PhysicallyCompleted && source.SourceValid,
            FailureReasons.CompletedSourceRequired
        );
        var physical = (source.ActualEnd!.Value - source.ActualStart!.Value).TotalMinutes;
        Require(minutes > 0 && minutes <= physical, FailureReasons.TrainingMinutesOutsideInterval);
        Require(
            minutes == physical || !string.IsNullOrWhiteSpace(explanation),
            FailureReasons.DurationExplanationRequired
        );
    }

    public static bool PracticalEligible(
        PracticalTrainingRecord record,
        PracticalRecordVersion version,
        LessonSourceSnapshot source,
        LessonSourceState state,
        IEnumerable<PracticalRecordResponse> responses,
        StudentTraining training
    )
    {
        if (
            record.CurrentVersionId != version.Id
            || record.Id != version.RecordId
            || record.EnrollmentId != training.Id
            || version.ProgramVersionId != training.ProgramVersionId
            || source.EnrollmentId != training.Id
            || source.StudentId != training.StudentId
            || source.Kind != TrainingKind.Practical
            || version.SourceSnapshotId != source.Id
            || state.CurrentSnapshotId != source.Id
            || state.Freshness != Freshness.Current
            || version.Validation != Validation.Valid
            || !source.PhysicallyCompleted
            || !source.SourceValid
            || version.TrainingMinutes is null
            || version.DistanceKm is null
            || version.DistanceKm < 0
            || version.TrainingMinutes <= 0
            || source.ActualStart is null
            || source.ActualEnd is null
            || version.TrainingMinutes > (source.ActualEnd.Value - source.ActualStart.Value).TotalMinutes
        )
        {
            return false;
        }

        var current = responses.Where(x => x.RecordVersionId == version.Id).ToArray();
        return !current.Any(x => x.Response == ResponseKind.Dispute)
            && Enum.GetValues<ResponseRole>()
                .All(role => current.Any(x => x.ActorRole == role && x.Response == ResponseKind.Confirm));
    }

    public static bool TheoryEligible(
        TheoryTrainingRecord record,
        TheoryRecordVersion version,
        TheoryAttendance attendance,
        LessonSourceSnapshot source,
        LessonSourceState state,
        StudentTraining training
    )
    {
        return record.CurrentVersionId == version.Id
            && version.RecordId == record.Id
            && attendance.RecordVersionId == version.Id
            && attendance.EnrollmentId == training.Id
            && attendance.StudentId == training.StudentId
            && training.ProgramVersionId is not null
            && attendance.Attendance == Attendance.Present
            && version.Validation == Validation.Valid
            && version.ConfirmedAt is not null
            && version.ConfirmedBy is not null
            && source.Kind == TrainingKind.Theory
            && version.SourceSnapshotId == source.Id
            && state.CurrentSnapshotId == source.Id
            && state.Freshness == Freshness.Current
            && source.PhysicallyCompleted
            && source.SourceValid
            && source.ActualStart is not null
            && source.ActualEnd is not null
            && version.TrainingMinutes > 0
            && version.TrainingMinutes <= (source.ActualEnd.Value - source.ActualStart.Value).TotalMinutes;
    }

    public static void Curriculum(
        TrainingProgramVersion version,
        IReadOnlyList<AssessmentDefinitionVersion> definitions,
        IReadOnlyList<AdmissionRequirement> requirements,
        IReadOnlyList<ProgramRuleSource> sources,
        IReadOnlyList<LessonPlanningPolicy> planning,
        DateOnly today
    )
    {
        ProgrammeTerms(version, sources, today);
        AssessmentScales(definitions);
        AdmissionRequirements(definitions, requirements);
        NoCyclicPrerequisites(definitions, requirements);
        PlanningPolicies(planning);
    }

    /// <summary>Minutes, the period of effect and the verified legal sources of the programme version.</summary>
    private static void ProgrammeTerms(
        TrainingProgramVersion version,
        IReadOnlyList<ProgramRuleSource> sources,
        DateOnly today
    )
    {
        Require(
            version.RequiredTheoryMinutes >= 0
                && version.RequiredPracticalMinutes >= 0
                && version.TheoryMinutesPerUnit > 0
                && version.PracticalMinutesPerUnit > 0,
            FailureReasons.InvalidProgrammeMinutes
        );
        Require(
            version.EffectiveTo is null || version.EffectiveTo >= version.EffectiveFrom,
            FailureReasons.InvalidEffectivePeriod
        );
        Require(
            version.JournalChecklistVersionId is not null
                && version.LegalBasisVerified
                && sources.Count > 0
                && sources.All(s =>
                    s.VerifiedBy is not null
                    && s.VerifiedAt is not null
                    && !string.IsNullOrWhiteSpace(s.SourceEdition)
                    && !string.IsNullOrWhiteSpace(s.Applicability)
                    && Uri.TryCreate(s.SourceUri, UriKind.Absolute, out var uri)
                    && uri.Scheme == "https"
                    && s.EffectiveFrom <= version.EffectiveFrom
                    && (
                        s.EffectiveTo is null || version.EffectiveTo is not null && s.EffectiveTo >= version.EffectiveTo
                    )
                ),
            FailureReasons.VerifiedRulesRequired
        );
        Require(version.EffectiveTo is null || version.EffectiveTo >= today, FailureReasons.ProgrammeExpired);
    }

    /// <summary>Each assessment has a scale its passing mark belongs to, and appears once.</summary>
    private static void AssessmentScales(IReadOnlyList<AssessmentDefinitionVersion> definitions)
    {
        foreach (var d in definitions)
        {
            Require(
                d.MinimumMark < d.MaximumMark && d.PassingMark >= d.MinimumMark && d.PassingMark <= d.MaximumMark,
                FailureReasons.InvalidAssessmentScale
            );
        }

        Require(
            definitions.Select(x => x.Id).Distinct().Count() == definitions.Count,
            FailureReasons.DuplicateDefinition
        );
    }

    /// <summary>A requirement asks either for minutes or for an earlier assessment of the same version.</summary>
    private static void AdmissionRequirements(
        IReadOnlyList<AssessmentDefinitionVersion> definitions,
        IReadOnlyList<AdmissionRequirement> requirements
    )
    {
        foreach (var r in requirements)
        {
            Require(definitions.Any(d => d.Id == r.DefinitionVersionId), FailureReasons.RequirementDefinitionMismatch);
            Require(Enum.IsDefined(r.Kind), FailureReasons.InvalidRequirementKind);
            if (r.Kind is RequirementKind.MinimumTheoryMinutes or RequirementKind.MinimumPracticalMinutes)
            {
                Require(
                    r.MinimumMinutes >= 0 && r.PrerequisiteDefinitionVersionId is null && r.MinimumMark is null,
                    FailureReasons.InvalidMinuteRequirement
                );
            }
            else
            {
                var prerequisite = definitions.SingleOrDefault(d => d.Id == r.PrerequisiteDefinitionVersionId);
                Require(
                    prerequisite is not null && prerequisite.Id != r.DefinitionVersionId && r.MinimumMinutes is null,
                    FailureReasons.InvalidAssessmentPrerequisite
                );
                Require(
                    r.Kind == RequirementKind.AssessmentPassed
                        ? r.MinimumMark is null
                        : r.MinimumMark >= prerequisite!.MinimumMark && r.MinimumMark <= prerequisite.MaximumMark,
                    FailureReasons.InvalidMarkRequirement
                );
            }
        }
    }

    /// <summary>No assessment requires itself through a chain of prerequisites.</summary>
    private static void NoCyclicPrerequisites(
        IReadOnlyList<AssessmentDefinitionVersion> definitions,
        IReadOnlyList<AdmissionRequirement> requirements
    )
    {
        var visiting = new HashSet<Guid>();
        var visited = new HashSet<Guid>();
        void Visit(Guid id)
        {
            if (visited.Contains(id))
            {
                return;
            }

            Require(visiting.Add(id), FailureReasons.CyclicPrerequisites);
            foreach (
                var r in requirements.Where(x =>
                    x.DefinitionVersionId == id && x.PrerequisiteDefinitionVersionId is not null
                )
            )
            {
                Visit(r.PrerequisiteDefinitionVersionId!.Value);
            }

            visiting.Remove(id);
            visited.Add(id);
        }
        foreach (var definition in definitions)
        {
            Visit(definition.Id);
        }
    }

    /// <summary>Theory and practice each have one policy for the length of a lesson.</summary>
    private static void PlanningPolicies(IReadOnlyList<LessonPlanningPolicy> planning)
    {
        foreach (var kind in Enum.GetValues<TrainingKind>())
        {
            var policy = planning.SingleOrDefault(x => x.Kind == kind);
            Require(
                policy is not null
                    && policy.LessonMinutes > 0
                    && policy.MinimumFinalLessonMinutes > 0
                    && policy.MinimumFinalLessonMinutes <= policy.LessonMinutes,
                FailureReasons.PlanningPolicyRequired
            );
        }
    }

    public static int[] SplitDemand(int remaining, LessonPlanningPolicy policy)
    {
        Require(
            remaining >= 0
                && policy.LessonMinutes > 0
                && policy.MinimumFinalLessonMinutes > 0
                && policy.MinimumFinalLessonMinutes <= policy.LessonMinutes,
            FailureReasons.InvalidPlanningPolicy
        );
        var full = remaining / policy.LessonMinutes;
        var rest = remaining % policy.LessonMinutes;
        Require(full <= 1000, FailureReasons.PlanningLimitExceeded);
        Require(
            rest == 0 || policy.AllowShortFinalLesson && rest >= policy.MinimumFinalLessonMinutes,
            FailureReasons.RemainderNotPlannable
        );
        return Enumerable.Repeat(policy.LessonMinutes, full).Concat(rest == 0 ? [] : new[] { rest }).ToArray();
    }

    public static ResultStatus HistoricalStatus(AssessmentResultVersion result, ReadinessDecision? decision)
    {
        if (result.Status != ResultStatus.Recorded)
        {
            return result.Status;
        }

        if (result.ReadinessDecisionId is null)
        {
            return ResultStatus.Recorded;
        }

        if (decision is null || decision.Decision != Decision.Approved || decision.DecidedAt > result.AssessedAt)
        {
            return ResultStatus.ReviewRequired;
        }

        if (decision.InvalidatedAt is null)
        {
            return ResultStatus.Recorded;
        }

        if (decision.InvalidatedAt <= result.AssessedAt)
        {
            return ResultStatus.ReviewRequired;
        }

        if (
            decision.InvalidationScope == InvalidationScope.ProspectiveOnly
            && decision.InvalidationEffectiveAt > result.AssessedAt
        )
        {
            return ResultStatus.Recorded;
        }

        return result.ReviewedInvalidationAt == decision.InvalidatedAt
            ? ResultStatus.Recorded
            : ResultStatus.ReviewRequired;
    }

    public static decimal? Percent(int theory, int practical, int requiredTheory, int requiredPractical)
    {
        var denominator = (long)requiredTheory + requiredPractical;
        return denominator == 0
            ? null
            : decimal.Round(
                100m * (Math.Min(theory, requiredTheory) + (long)Math.Min(practical, requiredPractical)) / denominator,
                2
            );
    }
}
