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
            () => RecordAnswerAsync(new(school, id, revision, response, reason, operation), actor, authority, ct),
            ct
        );
    }

    private async Task<PracticalRecordDto> RecordAnswerAsync(
        PracticalAnswer answer,
        LearningActor actor,
        LearningAuthority authority,
        CancellationToken ct
    )
    {
        var root = await practicalRepository.FindAsync(answer.RecordId, ct).RequiredAsync();
        if (root.Revision != answer.Revision)
        {
            throw new ConflictException(FailureReasons.RevisionConflict);
        }

        var fact = await practicalRepository.FindVersionAsync(root.CurrentVersionId!.Value, ct).RequiredAsync();
        var source = await lessonSources.RequireCurrentAsync(fact.SourceSnapshotId, root.LessonId, ct);
        var (training, _, _, _) = await programmeReader.ResolveAsync(root.EnrollmentId, ct);
        var role = RoleOf(actor, authority, source, training);
        if (fact.Validation != Validation.Valid)
        {
            throw new UnprocessableEntityException(FailureReasons.ValidFactVersionRequired);
        }

        LearningRules.TeachingMinutes(source, fact.TrainingMinutes ?? 0, fact.DurationExplanation);
        var prior = await practicalRepository.ListResponsesAsync(root.Id, ct);
        var creditedBefore = await creditCalculator.CreditedFactsAsync(root.EnrollmentId, ct);
        RequireAwaitedAnswer(prior.Where(x => x.RecordVersionId == fact.Id).ToArray(), role);
        practicalRepository.Add(
            new PracticalRecordResponse
            {
                Id = Guid.NewGuid(),
                SchoolId = answer.SchoolId,
                RecordId = root.Id,
                RecordVersionId = fact.Id,
                Sequence = prior.Count == 0 ? 1 : prior.Max(x => x.Sequence) + 1,
                ActorId = actor.UserId,
                ActorRole = role,
                Response = answer.Response,
                RespondedAt = Now,
                Reason = answer.Reason,
                CommandId = answer.Operation,
            }
        );
        root.MarkChanged();
        await unitOfWork.SaveChangesAsync(ct);
        var disputed = answer.Response == ResponseKind.Dispute;
        await readinessWithdrawal.RecordChangeAsync(
            answer.SchoolId,
            [root.EnrollmentId],
            actor,
            disputed ? "PRACTICAL_VERSION_DISPUTED" : "PRACTICAL_CONFIRMATION_CHANGED",
            ct,
            disputed ? InvalidationScope.HistoricalReviewRequired : InvalidationScope.ProspectiveOnly,
            material: creditedBefore != await creditCalculator.CreditedFactsAsync(root.EnrollmentId, ct)
        );
        await unitOfWork.SaveChangesAsync(ct);
        var result = await practicalRecordReader.ReadAsync(root, ct);
        if (result.Status == "Confirmed")
        {
            AnnounceConfirmed(answer.SchoolId, root, fact, actor);
        }
        else if (disputed)
        {
            AnnounceDisputed(answer, root, actor);
        }

        return result;
    }

    /// <summary>The instructor of the lesson and the learner of the record answer; nobody else does.</summary>
    private static ResponseRole RoleOf(
        LearningActor actor,
        LearningAuthority authority,
        LessonSourceSnapshot source,
        StudentTraining training
    )
    {
        if (actor.TeacherId == source.InstructorId && authority.Teacher)
        {
            return ResponseRole.Instructor;
        }

        if (actor.StudentId == training.StudentId && authority.Self)
        {
            return ResponseRole.Student;
        }

        throw new ForbiddenException(FailureReasons.AccessDenied);
    }

    private static void RequireAwaitedAnswer(PracticalRecordResponse[] versionResponses, ResponseRole role)
    {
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
    }

    private void AnnounceConfirmed(
        Guid school,
        PracticalTrainingRecord root,
        PracticalRecordVersion fact,
        LearningActor actor
    )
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

    private void AnnounceDisputed(PracticalAnswer answer, PracticalTrainingRecord root, LearningActor actor)
    {
        outboxRepository.Add(
            LearningEvents.Create(
                answer.SchoolId,
                root.Id,
                root.Revision,
                LearningEventTypes.PracticalRecordRevised,
                new PracticalRecordRevisedEvent(
                    answer.SchoolId,
                    root.EnrollmentId,
                    root.LessonId,
                    root.Id,
                    answer.Revision,
                    root.Revision,
                    Now
                ),
                actor,
                Now
            )
        );
    }
}
