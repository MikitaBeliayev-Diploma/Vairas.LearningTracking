namespace Vairas.LearningTracking.Business.Services;

public sealed class PlanningService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    ILearningOwners owners,
    ILearningAdmission admission,
    IProgrammeReader programmeReader,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    TimeProvider clock
) : IPlanningService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private DateOnly Today => LearningTime.Today(clock);

    public async Task<LearningPlanDto> PlanAsync(BuildLearningPlanCommand command, CancellationToken ct)
    {
        var x = command.Inputs;
        InputRules.RequireId(x.SchoolId);
        InputRules.RequireId(command.ActorUserId);
        var programVersion = RequireCompleteInputs(x);
        var actor = new LearningActor(
            Guid.Empty,
            command.ActorUserId,
            null,
            null,
            Now.AddSeconds(30),
            Guid.NewGuid().ToString("D"),
            Channel.Integration
        );
        var authority = await admission.AuthorizeAsync(x.SchoolId, actor, null, ct);
        authority.RequireAdministrator();
        var subjects = await ReadSubjectsAsync(x, actor, ct);
        var enrollments = subjects
            .SelectMany(s => s.Resource.Participants)
            .Select(p => p.EnrollmentId)
            .Distinct()
            .Order()
            .ToArray();
        foreach (var enrollment in enrollments)
        {
            await lessonSources.RefreshAsync(x.SchoolId, enrollment, actor, ct);
        }

        var allocations = await owners.AllocationsAsync(x.SchoolId, x.EnrollmentIds ?? [], x.GroupIds ?? [], ct);
        if (allocations.SchoolId != x.SchoolId || allocations.Revision < 0 || allocations.Items is null)
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidAllocationBasis);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(x.SchoolId, false, ct);
        var version = await programRepository.FindVersionAsync(programVersion, ct).RequiredAsync();
        var program = await programRepository.FindAsync(version.ProgramId, ct).RequiredAsync();
        RequireVersionInEffect(program, version);
        var planning = await programRepository.ListPlanningPoliciesAsync(programVersion, ct);
        var credits = await ReadCreditsAsync(enrollments, programVersion, ct);
        var demands = new PlanningDemandBuilder(x, version, planning, credits, allocations);
        var basis = new List<string>();
        foreach (var subject in subjects)
        {
            RequireUsableResource(subject.Resource, x.SchoolId, program);
            demands.Add(subject);
            basis.Add(BasisOf(subject));
        }

        if (demands.Demands.Sum(d => d.Count) > 100)
        {
            throw new UnprocessableEntityException(FailureReasons.PlanningLimitExceeded);
        }

        var basisVersion = Wire.Hash(
            Wire.Save(
                new
                {
                    version.Id,
                    version.Version,
                    authority.SchoolRevision,
                    allocations.Revision,
                    allocations.Items,
                    dependencies = credits
                        .OrderBy(c => c.Key)
                        .Select(c => new { c.Key, c.Value.Training.DependencyRevision }),
                    basis,
                }
            )
        );
        return new(x.SchoolId, programVersion, basisVersion, true, demands.Demands.ToArray());
    }

    /// <summary>A draft names a programme version, teachers, time windows, a period of at most 90 days and whom to plan for.</summary>
    private static Guid RequireCompleteInputs(DraftInputsDto x)
    {
        if (
            x.ProgramVersionId is not Guid programVersion
            || x.TeacherIds is null
            || x.TeacherIds.Length == 0
            || x.Windows is null
            || x.Windows.Length == 0
            || x.PlanningStart is null
            || x.PlanningEnd is null
            || x.PlanningEnd < x.PlanningStart
            || x.PlanningEnd.Value.DayNumber - x.PlanningStart.Value.DayNumber >= 90
            || (x.EnrollmentIds?.Length ?? 0) + (x.GroupIds?.Length ?? 0) == 0
            || x.Windows.Length > 1000
            || x.Windows.Any(w => w is null || w.StartsAt >= w.EndsAt)
            || (x.EnrollmentIds?.Length ?? 0) + (x.GroupIds?.Length ?? 0) > 100
        )
        {
            throw new BadRequestException(FailureReasons.PlanningInputsIncomplete);
        }

        return programVersion;
    }

    /// <summary>Learners first, then groups, each in the order of their identifiers: the basis hash depends on the order.</summary>
    private async Task<List<PlanningSubject>> ReadSubjectsAsync(
        DraftInputsDto x,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var teacher = x.TeacherIds![0];
        var subjects = new List<PlanningSubject>();
        foreach (var enrollment in (x.EnrollmentIds ?? []).Distinct().Order())
        {
            var resource = await owners.ResourcesAsync(x.SchoolId, actor.UserId, enrollment, null, teacher, ct);
            subjects.Add(new(enrollment, null, resource));
        }

        foreach (var group in (x.GroupIds ?? []).Distinct().Order())
        {
            var resource = await owners.ResourcesAsync(x.SchoolId, actor.UserId, null, group, teacher, ct);
            subjects.Add(new(null, group, resource));
        }

        return subjects;
    }

    /// <summary>
    /// AC-054: a programme version that is not legally verified, not in effect or without its journal checklist is a
    /// problem of the draft input, reported as such; 503 stays for sources that could not be read.
    /// </summary>
    private void RequireVersionInEffect(TrainingProgram program, TrainingProgramVersion version)
    {
        if (
            programmeReader.FindPolicy(program, version) is null
            || !version.LegalBasisVerified
            || version.Status == ProgramStatus.Draft
            || version.EffectiveFrom > Today
            || version.EffectiveTo < Today
        )
        {
            throw new UnprocessableEntityException(FailureReasons.ProgrammeVersionUnverified);
        }
    }

    private async Task<Dictionary<Guid, CreditState>> ReadCreditsAsync(
        Guid[] enrollments,
        Guid programVersion,
        CancellationToken ct
    )
    {
        var credits = new Dictionary<Guid, CreditState>();
        foreach (var enrollment in enrollments)
        {
            var c = await creditCalculator.CalculateAsync(enrollment, ct);
            // AC-009: a learner following another programme version is a definite problem of the draft, named as such.
            if (c.Training.ProgramVersionId != programVersion)
            {
                throw new UnprocessableEntityException(FailureReasons.EnrollmentProgrammeMismatch);
            }

            if (!c.SourcesVerified)
            {
                throw new ServiceUnavailableException(FailureReasons.ProgrammeOrProgressUnverified);
            }

            credits.Add(enrollment, c);
        }

        return credits;
    }

    private void RequireUsableResource(PlanningResources r, Guid schoolId, TrainingProgram program)
    {
        if (r.SchoolId == schoolId && r.Category != program.CategoryCode)
        {
            throw new UnprocessableEntityException(FailureReasons.CategoryMismatch);
        }

        if (r.SchoolId == schoolId && r.Participants.Length == 0)
        {
            throw new UnprocessableEntityException(FailureReasons.NoEligibleParticipants);
        }

        if (r.SchoolId != schoolId || r.ValidUntil <= Now || r.BranchId == Guid.Empty)
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidResourceBasis);
        }
    }

    private static string BasisOf(PlanningSubject subject)
    {
        var r = subject.Resource;
        return Wire.Save(
            new
            {
                subject.Enrollment,
                subject.Group,
                r.Category,
                r.BranchId,
                r.Participants,
                r.TeacherIds,
            }
        );
    }
}
