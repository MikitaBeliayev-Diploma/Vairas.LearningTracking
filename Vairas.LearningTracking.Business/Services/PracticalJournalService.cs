namespace Vairas.LearningTracking.Business.Services;

public sealed class PracticalJournalService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    ILessonSourceRepository sourceRepository,
    IPracticalRecordRepository practicalRepository,
    IOutboxRepository outboxRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IReadinessWithdrawal readinessWithdrawal,
    IProgrammeReader programmeReader,
    ITrainingCreditCalculator creditCalculator,
    ILessonSourceService lessonSources,
    TimeProvider clock
) : IPracticalJournalService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    /// <summary>A teacher who is not assigned to the learner's group still reads the records of the lessons that teacher gave.</summary>
    private async Task<bool> OwnLesson(PracticalTrainingRecord record, LearningActor actor, CancellationToken ct)
    {
        if (actor.TeacherId is not Guid teacher || record.CurrentVersionId is not Guid current)
        {
            return false;
        }

        var version = await practicalRepository.FindVersionAsync(current, ct).RequiredAsync();
        return (await sourceRepository.FindSnapshotAsync(version.SourceSnapshotId, ct).RequiredAsync()).InstructorId
            == teacher;
    }

    public async Task<PracticalRecordResult[]> PracticalRecordsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var authority = await admission.AuthorizeAsync(school, actor, enrollment, ct);
        authority.RequireJournalReader();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var rows = await practicalRepository.ListByEnrollmentAsync(enrollment, ct);
        var result = new List<PracticalRecordResult>();
        foreach (var row in rows.OrderBy(x => x.Id))
        {
            if (authority.ReadsWholeJournal() || await OwnLesson(row, actor, ct))
            {
                result.Add(await PracticalDto(row, ct));
            }
        }

        return result.ToArray();
    }

    public async Task<CommandResult<PracticalRecordResult>> PracticalAsync(
        Guid? id,
        PracticalFactsRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(request.EnrollmentId);
        InputRules.RequireId(request.LessonId);
        InputRules.RequireId(request.ProgramVersionId);
        InputRules.RequireId(request.SourceSnapshotId);
        if (
            request.TopicIds is null
            || request.TopicIds.Length == 0
            || request.TopicIds.Length > 500
            || request.TopicIds.Any(x => x == Guid.Empty)
            || request.TopicIds.Distinct().Count() != request.TopicIds.Length
            || request.DistanceKm < 0
            || request.DistanceKm > 9999999.999m
            || decimal.Round(request.DistanceKm, 3) != request.DistanceKm
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        if (id is not null)
        {
            InputRules.RequireText(request.CorrectionReason);
            if (request.ExpectedRevision is null)
            {
                throw new BadRequestException(FailureReasons.ValidationFailed);
            }
        }
        else if (request.ExpectedRevision is not null || request.CorrectionReason is not null)
        {
            throw new BadRequestException(FailureReasons.CreateHasNoExpectedRevision);
        }

        request = request with { TopicIds = request.TopicIds.Order().ToArray() };
        var authority = await admission.AuthorizeAsync(request.SchoolId, actor, request.EnrollmentId, ct);
        authority.RequireActiveEnrollment();
        var source = await lessonSources.FetchAsync(request.SchoolId, request.LessonId, actor, ct);
        authority.RequireInstructorOf(actor, source);
        return await operationJournal.ExecuteAsync(
            request.SchoolId,
            operation,
            id is null ? "CreatePracticalRecord" : "RevisePracticalRecord",
            id,
            request,
            actor,
            authority,
            async () =>
            {
                var currentSource = await lessonSources.RequireCurrentAsync(
                    request.SourceSnapshotId,
                    request.LessonId,
                    ct
                );
                authority.RequireInstructorOf(actor, currentSource);
                if (currentSource.Kind != TrainingKind.Practical || currentSource.EnrollmentId != request.EnrollmentId)
                {
                    throw new UnprocessableEntityException(FailureReasons.SourceEnrollmentMismatch);
                }

                var (training, _, version, policy) = await programmeReader.ResolveAsync(request.EnrollmentId, ct);
                if (training.StudentId != currentSource.StudentId || version.Id != request.ProgramVersionId)
                {
                    throw new UnprocessableEntityException(FailureReasons.ProgrammeBindingMismatch);
                }

                LearningRules.TeachingMinutes(currentSource, request.TrainingMinutes, request.DurationExplanation);
                var topics = await programRepository.ListTopicsAsync(version.Id, ct);
                if (request.TopicIds.Any(x => !topics.Any(t => t.Id == x)))
                {
                    throw new UnprocessableEntityException(FailureReasons.TopicProgrammeMismatch);
                }

                if (policy is null)
                {
                    throw new UnprocessableEntityException(FailureReasons.VerifiedChecklistRequired);
                }

                PracticalTrainingRecord record;
                var creditedBefore = await creditCalculator.CreditedFactsAsync(training.Id, ct);
                if (id is Guid existing)
                {
                    record = await practicalRepository.FindAsync(existing, ct).RequiredAsync();
                    if (record.EnrollmentId != request.EnrollmentId || record.LessonId != request.LessonId)
                    {
                        throw new UnprocessableEntityException(FailureReasons.RecordIdentityImmutable);
                    }

                    if (record.Revision != request.ExpectedRevision)
                    {
                        throw new ConflictException(FailureReasons.RevisionConflict);
                    }
                }
                else
                {
                    if (
                        await practicalRepository.FindByLessonAsync(request.LessonId, request.EnrollmentId, ct)
                        is not null
                    )
                    {
                        throw new ConflictException(FailureReasons.PracticalRecordExists);
                    }

                    record = new PracticalTrainingRecord
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = request.SchoolId,
                        LessonId = request.LessonId,
                        EnrollmentId = request.EnrollmentId,
                    };
                    practicalRepository.Add(record);
                }
                var old = record.CurrentVersionId is Guid previous
                    ? await practicalRepository.FindVersionAsync(previous, ct).RequiredAsync()
                    : null;
                var fact = new PracticalRecordVersion
                {
                    Id = Guid.NewGuid(),
                    SchoolId = request.SchoolId,
                    RecordId = record.Id,
                    EnrollmentId = training.Id,
                    LessonId = request.LessonId,
                    ProgramVersionId = version.Id,
                    Version = (old?.Version ?? 0) + 1,
                    SourceSnapshotId = currentSource.Id,
                    TrainingMinutes = request.TrainingMinutes,
                    DurationExplanation = request.DurationExplanation,
                    DistanceKm = request.DistanceKm,
                    Validation = Validation.Valid,
                    CreatedBy = actor.UserId,
                    CreatedAt = Now,
                    CorrectionReason = request.CorrectionReason,
                };
                practicalRepository.Add(fact);
                foreach (var topic in request.TopicIds)
                {
                    practicalRepository.Add(
                        new PracticalRecordTopic
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = request.SchoolId,
                            RecordVersionId = fact.Id,
                            ProgramVersionId = version.Id,
                            TopicId = topic,
                        }
                    );
                }

                var previousRevision = record.Revision;
                record.CurrentVersionId = fact.Id;
                record.Revision++;
                await unitOfWork.SaveChangesAsync(ct);
                await readinessWithdrawal.RecordChangeAsync(
                    request.SchoolId,
                    [training.Id],
                    actor,
                    "PRACTICAL_FACT_VERSION_CHANGED",
                    ct,
                    old is null ? InvalidationScope.ProspectiveOnly : InvalidationScope.HistoricalReviewRequired,
                    material: creditedBefore != await creditCalculator.CreditedFactsAsync(training.Id, ct)
                );
                if (old is not null)
                {
                    outboxRepository.Add(
                        LearningEvents.Create(
                            request.SchoolId,
                            record.Id,
                            record.Revision,
                            LearningEventTypes.PracticalRecordRevised,
                            new PracticalRecordRevisedEvent(
                                request.SchoolId,
                                training.Id,
                                record.LessonId,
                                record.Id,
                                previousRevision,
                                record.Revision,
                                Now
                            ),
                            actor,
                            Now
                        )
                    );
                }

                await unitOfWork.SaveChangesAsync(ct);
                return await PracticalDto(record, ct);
            },
            ct
        );
    }

    private async Task<PracticalRecordResult> PracticalDto(PracticalTrainingRecord record, CancellationToken ct)
    {
        var fact = await practicalRepository
            .FindVersionAsync(record.CurrentVersionId ?? throw new NotFoundException(FailureReasons.NotFound), ct)
            .RequiredAsync();
        var topics = await practicalRepository.ListTopicsAsync(fact.Id, ct);
        var responses = await practicalRepository.ListResponsesOfVersionAsync(fact.Id, ct);
        var state =
            responses.Any(x => x.Response == ResponseKind.Dispute) ? "Disputed"
            : responses.Where(x => x.Response == ResponseKind.Confirm).Select(x => x.ActorRole).Distinct().Count() == 2
                ? "Confirmed"
            : "Pending";
        var credit = (await creditCalculator.CalculateAsync(record.EnrollmentId, ct))
            .Practical.Single(x => x.Record.Id == record.Id)
            .Eligible;
        if (state == "Confirmed" && !credit)
        {
            state = "RevalidationRequired";
        }

        return new(
            record.Id,
            record.EnrollmentId,
            record.Revision,
            fact.Version,
            state,
            new(
                fact.SchoolId,
                fact.EnrollmentId,
                fact.LessonId,
                fact.ProgramVersionId,
                fact.SourceSnapshotId,
                fact.TrainingMinutes ?? 0,
                fact.DistanceKm ?? 0,
                topics.Select(x => x.TopicId).Order().ToArray(),
                fact.DurationExplanation
            ),
            responses
                .OrderBy(x => x.Sequence)
                .Select(x => new ParticipantResponse(x.ActorRole, x.Response, fact.Version))
                .ToArray(),
            credit
        );
    }

    public async Task<PracticalRecordResult> PracticalReadAsync(
        Guid school,
        Guid id,
        LearningActor actor,
        CancellationToken ct
    )
    {
        PracticalTrainingRecord record;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            record = await practicalRepository.FindAsync(id, ct).RequiredAsync();
        }

        var authority = await admission.AuthorizeAsync(school, actor, record.EnrollmentId, ct);
        authority.RequireJournalReader();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var current = await practicalRepository.FindAsync(id, ct).RequiredAsync();
        if (!authority.ReadsWholeJournal() && !await OwnLesson(current, actor, ct))
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        return await PracticalDto(current, ct);
    }

    public async Task<CommandResult<PracticalRecordResult>> RespondAsync(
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
                root.Revision++;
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
                var result = await PracticalDto(root, ct);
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
