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
        var resources = new List<(Guid? Enrollment, Guid? Group, PlanningResources Resource)>();
        foreach (var enrollment in (x.EnrollmentIds ?? []).Distinct().Order())
        {
            resources.Add(
                (
                    enrollment,
                    null,
                    await owners.ResourcesAsync(x.SchoolId, actor.UserId, enrollment, null, x.TeacherIds[0], ct)
                )
            );
        }

        foreach (var group in (x.GroupIds ?? []).Distinct().Order())
        {
            resources.Add(
                (null, group, await owners.ResourcesAsync(x.SchoolId, actor.UserId, null, group, x.TeacherIds[0], ct))
            );
        }

        var enrollments = resources
            .SelectMany(r => r.Resource.Participants)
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
        // AC-054: a programme version that is not legally verified, not in effect or without its journal checklist is a
        // problem of the draft input, reported as such; 503 stays for sources that could not be read.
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

        var planning = await programRepository.ListPlanningPoliciesAsync(programVersion, ct);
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
        var demands = new List<PlanningDemandDto>();
        var basis = new List<string>();
        foreach (var resource in resources)
        {
            var r = resource.Resource;
            if (r.SchoolId == x.SchoolId && r.Category != program.CategoryCode)
            {
                throw new UnprocessableEntityException(FailureReasons.CategoryMismatch);
            }

            if (r.SchoolId == x.SchoolId && r.Participants.Length == 0)
            {
                throw new UnprocessableEntityException(FailureReasons.NoEligibleParticipants);
            }

            if (r.SchoolId != x.SchoolId || r.ValidUntil <= Now || r.BranchId == Guid.Empty)
            {
                throw new ServiceUnavailableException(FailureReasons.InvalidResourceBasis);
            }

            foreach (
                var kind in resource.Enrollment is null
                    ? new[] { TrainingKind.Theory }
                    : new[] { TrainingKind.Practical }
            )
            {
                var policy = planning.SingleOrDefault(p => p.Kind == kind)
                    ?? throw new UnprocessableEntityException(FailureReasons.PlanningPolicyRequired);
                var residuals = r
                    .Participants.Select(p =>
                    {
                        var c = credits[p.EnrollmentId];
                        var alreadyAllocated = allocations
                            .Items.Where(a =>
                                a.Kind == kind
                                && a.Status is "Scheduled" or "Completed"
                                && (
                                    kind == TrainingKind.Practical
                                        ? a.EnrollmentId == p.EnrollmentId
                                        : a.GroupId == resource.Group
                                )
                            )
                            .Where(a =>
                                !c.Practical.Any(t => t.Record.LessonId == a.LessonId && t.Eligible)
                                && !c.Theory.Any(t => t.Record.LessonId == a.LessonId && t.Eligible)
                            )
                            .Sum(a => a.Minutes);
                        return Math.Max(
                            0,
                            (
                                kind == TrainingKind.Theory
                                    ? version.RequiredTheoryMinutes - c.TheoryMinutes
                                    : version.RequiredPracticalMinutes - c.PracticalMinutes
                            ) - alreadyAllocated
                        );
                    })
                    .Distinct()
                    .ToArray();
                // A group cannot silently credit or over-allocate learners with different remaining curricula.
                if (residuals.Length != 1)
                {
                    throw new UnprocessableEntityException(FailureReasons.GroupDemandRequiresExplicitSplit);
                }

                var lengths = LearningRules.SplitDemand(residuals[0], policy);
                foreach (var length in lengths.GroupBy(n => n).OrderBy(g => g.Key))
                {
                    var demandId = new Guid(
                        System.Security.Cryptography.SHA256.HashData(
                            System.Text.Encoding.UTF8.GetBytes(
                                $"{programVersion:D}/{resource.Enrollment}/{resource.Group}/{kind}/{length.Key}"
                            )
                        )[..16]
                    );
                    var options = new List<LessonOptionDto>();
                    foreach (var teacher in x.TeacherIds.Intersect(r.TeacherIds).Order())
                    {
                        foreach (var window in x.Windows.OrderBy(w => w.StartsAt))
                        {
                            for (
                                var start = window.StartsAt;
                                start.AddMinutes(length.Key) <= window.EndsAt;
                                start = start.AddMinutes(length.Key)
                            )
                            {
                                var localDate = DateOnly.FromDateTime(
                                    TimeZoneInfo
                                        .ConvertTime(start, TimeZoneInfo.FindSystemTimeZoneById("Europe/Vilnius"))
                                        .DateTime
                                );
                                if (localDate < x.PlanningStart || localDate > x.PlanningEnd)
                                {
                                    continue;
                                }

                                foreach (
                                    var vehicle in kind == TrainingKind.Practical
                                        ? (x.VehicleIds ?? []).Select(v => (Guid?)v)
                                        : new Guid?[] { null }
                                )
                                {
                                    options.Add(
                                        new(
                                            x.SchoolId,
                                            r.BranchId,
                                            teacher,
                                            r.Category,
                                            start,
                                            start.AddMinutes(length.Key),
                                            resource.Enrollment,
                                            resource.Enrollment is null
                                                ? null
                                                : r
                                                    .Participants.Single(p => p.EnrollmentId == resource.Enrollment)
                                                    .StudentId,
                                            vehicle,
                                            resource.Group
                                        )
                                    );
                                    if (options.Count + demands.Sum(d => d.Options.Length) > 1000)
                                    {
                                        throw new UnprocessableEntityException(FailureReasons.PlanningLimitExceeded);
                                    }
                                }
                            }
                        }
                    }

                    if (options.Count == 0)
                    {
                        throw new UnprocessableEntityException(FailureReasons.NoConfiguredPlacementOptions);
                    }

                    demands.Add(new(demandId, kind, length.Key, length.Count(), options.ToArray()));
                }
            }
            basis.Add(
                Wire.Save(
                    new
                    {
                        resource.Enrollment,
                        resource.Group,
                        r.Category,
                        r.BranchId,
                        r.Participants,
                        r.TeacherIds,
                    }
                )
            );
        }
        if (demands.Sum(d => d.Count) > 100)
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
        return new(x.SchoolId, programVersion, basisVersion, true, demands.ToArray());
    }
}
