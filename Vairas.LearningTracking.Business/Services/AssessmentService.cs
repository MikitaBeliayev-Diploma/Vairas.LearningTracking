namespace Vairas.LearningTracking.Business.Services;

public sealed class AssessmentService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    IReadinessRepository readinessRepository,
    IAssessmentRepository assessmentRepository,
    IOutboxRepository outboxRepository,
    ILearningOwners owners,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IReadinessWithdrawal readinessWithdrawal,
    IProgrammeReader programmeReader,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    IAssessmentTopicMarks topicMarks,
    TimeProvider clock
) : IAssessmentService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<CommandOutcome<AssessmentDto>> AssessAsync(
        RecordAssessmentResultCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(command.EnrollmentId);
        InputRules.RequireId(command.AssessmentDefinitionVersionId);
        if (command.AssessedAt == default || command.AssessedAt > Now || command.Comment?.Length > 2000)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeAsync(command.SchoolId, actor, command.EnrollmentId, ct);
        authority.RequireAssessor();
        if (actor.TeacherId is null)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        await lessonSources.RefreshAsync(command.SchoolId, command.EnrollmentId, actor, ct);
        if (command.AppointmentId is not null)
        {
            await VerifyAppointment(command, actor, ct);
        }

        return await operationJournal.ExecuteAsync(
            command.SchoolId,
            operation,
            "RecordAssessment",
            command.EnrollmentId,
            command,
            actor,
            authority,
            () => RecordAsync(command, operation, actor, ct),
            ct
        );
    }

    public async Task<AssessmentDto[]> AssessmentsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        await admission.AuthorizeAsync(school, actor, enrollment, ct);
        await lessonSources.RefreshAsync(school, enrollment, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var attempts = await assessmentRepository.ListByEnrollmentAsync(enrollment, ct);
        var versions = await assessmentRepository.ListResultVersionsOfEnrollmentAsync(enrollment, ct);
        var decisions = await readinessRepository.ListDecisionsAsync(enrollment, ct);
        return attempts
            .OrderBy(x => x.AttemptNumber)
            .Select(a =>
            {
                var r = versions.Where(x => x.AssessmentId == a.Id).MaxBy(x => x.Version)!;
                return AssessmentMappings.ToDto(a, r, decisions.SingleOrDefault(x => x.Id == r.ReadinessDecisionId));
            })
            .ToArray();
    }

    private async Task VerifyAppointment(
        RecordAssessmentResultCommand command,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var appointment = await owners.AppointmentAsync(command.SchoolId, command.AppointmentId!.Value, ct);
        if (
            appointment.SchoolId != command.SchoolId
            || appointment.EnrollmentId != command.EnrollmentId
            || appointment.DefinitionVersionId != command.AssessmentDefinitionVersionId
            || appointment.TeacherId != actor.TeacherId
            || appointment.Status == "Cancelled"
            || command.AssessedAt < appointment.StartsAt
            || command.AssessedAt > appointment.EndsAt
        )
        {
            throw new UnprocessableEntityException(FailureReasons.AssessmentAppointmentMismatch);
        }
    }

    public async Task<AssessmentVersionDto[]> AssessmentHistoryAsync(
        Guid school,
        Guid assessment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        Assessment attempt;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            attempt = await assessmentRepository.FindAsync(assessment, ct).RequiredAsync();
        }

        await admission.AuthorizeAsync(school, actor, attempt.EnrollmentId, ct);
        await lessonSources.RefreshAsync(school, attempt.EnrollmentId, actor, ct);
        admission.Admit(actor);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var versions = await assessmentRepository.ListResultVersionsAsync(assessment, ct);
        var versionIds = versions.Select(x => x.Id).ToArray();
        var marks = await assessmentRepository.ListTopicResultsAsync(versionIds, ct);
        var decisions = await readinessRepository.ListDecisionsAsync(attempt.EnrollmentId, ct);
        var maximum = versions.Max(x => x.Version);
        return versions
            .OrderBy(x => x.Version)
            .Select(v => new AssessmentVersionDto(
                v.Id,
                v.Version,
                v.Version == maximum,
                v.Mark,
                v.Outcome,
                v.Status,
                LearningRules.HistoricalStatus(v, decisions.SingleOrDefault(d => d.Id == v.ReadinessDecisionId)),
                v.AssessedAt,
                v.RecordedAt,
                v.RecordedBy,
                v.CorrectionReason,
                v.ReviewedInvalidationAt,
                marks
                    .Where(m => m.ResultVersionId == v.Id)
                    .Select(m => new TopicMarkDto(m.AssessmentTopicId, m.Mark, m.Comment))
                    .ToArray()
            ))
            .ToArray();
    }

    private async Task<AssessmentDto> RecordAsync(
        RecordAssessmentResultCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var (training, _, programme, _) = await programmeReader.ResolveAsync(command.EnrollmentId, ct);
        var definition = await programRepository
            .FindDefinitionVersionAsync(command.AssessmentDefinitionVersionId, ct)
            .RequiredAsync();
        if (definition.ProgramVersionId != programme.Id || command.AssessedAt < training.CreatedAt)
        {
            throw new UnprocessableEntityException(FailureReasons.AssessmentProgrammeMismatch);
        }

        definition.RequireMark(command.Mark);
        var decision = await ApprovalOfAsync(command, training, definition, ct);
        var attempt = await AddAttemptAsync(command, training, definition, ct);
        var result = new AssessmentResultVersion
        {
            Id = Guid.NewGuid(),
            SchoolId = command.SchoolId,
            AssessmentId = attempt.Id,
            EnrollmentId = training.Id,
            DefinitionVersionId = definition.Id,
            Version = 1,
            CommandId = operation,
            Status = ResultStatus.Recorded,
            AssessorId = actor.TeacherId!.Value,
            AssessedAt = command.AssessedAt.ToUniversalTime(),
            RecordedBy = actor.UserId,
            RecordedAt = LearningTime.NotBefore(Now, command.AssessedAt.ToUniversalTime()),
            Mark = command.Mark,
            Outcome = command.Mark >= definition.PassingMark ? Outcome.Passed : Outcome.Failed,
            ReadinessId = decision?.ReadinessId,
            ReadinessDecisionId = decision?.Id,
            Comment = command.Comment,
        };
        assessmentRepository.Add(result);
        await topicMarks.RecordAsync(definition, result, command.TopicMarks, ct);
        await readinessWithdrawal.RecordChangeAsync(
            command.SchoolId,
            [training.Id],
            actor,
            "ASSESSMENT_RESULT_RECORDED",
            ct,
            InvalidationScope.ProspectiveOnly,
            preserveDecision: decision?.Id
        );
        outboxRepository.Add(
            LearningEvents.Create(
                command.SchoolId,
                attempt.Id,
                attempt.Revision,
                result.Outcome == Outcome.Passed
                    ? LearningEventTypes.AssessmentPassed
                    : LearningEventTypes.AssessmentFailed,
                new AssessmentCompletedEvent(command.SchoolId, training.Id, attempt.Id, result.AssessedAt),
                actor,
                Now
            )
        );
        return AssessmentMappings.ToDto(attempt, result, decision);
    }

    /// <summary>
    /// A final assessment is held under the current approval of readiness, given before the assessment on evidence
    /// that still holds. A midterm assessment names no approval.
    /// </summary>
    private async Task<ReadinessDecision?> ApprovalOfAsync(
        RecordAssessmentResultCommand command,
        StudentTraining training,
        AssessmentDefinitionVersion definition,
        CancellationToken ct
    )
    {
        if (definition.Stage != AssessmentStage.Final)
        {
            if (command.ReadinessDecisionId is not null)
            {
                throw new UnprocessableEntityException(FailureReasons.MidtermHasNoFinalReadiness);
            }

            return null;
        }

        if (command.ReadinessDecisionId is not Guid decisionId)
        {
            throw new UnprocessableEntityException(FailureReasons.CurrentReadinessApprovalRequired);
        }

        var decision = await readinessRepository.FindDecisionAsync(decisionId, ct).RequiredAsync();
        var root = await readinessRepository.FindAsync(decision.ReadinessId, ct).RequiredAsync();
        var evaluation = await readinessRepository.FindEvaluationAsync(decision.EvaluationId, ct).RequiredAsync();
        var c = await creditCalculator.CalculateAsync(command.EnrollmentId, ct);
        if (
            decision.EnrollmentId != training.Id
            || root.DefinitionVersionId != definition.Id
            || root.CurrentDecisionId != decision.Id
            || decision.Decision != Decision.Approved
            || decision.InvalidatedAt is not null
            || decision.DecidedAt > command.AssessedAt
            || evaluation.DependencyRevision != training.DependencyRevision
            || !c.SourcesVerified
            || ReadinessRules
                .Evaluate(c, await programRepository.ListRequirementsOfDefinitionAsync(definition.Id, ct))
                .Any(x => x.Status != FormalStatus.Satisfied)
        )
        {
            throw new UnprocessableEntityException(FailureReasons.CurrentReadinessApprovalRequired);
        }

        return decision;
    }

    /// <summary>Each performed assessment is a new attempt; an appointment is recorded once.</summary>
    private async Task<Assessment> AddAttemptAsync(
        RecordAssessmentResultCommand command,
        StudentTraining training,
        AssessmentDefinitionVersion definition,
        CancellationToken ct
    )
    {
        var attempts = await assessmentRepository.ListAttemptsAsync(training.Id, definition.Id, ct);
        var attempt = new Assessment
        {
            Id = Guid.NewGuid(),
            SchoolId = command.SchoolId,
            EnrollmentId = training.Id,
            ProgramVersionId = definition.ProgramVersionId,
            DefinitionVersionId = definition.Id,
            AttemptNumber = attempts.Count == 0 ? 1 : attempts.Max(x => x.AttemptNumber) + 1,
            AppointmentId = command.AppointmentId,
            Revision = 1,
        };
        if (
            command.AppointmentId is Guid appointment
            && await assessmentRepository.FindByAppointmentAsync(appointment, ct) is not null
        )
        {
            throw new ConflictException(FailureReasons.AppointmentAlreadyRecorded);
        }

        assessmentRepository.Add(attempt);
        return attempt;
    }
}
