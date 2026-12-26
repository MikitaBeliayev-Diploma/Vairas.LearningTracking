namespace Vairas.LearningTracking.Business.Services;

public sealed class ReadinessService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    IStudentTrainingRepository trainingRepository,
    IReadinessRepository readinessRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    TimeProvider clock
) : IReadinessService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private static ProgressResponse ProgressDto(CreditState c)
    {
        var theoryDeficit = Math.Max(0, c.Version.RequiredTheoryMinutes - c.TheoryMinutes);
        var practicalDeficit = Math.Max(0, c.Version.RequiredPracticalMinutes - c.PracticalMinutes);
        var outstanding = new List<string>();
        if (!c.SourcesVerified)
        {
            outstanding.Add("Source or applicable policy verification is unavailable.");
        }

        if (theoryDeficit > 0)
        {
            outstanding.Add($"{theoryDeficit} theory minutes remain.");
        }

        if (practicalDeficit > 0)
        {
            outstanding.Add($"{practicalDeficit} practical minutes remain.");
        }

        var disputes = c.Practical.Count(x => x.Responses.Any(r => r.Response == ResponseKind.Dispute));
        var pending =
            c.Practical.Count(x => !x.Eligible && !x.Responses.Any(r => r.Response == ResponseKind.Dispute))
            + c.Theory.Count(x => !x.Eligible && x.Attendance.Attendance == Attendance.Present);
        return new(
            c.Training.Id,
            c.TheoryMinutes,
            c.PracticalMinutes,
            LearningRules.Percent(
                c.TheoryMinutes,
                c.PracticalMinutes,
                c.Version.RequiredTheoryMinutes,
                c.Version.RequiredPracticalMinutes
            ),
            outstanding.ToArray(),
            pending,
            disputes,
            theoryDeficit,
            practicalDeficit,
            c.Training.DependencyRevision,
            c.SourcesVerified,
            ProgramVersionId: c.Version.Id,
            ProgramVersion: c.Version.Version
        );
    }

    public async Task<ProgressResponse> ProgressAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        await admission.AuthorizeAsync(school, actor, enrollment, ct);
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            var training = await trainingRepository.FindAsync(enrollment, ct);
            if (training?.ProgramVersionId is null)
            {
                return new(
                    enrollment,
                    0,
                    0,
                    null,
                    ["An applicable programme has not been assigned."],
                    0,
                    0,
                    null,
                    null,
                    training?.DependencyRevision ?? 0,
                    false,
                    "AwaitingProgramme"
                );
            }
        }
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        admission.Admit(actor);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return ProgressDto(await creditCalculator.CalculateAsync(enrollment, ct));
    }

    public async Task<CommandResult<ReadinessResponse>> EvaluateAsync(
        Guid school,
        Guid enrollment,
        EvaluateReadinessRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(request.AssessmentDefinitionVersionId);
        var authority = await admission.AuthorizeAsync(school, actor, enrollment, ct);
        authority.RequireActiveEnrollment();
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            "EvaluateReadiness",
            enrollment,
            request,
            actor,
            authority,
            async () =>
            {
                var c = await creditCalculator.CalculateAsync(enrollment, ct);
                var definition = await programRepository
                    .FindDefinitionVersionAsync(request.AssessmentDefinitionVersionId, ct)
                    .RequiredAsync();
                if (
                    definition.ProgramVersionId != c.Training.ProgramVersionId
                    || definition.Stage != AssessmentStage.Final
                )
                {
                    throw new UnprocessableEntityException(FailureReasons.FinalDefinitionRequired);
                }

                var requirements = await programRepository.ListRequirementsOfDefinitionAsync(definition.Id, ct);
                var results = ReadinessRules.Evaluate(c, requirements);
                var root = await readinessRepository.FindByDefinitionAsync(enrollment, definition.Id, ct);
                if (root is null)
                {
                    root = new AssessmentReadiness
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = school,
                        EnrollmentId = enrollment,
                        ProgramVersionId = definition.ProgramVersionId,
                        DefinitionVersionId = definition.Id,
                    };
                    readinessRepository.Add(root);
                }
                // AC-064/AC-066: only the assessor's own decision changes readiness. While the evidence is unchanged, a repeated
                // evaluation keeps a standing approval for everyone, and a non-approval can be reopened only by an assessor or an
                // administrator. New evidence always allows a new evaluation: a material change has already invalidated the
                // approval (Touch), and an approval whose assessment was recorded is spent, while the recorded result keeps its
                // own link to that decision.
                if (root.CurrentDecisionId is Guid standingId && root.CurrentEvaluationId is Guid standingEvaluation)
                {
                    var standing = await readinessRepository.FindDecisionAsync(standingId, ct).RequiredAsync();
                    var unchanged =
                        standing.InvalidatedAt is null
                        && (
                            await readinessRepository.FindEvaluationAsync(standingEvaluation, ct).RequiredAsync()
                        ).DependencyRevision == c.Training.DependencyRevision;
                    var keep =
                        unchanged
                        && (
                            standing.Decision == Decision.Approved
                            || !(authority.Administrator || authority.Teacher && authority.Assessor)
                        );
                    if (keep)
                    {
                        return await ReadinessDto(root, ct);
                    }
                }
                var evaluation = new ReadinessEvaluation
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    ReadinessId = root.Id,
                    EnrollmentId = enrollment,
                    DefinitionVersionId = definition.Id,
                    DependencyRevision = c.Training.DependencyRevision,
                    FormalStatus =
                        !c.SourcesVerified || results.Any(x => x.Status == FormalStatus.Unverified)
                            ? FormalStatus.Unverified
                        : results.All(x => x.Status == FormalStatus.Satisfied) ? FormalStatus.Satisfied
                        : FormalStatus.Incomplete,
                    EvaluatedAt = Now,
                    EvaluatedBy = actor.UserId,
                    Explanation =
                        "Current pre-assessment prerequisites; future assessment duration and outcome are excluded.",
                };
                readinessRepository.Add(evaluation);
                foreach (var r in results)
                {
                    readinessRepository.Add(
                        new ReadinessRequirementResult
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = school,
                            EvaluationId = evaluation.Id,
                            DefinitionVersionId = definition.Id,
                            RequirementId = r.RequirementId,
                            Status = r.Status,
                            ObservedMinutes = r.ObservedMinutes,
                            ObservedMark = r.ObservedMark,
                            Explanation = r.Explanation,
                        }
                    );
                }

                foreach (var p in c.Practical.Where(x => x.Eligible))
                {
                    readinessRepository.Add(
                        new ReadinessEvidenceBasis
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = school,
                            EnrollmentId = enrollment,
                            EvaluationId = evaluation.Id,
                            LessonId = p.Record.LessonId,
                            PracticalRecordVersionId = p.Version.Id,
                            ObservedMinutes = p.Version.TrainingMinutes,
                        }
                    );
                }

                foreach (var t in c.Theory.Where(x => x.Eligible))
                {
                    readinessRepository.Add(
                        new ReadinessEvidenceBasis
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = school,
                            EnrollmentId = enrollment,
                            EvaluationId = evaluation.Id,
                            LessonId = t.Record.LessonId,
                            TheoryAttendanceId = t.Attendance.Id,
                            ObservedMinutes = t.Version.TrainingMinutes,
                        }
                    );
                }

                foreach (
                    var r in c.Results.Where(x =>
                        x.Status == ResultStatus.Recorded
                        && requirements.Any(q => q.PrerequisiteDefinitionVersionId == x.Attempt.DefinitionVersionId)
                    )
                )
                {
                    readinessRepository.Add(
                        new ReadinessEvidenceBasis
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = school,
                            EnrollmentId = enrollment,
                            EvaluationId = evaluation.Id,
                            ResultVersionId = r.Version.Id,
                        }
                    );
                }

                root.CurrentEvaluationId = evaluation.Id;
                root.CurrentDecisionId = null;
                root.Revision++;
                await unitOfWork.SaveChangesAsync(ct);
                return await ReadinessDto(root, ct);
            },
            ct
        );
    }

    private async Task<ReadinessResponse> ReadinessDto(AssessmentReadiness root, CancellationToken ct)
    {
        var evaluation = await readinessRepository
            .FindEvaluationAsync(root.CurrentEvaluationId!.Value, ct)
            .RequiredAsync();
        var requirements = await readinessRepository.ListRequirementResultsAsync(evaluation.Id, ct);
        var decision = root.CurrentDecisionId is Guid id
            ? await readinessRepository.FindDecisionAsync(id, ct).RequiredAsync()
            : null;
        var training = await trainingRepository.FindAsync(root.EnrollmentId, ct).RequiredAsync();
        var stale = training.DependencyRevision != evaluation.DependencyRevision || decision?.InvalidatedAt is not null;
        var status =
            stale ? "ReevaluationRequired"
            : evaluation.FormalStatus != FormalStatus.Satisfied ? "RequirementsIncomplete"
            : decision is null ? "AwaitingAssessor"
            : decision.Decision.ToString();
        return new(
            evaluation.Id,
            root.Id,
            root.EnrollmentId,
            root.DefinitionVersionId,
            root.Revision,
            evaluation.FormalStatus,
            status,
            requirements
                .OrderBy(x => x.RequirementId)
                .Select(x => new RequirementResult(
                    x.RequirementId,
                    x.Status,
                    x.ObservedMinutes,
                    x.ObservedMark,
                    x.Explanation
                ))
                .ToArray(),
            decision?.Id,
            decision?.Decision,
            stale,
            decision?.InvalidatedAt
        );
    }

    public async Task<CommandResult<ReadinessResponse>> DecideAsync(
        Guid school,
        Guid enrollment,
        ReadinessDecisionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(request.EvaluationId);
        InputRules.RequireText(request.Reason);
        if (!Enum.IsDefined(request.Decision))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeAsync(school, actor, enrollment, ct);
        authority.RequireAssessor();
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            "DecideReadiness",
            enrollment,
            request,
            actor,
            authority,
            async () =>
            {
                var evaluation = await readinessRepository
                    .FindEvaluationAsync(request.EvaluationId, ct)
                    .RequiredAsync();
                if (evaluation.EnrollmentId != enrollment)
                {
                    throw new NotFoundException(FailureReasons.NotFound);
                }

                var root = await readinessRepository.FindAsync(evaluation.ReadinessId, ct).RequiredAsync();
                if (
                    root.Revision != request.ExpectedRevision
                    || root.CurrentEvaluationId != evaluation.Id
                    || root.CurrentDecisionId is not null
                )
                {
                    throw new ConflictException(FailureReasons.ReadinessEvaluationStale);
                }

                var c = await creditCalculator.CalculateAsync(enrollment, ct);
                if (request.Decision == Decision.Approved)
                {
                    var current = ReadinessRules.Evaluate(
                        c,
                        await programRepository.ListRequirementsOfDefinitionAsync(evaluation.DefinitionVersionId, ct)
                    );
                    if (
                        evaluation.DependencyRevision != c.Training.DependencyRevision
                        || !c.SourcesVerified
                        || evaluation.FormalStatus != FormalStatus.Satisfied
                        || current.Any(x => x.Status != FormalStatus.Satisfied)
                    )
                    {
                        throw new UnprocessableEntityException(FailureReasons.ReadinessRequirementsNotSatisfied);
                    }
                }
                var decision = new ReadinessDecision
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    ReadinessId = root.Id,
                    EvaluationId = evaluation.Id,
                    EnrollmentId = enrollment,
                    ActorId = actor.UserId,
                    DecidedAt = Now,
                    Decision = request.Decision,
                    Reason = request.Reason,
                    AuthorityBasis = authority.AuthorityBasis,
                    CommandId = operation,
                };
                readinessRepository.Add(decision);
                root.CurrentDecisionId = decision.Id;
                root.Revision++;
                await unitOfWork.SaveChangesAsync(ct);
                return await ReadinessDto(root, ct);
            },
            ct
        );
    }

    public async Task<ReadinessResponse[]> ReadinessAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        await admission.AuthorizeAsync(school, actor, enrollment, ct);
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var result = new List<ReadinessResponse>();
        foreach (var root in await readinessRepository.ListByEnrollmentAsync(enrollment, ct))
        {
            result.Add(await ReadinessDto(root, ct));
        }

        return result.ToArray();
    }

    /// <summary>R.25 / AC-064: the whole decision history of the enrollment's readiness, newest first, for whoever may read
    /// its readiness.</summary>
    public async Task<ReadinessDecisionHistoryItem[]> ReadinessDecisionsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        await admission.AuthorizeAsync(school, actor, enrollment, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var roots = (await readinessRepository.ListByEnrollmentAsync(enrollment, ct)).ToDictionary(x => x.Id);
        var ids = roots.Keys.ToArray();
        return (await readinessRepository.ListDecisionsOfReadinessAsync(ids, ct))
            .OrderByDescending(x => x.DecidedAt)
            .ThenBy(x => x.Id)
            .Select(x => new ReadinessDecisionHistoryItem(
                x.Id,
                x.ReadinessId,
                roots[x.ReadinessId].DefinitionVersionId,
                roots[x.ReadinessId].ProgramVersionId,
                x.EvaluationId,
                x.Decision,
                x.Reason,
                x.ActorId,
                x.DecidedAt,
                x.AuthorityBasis,
                roots[x.ReadinessId].CurrentDecisionId == x.Id && x.InvalidatedAt is null,
                x.InvalidatedAt,
                x.InvalidationReason
            ))
            .ToArray();
    }
}
