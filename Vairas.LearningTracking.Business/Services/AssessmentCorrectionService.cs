namespace Vairas.LearningTracking.Business.Services;

public sealed class AssessmentCorrectionService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    IReadinessRepository readinessRepository,
    IAssessmentRepository assessmentRepository,
    IOutboxRepository outboxRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IReadinessWithdrawal readinessWithdrawal,
    ILessonSourceService lessonSources,
    IAssessmentTopicMarks topicMarks,
    TimeProvider clock
) : IAssessmentCorrectionService
{
    private DateTimeOffset Now => clock.GetUtcNow();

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
                definition.RequireMark(request.Mark);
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
                await topicMarks.RecordAsync(definition, version, request.TopicMarks, ct);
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
                return AssessmentMappings.ToResponse(root, version, decision);
            },
            ct
        );
    }
}
