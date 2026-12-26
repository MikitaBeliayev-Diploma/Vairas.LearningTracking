namespace Vairas.LearningTracking.Business.Services;

public sealed class PracticalConfirmationService(
    IUnitOfWork unitOfWork,
    IPracticalRecordRepository practicalRepository,
    IOutboxRepository outboxRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IReadinessWithdrawal readinessWithdrawal,
    IProgrammeReader programmeReader,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    IPracticalRecordReader practicalRecordReader,
    TimeProvider clock
) : IPracticalConfirmationService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<CommandOutcome<PracticalRecordDto>> RespondAsync(
        Guid school,
        Guid id,
        long revision,
        ResponseKind response,
        string? reason,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        if (revision < 1 || !Enum.IsDefined(response))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        if (response == ResponseKind.Dispute)
        {
            InputRules.RequireText(reason);
        }

        PracticalTrainingRecord record;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            record = await practicalRepository.FindAsync(id, ct).RequiredAsync();
        }

        var authority = await admission.AuthorizeAsync(school, actor, record.EnrollmentId, ct);
        authority.RequireActiveEnrollment();
        await lessonSources.FetchAsync(school, record.LessonId, actor, ct);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            response == ResponseKind.Confirm ? "ConfirmPracticalRecord" : "DisputePracticalRecord",
            id,
            new { revision, reason },
            actor,
            authority,
            async () =>
            {
                var root = await practicalRepository.FindAsync(id, ct).RequiredAsync();
                if (root.Revision != revision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                var fact = await practicalRepository.FindVersionAsync(root.CurrentVersionId!.Value, ct).RequiredAsync();
                var source = await lessonSources.RequireCurrentAsync(fact.SourceSnapshotId, root.LessonId, ct);
                var (training, _, _, _) = await programmeReader.ResolveAsync(root.EnrollmentId, ct);
                ResponseRole role;
                if (actor.TeacherId == source.InstructorId && authority.Teacher)
                {
                    role = ResponseRole.Instructor;
                }
                else if (actor.StudentId == training.StudentId && authority.Self)
                {
                    role = ResponseRole.Student;
                }
                else
                {
                    throw new ForbiddenException(FailureReasons.AccessDenied);
                }

                if (fact.Validation != Validation.Valid)
                {
                    throw new UnprocessableEntityException(FailureReasons.ValidFactVersionRequired);
                }

                LearningRules.TeachingMinutes(source, fact.TrainingMinutes ?? 0, fact.DurationExplanation);
                var prior = await practicalRepository.ListResponsesAsync(root.Id, ct);
                var creditedBefore = await creditCalculator.CreditedFactsAsync(root.EnrollmentId, ct);
                var versionResponses = prior.Where(x => x.RecordVersionId == fact.Id).ToArray();
                if (versionResponses.Any(x => x.Response == ResponseKind.Dispute))
                {
                    throw new ConflictException(FailureReasons.DisputedVersionClosed);
                }

                if (versionResponses.Any(x => x.ActorRole == role && x.Response == ResponseKind.Confirm))
                {
                    // AC-032: once this party has confirmed the version, its confirmation is no longer pending: a further
                    // confirmation or a dispute is rejected and the state is preserved. A retry with the same Idempotency-Key is
                    // answered from the stored operation before this point. A wrong record is corrected by a new version, which
                    // asks both parties again.
                    throw new ConflictException(FailureReasons.ConfirmationNotPending);
                }
                practicalRepository.Add(
                    new PracticalRecordResponse
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = school,
                        RecordId = root.Id,
                        RecordVersionId = fact.Id,
                        Sequence = prior.Count == 0 ? 1 : prior.Max(x => x.Sequence) + 1,
                        ActorId = actor.UserId,
                        ActorRole = role,
                        Response = response,
                        RespondedAt = Now,
                        Reason = reason,
                        CommandId = operation,
                    }
                );
                root.MarkChanged();
                await unitOfWork.SaveChangesAsync(ct);
                await readinessWithdrawal.RecordChangeAsync(
                    school,
                    [root.EnrollmentId],
                    actor,
                    response == ResponseKind.Dispute ? "PRACTICAL_VERSION_DISPUTED" : "PRACTICAL_CONFIRMATION_CHANGED",
                    ct,
                    response == ResponseKind.Dispute
                        ? InvalidationScope.HistoricalReviewRequired
                        : InvalidationScope.ProspectiveOnly,
                    material: creditedBefore != await creditCalculator.CreditedFactsAsync(root.EnrollmentId, ct)
                );
                await unitOfWork.SaveChangesAsync(ct);
                var result = await practicalRecordReader.ReadAsync(root, ct);
                if (result.Status == "Confirmed")
                {
                    outboxRepository.Add(
                        LearningEvents.Create(
                            school,
                            root.Id,
                            root.Revision,
                            LearningEventTypes.PracticalRecordConfirmed,
                            new PracticalRecordConfirmedEvent(
                                school,
                                root.EnrollmentId,
                                root.LessonId,
                                root.Id,
                                root.Revision,
                                fact.TrainingMinutes!.Value,
                                Now
                            ),
                            actor,
                            Now
                        )
                    );
                }
                else if (response == ResponseKind.Dispute)
                {
                    outboxRepository.Add(
                        LearningEvents.Create(
                            school,
                            root.Id,
                            root.Revision,
                            LearningEventTypes.PracticalRecordRevised,
                            new PracticalRecordRevisedEvent(
                                school,
                                root.EnrollmentId,
                                root.LessonId,
                                root.Id,
                                revision,
                                root.Revision,
                                Now
                            ),
                            actor,
                            Now
                        )
                    );
                }

                return result;
            },
            ct
        );
    }
}
