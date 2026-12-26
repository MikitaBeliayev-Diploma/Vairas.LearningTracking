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
    TimeProvider clock
) : IAssessmentService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    private static void Mark(AssessmentDefinitionVersion definition, int mark)
    {
        if (mark < definition.MinimumMark || mark > definition.MaximumMark)
        {
            throw new UnprocessableEntityException(FailureReasons.MarkOutsidePinnedScale);
        }
    }

    private static AssessmentResponse AssessmentDto(
        Assessment attempt,
        AssessmentResultVersion result,
        ReadinessDecision? decision
    ) =>
        new(
            attempt.Id,
            result.Id,
            attempt.EnrollmentId,
            attempt.DefinitionVersionId,
            attempt.AttemptNumber,
            attempt.Revision,
            result.Version,
            result.Mark,
            result.Outcome,
            LearningRules.HistoricalStatus(result, decision),
            result.AssessedAt,
            result.ReadinessDecisionId,
            decision?.InvalidatedAt,
            result.ReviewedInvalidationAt
        );

    private async Task TopicMarks(
        AssessmentDefinitionVersion definition,
        AssessmentResultVersion version,
        TopicMarkInput[]? marks,
        CancellationToken ct
    )
    {
        if (marks is null)
        {
            return;
        }

        if (
            marks.Length > 500
            || marks.Any(x => x is null)
            || marks.Select(x => x.AssessmentTopicId).Distinct().Count() != marks.Length
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var topics = await programRepository.ListAssessmentTopicsOfDefinitionAsync(definition.Id, ct);
        foreach (var mark in marks)
        {
            Mark(definition, mark.Mark);
            if (!topics.Any(x => x.Id == mark.AssessmentTopicId))
            {
                throw new UnprocessableEntityException(FailureReasons.AssessmentTopicMismatch);
            }

            assessmentRepository.Add(
                new AssessmentTopicResult
                {
                    Id = Guid.NewGuid(),
                    SchoolId = version.SchoolId,
                    ResultVersionId = version.Id,
                    DefinitionVersionId = definition.Id,
                    AssessmentTopicId = mark.AssessmentTopicId,
                    Mark = mark.Mark,
                    Comment = mark.Comment,
                }
            );
        }
    }

    public async Task<CommandResult<AssessmentResponse>> AssessAsync(
        AssessmentResultRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(request.EnrollmentId);
        InputRules.RequireId(request.AssessmentDefinitionVersionId);
        if (request.AssessedAt == default || request.AssessedAt > Now || request.Comment?.Length > 2000)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var authority = await admission.AuthorizeAsync(request.SchoolId, actor, request.EnrollmentId, ct);
        authority.RequireAssessor();
        if (actor.TeacherId is null)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        await lessonSources.RefreshAsync(request.SchoolId, request.EnrollmentId, actor, ct);
        if (request.AppointmentId is not null)
        {
            await VerifyAppointment(request, actor, ct);
        }

        return await operationJournal.ExecuteAsync(
            request.SchoolId,
            operation,
            "RecordAssessment",
            request.EnrollmentId,
            request,
            actor,
            authority,
            async () =>
            {
                var (training, _, programme, _) = await programmeReader.ResolveAsync(request.EnrollmentId, ct);
                var definition = await programRepository
                    .FindDefinitionVersionAsync(request.AssessmentDefinitionVersionId, ct)
                    .RequiredAsync();
                if (definition.ProgramVersionId != programme.Id || request.AssessedAt < training.CreatedAt)
                {
                    throw new UnprocessableEntityException(FailureReasons.AssessmentProgrammeMismatch);
                }

                Mark(definition, request.Mark);
                ReadinessDecision? decision = null;
                if (definition.Stage == AssessmentStage.Final)
                {
                    if (request.ReadinessDecisionId is not Guid decisionId)
                    {
                        throw new UnprocessableEntityException(FailureReasons.CurrentReadinessApprovalRequired);
                    }

                    decision = await readinessRepository.FindDecisionAsync(decisionId, ct).RequiredAsync();
                    var root = await readinessRepository.FindAsync(decision.ReadinessId, ct).RequiredAsync();
                    var evaluation = await readinessRepository
                        .FindEvaluationAsync(decision.EvaluationId, ct)
                        .RequiredAsync();
                    var c = await creditCalculator.CalculateAsync(request.EnrollmentId, ct);
                    if (
                        decision.EnrollmentId != training.Id
                        || root.DefinitionVersionId != definition.Id
                        || root.CurrentDecisionId != decision.Id
                        || decision.Decision != Decision.Approved
                        || decision.InvalidatedAt is not null
                        || decision.DecidedAt > request.AssessedAt
                        || evaluation.DependencyRevision != training.DependencyRevision
                        || !c.SourcesVerified
                        || ReadinessRules
                            .Evaluate(c, await programRepository.ListRequirementsOfDefinitionAsync(definition.Id, ct))
                            .Any(x => x.Status != FormalStatus.Satisfied)
                    )
                    {
                        throw new UnprocessableEntityException(FailureReasons.CurrentReadinessApprovalRequired);
                    }
                }
                else if (request.ReadinessDecisionId is not null)
                {
                    throw new UnprocessableEntityException(FailureReasons.MidtermHasNoFinalReadiness);
                }

                var attempts = await assessmentRepository.ListAttemptsAsync(training.Id, definition.Id, ct);
                var attempt = new Assessment
                {
                    Id = Guid.NewGuid(),
                    SchoolId = request.SchoolId,
                    EnrollmentId = training.Id,
                    ProgramVersionId = programme.Id,
                    DefinitionVersionId = definition.Id,
                    AttemptNumber = attempts.Count == 0 ? 1 : attempts.Max(x => x.AttemptNumber) + 1,
                    AppointmentId = request.AppointmentId,
                    Revision = 1,
                };
                if (
                    request.AppointmentId is Guid appointment
                    && await assessmentRepository.FindByAppointmentAsync(appointment, ct) is not null
                )
                {
                    throw new ConflictException(FailureReasons.AppointmentAlreadyRecorded);
                }

                assessmentRepository.Add(attempt);
                var result = new AssessmentResultVersion
                {
                    Id = Guid.NewGuid(),
                    SchoolId = request.SchoolId,
                    AssessmentId = attempt.Id,
                    EnrollmentId = training.Id,
                    DefinitionVersionId = definition.Id,
                    Version = 1,
                    CommandId = operation,
                    Status = ResultStatus.Recorded,
                    AssessorId = actor.TeacherId.Value,
                    AssessedAt = request.AssessedAt.ToUniversalTime(),
                    RecordedBy = actor.UserId,
                    RecordedAt = LearningTime.NotBefore(Now, request.AssessedAt.ToUniversalTime()),
                    Mark = request.Mark,
                    Outcome = request.Mark >= definition.PassingMark ? Outcome.Passed : Outcome.Failed,
                    ReadinessId = decision?.ReadinessId,
                    ReadinessDecisionId = decision?.Id,
                    Comment = request.Comment,
                };
                assessmentRepository.Add(result);
                await TopicMarks(definition, result, request.TopicMarks, ct);
                await readinessWithdrawal.RecordChangeAsync(
                    request.SchoolId,
                    [training.Id],
                    actor,
                    "ASSESSMENT_RESULT_RECORDED",
                    ct,
                    InvalidationScope.ProspectiveOnly,
                    preserveDecision: decision?.Id
                );
                outboxRepository.Add(
                    LearningEvents.Create(
                        request.SchoolId,
                        attempt.Id,
                        attempt.Revision,
                        result.Outcome == Outcome.Passed
                            ? LearningEventTypes.AssessmentPassed
                            : LearningEventTypes.AssessmentFailed,
                        new AssessmentCompletedEvent(request.SchoolId, training.Id, attempt.Id, result.AssessedAt),
                        actor,
                        Now
                    )
                );
                return AssessmentDto(attempt, result, decision);
            },
            ct
        );
    }

    public async Task<CommandResult<AssessmentResponse>> CorrectAssessmentAsync(
        Guid school,
        Guid assessment,
        CorrectAssessmentRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireText(request.CorrectionReason);
        if (!Enum.IsDefined(request.Status))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        Assessment attempt;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            attempt = await assessmentRepository.FindAsync(assessment, ct).RequiredAsync();
        }

        var authority = await admission.AuthorizeAsync(school, actor, attempt.EnrollmentId, ct);
        authority.RequireAssessor();
        await lessonSources.RefreshAsync(school, attempt.EnrollmentId, actor, ct);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            "CorrectAssessment",
            assessment,
            request,
            actor,
            authority,
            async () =>
            {
                var root = await assessmentRepository.FindAsync(assessment, ct).RequiredAsync();
                if (root.Revision != request.ExpectedRevision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                var prior = (await assessmentRepository.ListResultVersionsAsync(root.Id, ct)).MaxBy(x => x.Version)!;
                var definition = await programRepository
                    .FindDefinitionVersionAsync(root.DefinitionVersionId, ct)
                    .RequiredAsync();
                Mark(definition, request.Mark);
                var decision = prior.ReadinessDecisionId is Guid decisionId
                    ? await readinessRepository.FindDecisionAsync(decisionId, ct).RequiredAsync()
                    : null;
                if (prior.Status == ResultStatus.Annulled && request.Status != ResultStatus.Annulled)
                {
                    throw new UnprocessableEntityException(FailureReasons.AnnulledAttemptClosed);
                }

                if (request.Status == ResultStatus.Annulled && request.Mark != prior.Mark)
                {
                    throw new UnprocessableEntityException(FailureReasons.AnnulmentRetainsHistoricalMark);
                }

                if (
                    LearningRules.HistoricalStatus(prior, decision) == ResultStatus.ReviewRequired
                    || request.ReviewedInvalidationAt is not null
                    || request.Status == ResultStatus.ReviewRequired
                )
                {
                    if (decision?.InvalidatedAt is null || request.ReviewedInvalidationAt != decision.InvalidatedAt)
                    {
                        throw new UnprocessableEntityException(FailureReasons.ExactHistoricalReviewRequired);
                    }

                    if (decision.InvalidatedAt <= prior.AssessedAt || decision.DecidedAt > prior.AssessedAt)
                    {
                        if (request.Status == ResultStatus.Recorded)
                        {
                            throw new UnprocessableEntityException(FailureReasons.AssessmentWithoutValidApproval);
                        }
                    }
                }
                var version = new AssessmentResultVersion
                {
                    Id = Guid.NewGuid(),
                    SchoolId = school,
                    AssessmentId = root.Id,
                    EnrollmentId = root.EnrollmentId,
                    DefinitionVersionId = definition.Id,
                    Version = prior.Version + 1,
                    CommandId = operation,
                    Status = request.Status,
                    AssessorId = prior.AssessorId,
                    AssessedAt = prior.AssessedAt,
                    RecordedBy = actor.UserId,
                    RecordedAt = LearningTime.NotBefore(
                        LearningTime.NotBefore(Now, prior.AssessedAt),
                        request.ReviewedInvalidationAt
                    ),
                    Mark = request.Mark,
                    Outcome = request.Mark >= definition.PassingMark ? Outcome.Passed : Outcome.Failed,
                    ReadinessId = prior.ReadinessId,
                    ReadinessDecisionId = prior.ReadinessDecisionId,
                    Comment = request.Comment,
                    CorrectionReason = request.CorrectionReason,
                    ReviewedInvalidationAt = request.ReviewedInvalidationAt,
                };
                assessmentRepository.Add(version);
                await TopicMarks(definition, version, request.TopicMarks, ct);
                root.Revision++;
                await readinessWithdrawal.RecordChangeAsync(
                    school,
                    [root.EnrollmentId],
                    actor,
                    "ASSESSMENT_RESULT_CORRECTED",
                    ct
                );
                outboxRepository.Add(
                    LearningEvents.Create(
                        school,
                        root.Id,
                        root.Revision,
                        LearningEventTypes.AssessmentResultRevised,
                        new AssessmentResultRevisedEvent(
                            school,
                            root.EnrollmentId,
                            root.Id,
                            version.Version,
                            version.Status
                        ),
                        actor,
                        Now
                    )
                );
                return AssessmentDto(root, version, decision);
            },
            ct
        );
    }

    public async Task<AssessmentResponse[]> AssessmentsAsync(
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
                return AssessmentDto(a, r, decisions.SingleOrDefault(x => x.Id == r.ReadinessDecisionId));
            })
            .ToArray();
    }

    private async Task VerifyAppointment(AssessmentResultRequest request, LearningActor actor, CancellationToken ct)
    {
        var appointment = await owners.AppointmentAsync(request.SchoolId, request.AppointmentId!.Value, ct);
        if (
            appointment.SchoolId != request.SchoolId
            || appointment.EnrollmentId != request.EnrollmentId
            || appointment.DefinitionVersionId != request.AssessmentDefinitionVersionId
            || appointment.TeacherId != actor.TeacherId
            || appointment.Status == "Cancelled"
            || request.AssessedAt < appointment.StartsAt
            || request.AssessedAt > appointment.EndsAt
        )
        {
            throw new UnprocessableEntityException(FailureReasons.AssessmentAppointmentMismatch);
        }
    }

    public async Task<AssessmentVersionHistory[]> AssessmentHistoryAsync(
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
            .Select(v => new AssessmentVersionHistory(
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
                    .Select(m => new TopicMarkInput(m.AssessmentTopicId, m.Mark, m.Comment))
                    .ToArray()
            ))
            .ToArray();
    }
}
