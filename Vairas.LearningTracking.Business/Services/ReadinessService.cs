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
    IReadinessReader readinessReader,
    TimeProvider clock
) : IReadinessService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<ProgressDto> ProgressAsync(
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
        return ProgressMappings.ToDto(await creditCalculator.CalculateAsync(enrollment, ct));
    }

    public async Task<CommandOutcome<ReadinessDto>> EvaluateAsync(
        Guid school,
        Guid enrollment,
        EvaluateReadinessCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(command.AssessmentDefinitionVersionId);
        var authority = await admission.AuthorizeAsync(school, actor, enrollment, ct);
        authority.RequireActiveEnrollment();
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            "EvaluateReadiness",
            enrollment,
            command,
            actor,
            authority,
            () =>
                RecordEvaluationAsync(school, enrollment, command.AssessmentDefinitionVersionId, actor, authority, ct),
            ct
        );
    }

    public async Task<ReadinessDto[]> ReadinessAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        await admission.AuthorizeAsync(school, actor, enrollment, ct);
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var result = new List<ReadinessDto>();
        foreach (var root in await readinessRepository.ListByEnrollmentAsync(enrollment, ct))
        {
            result.Add(await readinessReader.ReadAsync(root, ct));
        }

        return result.ToArray();
    }

    private async Task<ReadinessDto> RecordEvaluationAsync(
        Guid school,
        Guid enrollment,
        Guid definitionVersionId,
        LearningActor actor,
        LearningAuthority authority,
        CancellationToken ct
    )
    {
        var c = await creditCalculator.CalculateAsync(enrollment, ct);
        var definition = await programRepository.FindDefinitionVersionAsync(definitionVersionId, ct).RequiredAsync();
        if (definition.ProgramVersionId != c.Training.ProgramVersionId || definition.Stage != AssessmentStage.Final)
        {
            throw new UnprocessableEntityException(FailureReasons.FinalDefinitionRequired);
        }

        var requirements = await programRepository.ListRequirementsOfDefinitionAsync(definition.Id, ct);
        var results = ReadinessRules.Evaluate(c, requirements);
        var root = await FindOrAddReadinessAsync(school, enrollment, definition, ct);
        if (await StandingDecisionHoldsAsync(root, c, authority, ct))
        {
            return await readinessReader.ReadAsync(root, ct);
        }

        var evaluation = AddEvaluation(school, root, c, results, actor);
        AddEvidenceBasis(evaluation, c, requirements);
        root.Evaluate(evaluation.Id);
        await unitOfWork.SaveChangesAsync(ct);
        return await readinessReader.ReadAsync(root, ct);
    }

    private async Task<AssessmentReadiness> FindOrAddReadinessAsync(
        Guid school,
        Guid enrollment,
        AssessmentDefinitionVersion definition,
        CancellationToken ct
    )
    {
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

        return root;
    }

    /// <summary>
    /// AC-064/AC-066: only the assessor's own decision changes readiness. While the evidence is unchanged, a repeated
    /// evaluation keeps a standing approval for everyone, and a non-approval can be reopened only by an assessor or an
    /// administrator. New evidence always allows a new evaluation: a material change has already invalidated the
    /// approval (Touch), and an approval whose assessment was recorded is spent, while the recorded result keeps its
    /// own link to that decision.
    /// </summary>
    private async Task<bool> StandingDecisionHoldsAsync(
        AssessmentReadiness root,
        CreditState c,
        LearningAuthority authority,
        CancellationToken ct
    )
    {
        if (root.CurrentDecisionId is not Guid standingId || root.CurrentEvaluationId is not Guid standingEvaluation)
        {
            return false;
        }

        var standing = await readinessRepository.FindDecisionAsync(standingId, ct).RequiredAsync();
        var unchanged =
            standing.InvalidatedAt is null
            && (
                await readinessRepository.FindEvaluationAsync(standingEvaluation, ct).RequiredAsync()
            ).DependencyRevision == c.Training.DependencyRevision;
        return unchanged
            && (
                standing.Decision == Decision.Approved
                || !(authority.Administrator || authority.Teacher && authority.Assessor)
            );
    }

    private ReadinessEvaluation AddEvaluation(
        Guid school,
        AssessmentReadiness root,
        CreditState c,
        RequirementCheckDto[] results,
        LearningActor actor
    )
    {
        var evaluation = new ReadinessEvaluation
        {
            Id = Guid.NewGuid(),
            SchoolId = school,
            ReadinessId = root.Id,
            EnrollmentId = root.EnrollmentId,
            DefinitionVersionId = root.DefinitionVersionId,
            DependencyRevision = c.Training.DependencyRevision,
            FormalStatus =
                !c.SourcesVerified || results.Any(x => x.Status == FormalStatus.Unverified) ? FormalStatus.Unverified
                : results.All(x => x.Status == FormalStatus.Satisfied) ? FormalStatus.Satisfied
                : FormalStatus.Incomplete,
            EvaluatedAt = Now,
            EvaluatedBy = actor.UserId,
            Explanation = "Current pre-assessment prerequisites; future assessment duration and outcome are excluded.",
        };
        readinessRepository.Add(evaluation);
        foreach (var r in results)
        {
            readinessRepository.Add(
                new ReadinessRequirementResult
                {
                    Id = Guid.NewGuid(),
                    SchoolId = evaluation.SchoolId,
                    EvaluationId = evaluation.Id,
                    DefinitionVersionId = evaluation.DefinitionVersionId,
                    RequirementId = r.RequirementId,
                    Status = r.Status,
                    ObservedMinutes = r.ObservedMinutes,
                    ObservedMark = r.ObservedMark,
                    Explanation = r.Explanation,
                }
            );
        }

        return evaluation;
    }

    /// <summary>What the evaluation counted: the credited lessons and the recorded results its requirements refer to.</summary>
    private void AddEvidenceBasis(
        ReadinessEvaluation evaluation,
        CreditState c,
        IReadOnlyList<AdmissionRequirement> requirements
    )
    {
        foreach (var p in c.Practical.Where(x => x.Eligible))
        {
            readinessRepository.Add(
                new ReadinessEvidenceBasis
                {
                    Id = Guid.NewGuid(),
                    SchoolId = evaluation.SchoolId,
                    EnrollmentId = evaluation.EnrollmentId,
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
                    SchoolId = evaluation.SchoolId,
                    EnrollmentId = evaluation.EnrollmentId,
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
                    SchoolId = evaluation.SchoolId,
                    EnrollmentId = evaluation.EnrollmentId,
                    EvaluationId = evaluation.Id,
                    ResultVersionId = r.Version.Id,
                }
            );
        }
    }
}
