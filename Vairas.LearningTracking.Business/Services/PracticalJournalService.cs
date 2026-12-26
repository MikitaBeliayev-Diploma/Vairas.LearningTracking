namespace Vairas.LearningTracking.Business.Services;

public sealed class PracticalJournalService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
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
) : IPracticalJournalService
{
    private DateTimeOffset Now => clock.GetUtcNow();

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
            if (authority.ReadsWholeJournal() || await practicalRecordReader.IsOwnLessonAsync(row, actor, ct))
            {
                result.Add(await practicalRecordReader.ReadAsync(row, ct));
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
                return await practicalRecordReader.ReadAsync(record, ct);
            },
            ct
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
        if (!authority.ReadsWholeJournal() && !await practicalRecordReader.IsOwnLessonAsync(current, actor, ct))
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        return await practicalRecordReader.ReadAsync(current, ct);
    }
}
