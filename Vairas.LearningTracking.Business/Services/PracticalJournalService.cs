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

    public async Task<PracticalRecordDto[]> PracticalRecordsAsync(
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
        var result = new List<PracticalRecordDto>();
        foreach (var row in rows.OrderBy(x => x.Id))
        {
            if (authority.ReadsWholeJournal() || await practicalRecordReader.IsOwnLessonAsync(row, actor, ct))
            {
                result.Add(await practicalRecordReader.ReadAsync(row, ct));
            }
        }

        return result.ToArray();
    }

    public async Task<CommandOutcome<PracticalRecordDto>> PracticalAsync(
        Guid? id,
        PracticalFactsDto facts,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(facts.EnrollmentId);
        InputRules.RequireId(facts.LessonId);
        InputRules.RequireId(facts.ProgramVersionId);
        InputRules.RequireId(facts.SourceSnapshotId);
        if (
            facts.TopicIds is null
            || facts.TopicIds.Length == 0
            || facts.TopicIds.Length > 500
            || facts.TopicIds.Any(x => x == Guid.Empty)
            || facts.TopicIds.Distinct().Count() != facts.TopicIds.Length
            || facts.DistanceKm < 0
            || facts.DistanceKm > 9999999.999m
            || decimal.Round(facts.DistanceKm, 3) != facts.DistanceKm
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        if (id is not null)
        {
            InputRules.RequireText(facts.CorrectionReason);
            if (facts.ExpectedRevision is null)
            {
                throw new BadRequestException(FailureReasons.ValidationFailed);
            }
        }
        else if (facts.ExpectedRevision is not null || facts.CorrectionReason is not null)
        {
            throw new BadRequestException(FailureReasons.CreateHasNoExpectedRevision);
        }

        facts = facts with { TopicIds = facts.TopicIds.Order().ToArray() };
        var authority = await admission.AuthorizeAsync(facts.SchoolId, actor, facts.EnrollmentId, ct);
        authority.RequireActiveEnrollment();
        var source = await lessonSources.FetchAsync(facts.SchoolId, facts.LessonId, actor, ct);
        authority.RequireInstructorOf(actor, source);
        return await operationJournal.ExecuteAsync(
            facts.SchoolId,
            operation,
            id is null ? "CreatePracticalRecord" : "RevisePracticalRecord",
            id,
            facts,
            actor,
            authority,
            async () =>
            {
                var currentSource = await lessonSources.RequireCurrentAsync(facts.SourceSnapshotId, facts.LessonId, ct);
                authority.RequireInstructorOf(actor, currentSource);
                if (currentSource.Kind != TrainingKind.Practical || currentSource.EnrollmentId != facts.EnrollmentId)
                {
                    throw new UnprocessableEntityException(FailureReasons.SourceEnrollmentMismatch);
                }

                var (training, _, version, policy) = await programmeReader.ResolveAsync(facts.EnrollmentId, ct);
                if (training.StudentId != currentSource.StudentId || version.Id != facts.ProgramVersionId)
                {
                    throw new UnprocessableEntityException(FailureReasons.ProgrammeBindingMismatch);
                }

                LearningRules.TeachingMinutes(currentSource, facts.TrainingMinutes, facts.DurationExplanation);
                var topics = await programRepository.ListTopicsAsync(version.Id, ct);
                if (facts.TopicIds.Any(x => !topics.Any(t => t.Id == x)))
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
                    if (record.EnrollmentId != facts.EnrollmentId || record.LessonId != facts.LessonId)
                    {
                        throw new UnprocessableEntityException(FailureReasons.RecordIdentityImmutable);
                    }

                    if (record.Revision != facts.ExpectedRevision)
                    {
                        throw new ConflictException(FailureReasons.RevisionConflict);
                    }
                }
                else
                {
                    if (await practicalRepository.FindByLessonAsync(facts.LessonId, facts.EnrollmentId, ct) is not null)
                    {
                        throw new ConflictException(FailureReasons.PracticalRecordExists);
                    }

                    record = new PracticalTrainingRecord
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = facts.SchoolId,
                        LessonId = facts.LessonId,
                        EnrollmentId = facts.EnrollmentId,
                    };
                    practicalRepository.Add(record);
                }
                var old = record.CurrentVersionId is Guid previous
                    ? await practicalRepository.FindVersionAsync(previous, ct).RequiredAsync()
                    : null;
                var fact = new PracticalRecordVersion
                {
                    Id = Guid.NewGuid(),
                    SchoolId = facts.SchoolId,
                    RecordId = record.Id,
                    EnrollmentId = training.Id,
                    LessonId = facts.LessonId,
                    ProgramVersionId = version.Id,
                    Version = (old?.Version ?? 0) + 1,
                    SourceSnapshotId = currentSource.Id,
                    TrainingMinutes = facts.TrainingMinutes,
                    DurationExplanation = facts.DurationExplanation,
                    DistanceKm = facts.DistanceKm,
                    Validation = Validation.Valid,
                    CreatedBy = actor.UserId,
                    CreatedAt = Now,
                    CorrectionReason = facts.CorrectionReason,
                };
                practicalRepository.Add(fact);
                foreach (var topic in facts.TopicIds)
                {
                    practicalRepository.Add(
                        new PracticalRecordTopic
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = facts.SchoolId,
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
                    facts.SchoolId,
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
                            facts.SchoolId,
                            record.Id,
                            record.Revision,
                            LearningEventTypes.PracticalRecordRevised,
                            new PracticalRecordRevisedEvent(
                                facts.SchoolId,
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

    public async Task<PracticalRecordDto> PracticalReadAsync(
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
