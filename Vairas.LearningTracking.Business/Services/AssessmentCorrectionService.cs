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

    public async Task<CommandOutcome<AssessmentDto>> CorrectAssessmentAsync(
        Guid school,
        Guid assessment,
        CorrectAssessmentCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireText(command.CorrectionReason);
        if (!Enum.IsDefined(command.Status))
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
            command,
            actor,
            authority,
            async () =>
            {
                var root = await assessmentRepository.FindAsync(assessment, ct).RequiredAsync();
                if (root.Revision != command.ExpectedRevision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                var prior = (await assessmentRepository.ListResultVersionsAsync(root.Id, ct)).MaxBy(x => x.Version)!;
                var definition = await programRepository
                    .FindDefinitionVersionAsync(root.DefinitionVersionId, ct)
                    .RequiredAsync();
                definition.RequireMark(command.Mark);
                var decision = prior.ReadinessDecisionId is Guid decisionId
                    ? await readinessRepository.FindDecisionAsync(decisionId, ct).RequiredAsync()
                    : null;
                if (prior.Status == ResultStatus.Annulled && command.Status != ResultStatus.Annulled)
                {
                    throw new UnprocessableEntityException(FailureReasons.AnnulledAttemptClosed);
                }

                if (command.Status == ResultStatus.Annulled && command.Mark != prior.Mark)
                {
                    throw new UnprocessableEntityException(FailureReasons.AnnulmentRetainsHistoricalMark);
                }

                if (
                    LearningRules.HistoricalStatus(prior, decision) == ResultStatus.ReviewRequired
                    || command.ReviewedInvalidationAt is not null
                    || command.Status == ResultStatus.ReviewRequired
                )
                {
                    if (decision?.InvalidatedAt is null || command.ReviewedInvalidationAt != decision.InvalidatedAt)
                    {
                        throw new UnprocessableEntityException(FailureReasons.ExactHistoricalReviewRequired);
                    }

                    if (decision.InvalidatedAt <= prior.AssessedAt || decision.DecidedAt > prior.AssessedAt)
                    {
                        if (command.Status == ResultStatus.Recorded)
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
                    Status = command.Status,
                    AssessorId = prior.AssessorId,
                    AssessedAt = prior.AssessedAt,
                    RecordedBy = actor.UserId,
                    RecordedAt = LearningTime.NotBefore(
                        LearningTime.NotBefore(Now, prior.AssessedAt),
                        command.ReviewedInvalidationAt
                    ),
                    Mark = command.Mark,
                    Outcome = command.Mark >= definition.PassingMark ? Outcome.Passed : Outcome.Failed,
                    ReadinessId = prior.ReadinessId,
                    ReadinessDecisionId = prior.ReadinessDecisionId,
                    Comment = command.Comment,
                    CorrectionReason = command.CorrectionReason,
                    ReviewedInvalidationAt = command.ReviewedInvalidationAt,
                };
                assessmentRepository.Add(version);
                await topicMarks.RecordAsync(definition, version, command.TopicMarks, ct);
                root.MarkChanged();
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
                return AssessmentMappings.ToDto(root, version, decision);
            },
            ct
        );
    }
}
