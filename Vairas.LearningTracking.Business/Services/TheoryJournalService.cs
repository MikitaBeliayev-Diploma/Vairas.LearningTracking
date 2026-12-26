namespace Vairas.LearningTracking.Business.Services;

public sealed class TheoryJournalService(
    IUnitOfWork unitOfWork,
    ILessonSourceRepository sourceRepository,
    ITheoryRecordRepository theoryRepository,
    ILearningOwners owners,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IReadinessWithdrawal readinessWithdrawal,
    IProgrammeReader programmeReader,
    ILessonSourceService lessonSources,
    ITheoryRecordReader theoryRecordReader,
    TimeProvider clock
) : ITheoryJournalService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<CommandOutcome<TheoryRecordDto>> TheoryAsync(
        Guid? id,
        TheoryFactsDto facts,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(facts.LessonId);
        InputRules.RequireId(facts.SourceSnapshotId);
        if (
            facts.AttendanceRows is null
            || facts.AttendanceRows.Length is 0 or > 1000
            || facts.AttendanceRows.Any(x => x is null)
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
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        facts = facts with { AttendanceRows = facts.AttendanceRows.OrderBy(x => x.EnrollmentId).ToArray() };
        var incoming = await owners.SourceAsync(facts.SchoolId, facts.LessonId, ct);
        var authority = await admission.AuthorizeAsync(
            facts.SchoolId,
            actor,
            null,
            ct,
            incoming.TeacherId,
            incoming.GroupId
        );
        authority.RequireInstructorOf(actor, incoming.ToSnapshot(Now));
        var source = await lessonSources.ReconcileAsync(facts.SchoolId, facts.LessonId, incoming, actor, ct);
        if (source.Kind != TrainingKind.Theory)
        {
            throw new UnprocessableEntityException(FailureReasons.TheorySourceRequired);
        }

        LearningRules.TeachingMinutes(source, facts.TrainingMinutes, facts.DurationExplanation);
        var roster = await owners.RosterAsync(
            facts.SchoolId,
            source.GroupId!.Value,
            source.MembershipRevision!.Value,
            source.ActualStart!.Value,
            source.ActualEnd!.Value,
            ct
        );
        RosterRules.RequireSame(facts.AttendanceRows, roster, source);
        return await operationJournal.ExecuteAsync(
            facts.SchoolId,
            operation,
            id is null ? "CreateTheoryRecord" : "ReviseTheoryRecord",
            id,
            facts,
            actor,
            authority,
            async () =>
            {
                var verified = await lessonSources.RequireCurrentAsync(facts.SourceSnapshotId, facts.LessonId, ct);
                if (!LearningRules.SameSource(verified, source))
                {
                    throw new ConflictException(FailureReasons.SourceStale);
                }

                foreach (var member in facts.AttendanceRows)
                {
                    var (training, _, _, _) = await programmeReader.ResolveAsync(member.EnrollmentId, ct);
                    if (training.StudentId != member.StudentId)
                    {
                        throw new UnprocessableEntityException(FailureReasons.RosterStudentMismatch);
                    }
                }
                TheoryTrainingRecord record;
                if (id is Guid existing)
                {
                    record = await theoryRepository.FindAsync(existing, ct).RequiredAsync();
                    if (record.LessonId != facts.LessonId)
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
                    if (await theoryRepository.FindByLessonAsync(facts.LessonId, ct) is not null)
                    {
                        throw new ConflictException(FailureReasons.TheoryRecordExists);
                    }

                    record = new TheoryTrainingRecord
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = facts.SchoolId,
                        LessonId = facts.LessonId,
                    };
                    theoryRepository.Add(record);
                }
                var old = record.CurrentVersionId is Guid previous
                    ? await theoryRepository.FindVersionAsync(previous, ct).RequiredAsync()
                    : null;
                var fact = new TheoryRecordVersion
                {
                    Id = Guid.NewGuid(),
                    SchoolId = facts.SchoolId,
                    RecordId = record.Id,
                    LessonId = record.LessonId,
                    Version = (old?.Version ?? 0) + 1,
                    SourceSnapshotId = verified.Id,
                    TrainingMinutes = facts.TrainingMinutes,
                    DurationExplanation = facts.DurationExplanation,
                    Validation = Validation.Valid,
                    CreatedBy = actor.UserId,
                    CreatedAt = Now,
                    CorrectionReason = facts.CorrectionReason,
                };
                theoryRepository.Add(fact);
                foreach (var member in facts.AttendanceRows)
                {
                    theoryRepository.Add(
                        new TheoryAttendance
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = facts.SchoolId,
                            RecordVersionId = fact.Id,
                            EnrollmentId = member.EnrollmentId,
                            StudentId = member.StudentId,
                            Attendance = member.Attendance,
                        }
                    );
                }

                record.CurrentVersionId = fact.Id;
                record.Revision++;
                await readinessWithdrawal.RecordChangeAsync(
                    facts.SchoolId,
                    facts.AttendanceRows.Select(x => x.EnrollmentId),
                    actor,
                    "THEORY_VERSION_CHANGED",
                    ct,
                    old is null ? InvalidationScope.ProspectiveOnly : InvalidationScope.HistoricalReviewRequired
                );
                await unitOfWork.SaveChangesAsync(ct);
                return await theoryRecordReader.ReadAsync(record, ct);
            },
            ct
        );
    }

    public async Task<GroupRoster> TheoryRosterAsync(
        Guid school,
        Guid lesson,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(lesson);
        admission.Admit(actor);
        var source = await owners.SourceAsync(school, lesson, ct);
        if (source.SchoolId != school || source.LessonId != lesson)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var authority = await admission.AuthorizeAsync(school, actor, null, ct, source.TeacherId, source.GroupId);
        if (!authority.Administrator && !(authority.Teacher && actor.TeacherId == source.TeacherId))
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        if (
            source.Kind != TrainingKind.Theory
            || source.GroupId is null
            || source.GroupMembershipRevision is null
            || source.ActualStart is null
            || source.ActualEnd is null
        )
        {
            throw new UnprocessableEntityException(FailureReasons.CompletedSourceRequired);
        }

        var roster = await owners.RosterAsync(
            school,
            source.GroupId.Value,
            source.GroupMembershipRevision.Value,
            source.ActualStart.Value,
            source.ActualEnd.Value,
            ct
        );
        if (
            roster.SchoolId != school
            || roster.GroupId != source.GroupId
            || roster.MembershipVersion != source.GroupMembershipRevision
        )
        {
            throw new ServiceUnavailableException(FailureReasons.RosterMismatch);
        }

        return roster;
    }

    public async Task<TheoryRecordDto[]> TheoryRecordsAsync(
        Guid school,
        Guid lesson,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(lesson);
        admission.Admit(actor);
        var source = await owners.SourceAsync(school, lesson, ct);
        if (source.SchoolId != school || source.LessonId != lesson)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var authority = await admission.AuthorizeAsync(school, actor, null, ct, source.TeacherId, source.GroupId);
        if (!authority.Administrator && !(authority.Teacher && actor.TeacherId == source.TeacherId))
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var records = await theoryRepository.ListByLessonAsync(lesson, ct);
        var result = new List<TheoryRecordDto>();
        foreach (var record in records)
        {
            result.Add(await theoryRecordReader.ReadAsync(record, ct));
        }

        return result.ToArray();
    }

    public async Task<TheoryRecordDto> TheoryReadAsync(Guid school, Guid id, LearningActor actor, CancellationToken ct)
    {
        LessonSourceSnapshot source;
        await using (await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            var root = await theoryRepository.FindAsync(id, ct).RequiredAsync();
            var version = await theoryRepository.FindVersionAsync(root.CurrentVersionId!.Value, ct).RequiredAsync();
            source = await sourceRepository.FindSnapshotAsync(version.SourceSnapshotId, ct).RequiredAsync();
        }
        var authority = await admission.AuthorizeAsync(school, actor, null, ct, source.InstructorId, source.GroupId);
        if (!authority.Administrator && !(authority.Teacher && actor.TeacherId == source.InstructorId))
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return await theoryRecordReader.ReadAsync(await theoryRepository.FindAsync(id, ct).RequiredAsync(), ct);
    }
}
