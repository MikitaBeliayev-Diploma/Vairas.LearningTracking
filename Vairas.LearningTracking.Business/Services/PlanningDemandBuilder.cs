namespace Vairas.LearningTracking.Business.Services;

/// <summary>The lessons each learner or group still needs under a programme version, with every slot they could take.</summary>
public sealed class PlanningDemandBuilder(
    DraftInputsDto inputs,
    TrainingProgramVersion version,
    IReadOnlyList<LessonPlanningPolicy> policies,
    IReadOnlyDictionary<Guid, CreditState> credits,
    Allocations allocations
)
{
    private const int MostOptions = 1000;

    private readonly List<PlanningDemandDto> demands = [];

    public IReadOnlyList<PlanningDemandDto> Demands => demands;

    public void Add(PlanningSubject subject)
    {
        var kind = subject.Enrollment is null ? TrainingKind.Theory : TrainingKind.Practical;
        var policy = policies.SingleOrDefault(p => p.Kind == kind)
            ?? throw new UnprocessableEntityException(FailureReasons.PlanningPolicyRequired);
        var lengths = LearningRules.SplitDemand(RemainingMinutes(subject, kind), policy);
        foreach (var length in lengths.GroupBy(n => n).OrderBy(g => g.Key))
        {
            var options = Options(subject, kind, length.Key);
            if (options.Count == 0)
            {
                throw new UnprocessableEntityException(FailureReasons.NoConfiguredPlacementOptions);
            }

            demands.Add(new(DemandId(subject, kind, length.Key), kind, length.Key, length.Count(), options.ToArray()));
        }
    }

    /// <summary>A group cannot silently credit or over-allocate learners with different remaining curricula.</summary>
    private int RemainingMinutes(PlanningSubject subject, TrainingKind kind)
    {
        var residuals = subject
            .Resource.Participants.Select(p => RemainingMinutes(subject, kind, p.EnrollmentId))
            .Distinct()
            .ToArray();
        if (residuals.Length != 1)
        {
            throw new UnprocessableEntityException(FailureReasons.GroupDemandRequiresExplicitSplit);
        }

        return residuals[0];
    }

    /// <summary>What the programme requires minus what is credited and what is already planned and not yet credited.</summary>
    private int RemainingMinutes(PlanningSubject subject, TrainingKind kind, Guid enrollmentId)
    {
        var c = credits[enrollmentId];
        var alreadyAllocated = allocations
            .Items.Where(a =>
                a.Kind == kind
                && a.Status is "Scheduled" or "Completed"
                && (kind == TrainingKind.Practical ? a.EnrollmentId == enrollmentId : a.GroupId == subject.Group)
            )
            .Where(a =>
                !c.Practical.Any(t => t.Record.LessonId == a.LessonId && t.Eligible)
                && !c.Theory.Any(t => t.Record.LessonId == a.LessonId && t.Eligible)
            )
            .Sum(a => a.Minutes);
        var required =
            kind == TrainingKind.Theory
                ? version.RequiredTheoryMinutes - c.TheoryMinutes
                : version.RequiredPracticalMinutes - c.PracticalMinutes;
        return Math.Max(0, required - alreadyAllocated);
    }

    /// <summary>The same demand keeps its identifier from one draft to the next.</summary>
    private Guid DemandId(PlanningSubject subject, TrainingKind kind, int minutes)
    {
        return new Guid(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(
                    $"{version.Id:D}/{subject.Enrollment}/{subject.Group}/{kind}/{minutes}"
                )
            )[..16]
        );
    }

    private List<LessonOptionDto> Options(PlanningSubject subject, TrainingKind kind, int minutes)
    {
        var resource = subject.Resource;
        var options = new List<LessonOptionDto>();
        foreach (var teacher in inputs.TeacherIds!.Intersect(resource.TeacherIds).Order())
        {
            foreach (var start in Starts(minutes))
            {
                foreach (var vehicle in Vehicles(kind))
                {
                    options.Add(
                        new(
                            inputs.SchoolId,
                            resource.BranchId,
                            teacher,
                            resource.Category,
                            start,
                            start.AddMinutes(minutes),
                            subject.Enrollment,
                            StudentOf(subject),
                            vehicle,
                            subject.Group
                        )
                    );
                    if (options.Count + demands.Sum(d => d.Options.Length) > MostOptions)
                    {
                        throw new UnprocessableEntityException(FailureReasons.PlanningLimitExceeded);
                    }
                }
            }
        }

        return options;
    }

    /// <summary>Back-to-back starts inside each window, on the days of the planning period in Lithuania.</summary>
    private IEnumerable<DateTimeOffset> Starts(int minutes)
    {
        foreach (var window in inputs.Windows!.OrderBy(w => w.StartsAt))
        {
            for (
                var start = window.StartsAt;
                start.AddMinutes(minutes) <= window.EndsAt;
                start = start.AddMinutes(minutes)
            )
            {
                var localDate = DateOnly.FromDateTime(
                    TimeZoneInfo.ConvertTime(start, TimeZoneInfo.FindSystemTimeZoneById("Europe/Vilnius")).DateTime
                );
                if (localDate >= inputs.PlanningStart && localDate <= inputs.PlanningEnd)
                {
                    yield return start;
                }
            }
        }
    }

    private IEnumerable<Guid?> Vehicles(TrainingKind kind)
    {
        return kind == TrainingKind.Practical ? (inputs.VehicleIds ?? []).Select(v => (Guid?)v) : [null];
    }

    private static Guid? StudentOf(PlanningSubject subject)
    {
        return subject.Enrollment is null
            ? null
            : subject.Resource.Participants.Single(p => p.EnrollmentId == subject.Enrollment).StudentId;
    }
}
