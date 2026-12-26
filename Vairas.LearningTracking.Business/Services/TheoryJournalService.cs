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
    TimeProvider clock
) : ITheoryJournalService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<CommandResult<TheoryRecordResult>> TheoryAsync(
        Guid? id,
        TheoryFactsRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireId(request.LessonId);
        InputRules.RequireId(request.SourceSnapshotId);
        if (
            request.AttendanceRows is null
            || request.AttendanceRows.Length is 0 or > 1000
            || request.AttendanceRows.Any(x => x is null)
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
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        request = request with { AttendanceRows = request.AttendanceRows.OrderBy(x => x.EnrollmentId).ToArray() };
        var incoming = await owners.SourceAsync(request.SchoolId, request.LessonId, ct);
        var authority = await admission.AuthorizeAsync(
            request.SchoolId,
            actor,
            null,
            ct,
            incoming.TeacherId,
            incoming.GroupId
        );
        authority.RequireInstructorOf(actor, incoming.ToSnapshot(Now));
        var source = await lessonSources.ReconcileAsync(request.SchoolId, request.LessonId, incoming, actor, ct);
        if (source.Kind != TrainingKind.Theory)
        {
            throw new UnprocessableEntityException(FailureReasons.TheorySourceRequired);
        }

        LearningRules.TeachingMinutes(source, request.TrainingMinutes, request.DurationExplanation);
        var roster = await owners.RosterAsync(
            request.SchoolId,
            source.GroupId!.Value,
            source.MembershipRevision!.Value,
            source.ActualStart!.Value,
            source.ActualEnd!.Value,
            ct
        );
        SameRoster(request.AttendanceRows, roster, source);
        return await operationJournal.ExecuteAsync(
            request.SchoolId,
            operation,
            id is null ? "CreateTheoryRecord" : "ReviseTheoryRecord",
            id,
            request,
            actor,
            authority,
            async () =>
            {
                var verified = await lessonSources.RequireCurrentAsync(request.SourceSnapshotId, request.LessonId, ct);
                if (!LearningRules.SameSource(verified, source))
                {
                    throw new ConflictException(FailureReasons.SourceStale);
                }

                foreach (var member in request.AttendanceRows)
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
                    if (record.LessonId != request.LessonId)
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
                    if (await theoryRepository.FindByLessonAsync(request.LessonId, ct) is not null)
                    {
                        throw new ConflictException(FailureReasons.TheoryRecordExists);
                    }

                    record = new TheoryTrainingRecord
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = request.SchoolId,
                        LessonId = request.LessonId,
                    };
                    theoryRepository.Add(record);
                }
                var old = record.CurrentVersionId is Guid previous
                    ? await theoryRepository.FindVersionAsync(previous, ct).RequiredAsync()
                    : null;
                var fact = new TheoryRecordVersion
                {
                    Id = Guid.NewGuid(),
                    SchoolId = request.SchoolId,
                    RecordId = record.Id,
                    LessonId = record.LessonId,
                    Version = (old?.Version ?? 0) + 1,
                    SourceSnapshotId = verified.Id,
                    TrainingMinutes = request.TrainingMinutes,
                    DurationExplanation = request.DurationExplanation,
                    Validation = Validation.Valid,
                    CreatedBy = actor.UserId,
                    CreatedAt = Now,
                    CorrectionReason = request.CorrectionReason,
                };
                theoryRepository.Add(fact);
                foreach (var member in request.AttendanceRows)
                {
                    theoryRepository.Add(
                        new TheoryAttendance
                        {
                            Id = Guid.NewGuid(),
                            SchoolId = request.SchoolId,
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
                    request.SchoolId,
                    request.AttendanceRows.Select(x => x.EnrollmentId),
                    actor,
                    "THEORY_VERSION_CHANGED",
                    ct,
                    old is null ? InvalidationScope.ProspectiveOnly : InvalidationScope.HistoricalReviewRequired
                );
                await unitOfWork.SaveChangesAsync(ct);
                return await TheoryDto(record, ct);
            },
            ct
        );
    }

    private async Task<TheoryRecordResult> TheoryDto(TheoryTrainingRecord record, CancellationToken ct)
    {
        var fact = await theoryRepository.FindVersionAsync(record.CurrentVersionId!.Value, ct).RequiredAsync();
        var rows = await theoryRepository.ListAttendanceAsync(fact.Id, ct);
        var sourceState = await sourceRepository.FindStateAsync(record.LessonId, ct);
        var current =
            sourceState?.CurrentSnapshotId == fact.SourceSnapshotId && sourceState.Freshness == Freshness.Current;
        return new(
            record.Id,
            record.Revision,
            fact.Version,
            fact.ConfirmedAt is null ? "Pending"
                : current ? "Confirmed"
                : "RevalidationRequired",
            new(
                fact.SchoolId,
                fact.LessonId,
                fact.SourceSnapshotId,
                fact.TrainingMinutes,
                rows.OrderBy(x => x.EnrollmentId)
                    .Select(x => new AttendanceInput(x.EnrollmentId, x.StudentId, x.Attendance))
                    .ToArray(),
                fact.DurationExplanation
            ),
            fact.ConfirmedBy,
            fact.ConfirmedAt,
            current
        );
    }

    public async Task<Roster> TheoryRosterAsync(Guid school, Guid lesson, LearningActor actor, CancellationToken ct)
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

    public async Task<TheoryRecordResult[]> TheoryRecordsAsync(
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
        var result = new List<TheoryRecordResult>();
        foreach (var record in records)
        {
            result.Add(await TheoryDto(record, ct));
        }

        return result.ToArray();
    }

    public async Task<TheoryRecordResult> TheoryReadAsync(
        Guid school,
        Guid id,
        LearningActor actor,
        CancellationToken ct
    )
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
        return await TheoryDto(await theoryRepository.FindAsync(id, ct).RequiredAsync(), ct);
    }

    public async Task<CommandResult<TheoryRecordResult>> ConfirmTheoryAsync(
        Guid school,
        Guid id,
        long revision,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        TheoryRecordResult saved = await TheoryReadAsync(school, id, actor, ct);
        var source = await lessonSources.FetchAsync(school, saved.Facts.LessonId, actor, ct);
        var authority = await admission.AuthorizeAsync(school, actor, null, ct, source.InstructorId, source.GroupId);
        authority.RequireInstructorOf(actor, source);
        LearningRules.TeachingMinutes(source, saved.Facts.TrainingMinutes, saved.Facts.DurationExplanation);
        var roster = await owners.RosterAsync(
            school,
            source.GroupId!.Value,
            source.MembershipRevision!.Value,
            source.ActualStart!.Value,
            source.ActualEnd!.Value,
            ct
        );
        SameRoster(saved.Facts.AttendanceRows, roster, source);
        return await operationJournal.ExecuteAsync(
            school,
            operation,
            "ConfirmTheoryRecord",
            id,
            new { revision },
            actor,
            authority,
            async () =>
            {
                var record = await theoryRepository.FindAsync(id, ct).RequiredAsync();
                if (record.Revision != revision || record.Revision != saved.Revision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                var fact = await theoryRepository.FindVersionAsync(record.CurrentVersionId!.Value, ct).RequiredAsync();
                await lessonSources.RequireCurrentAsync(fact.SourceSnapshotId, fact.LessonId, ct);
                if (fact.Version != saved.FactVersion || fact.SourceSnapshotId != source.Id)
                {
                    throw new ConflictException(FailureReasons.SourceStale);
                }

                foreach (var member in saved.Facts.AttendanceRows)
                {
                    await programmeReader.ResolveAsync(member.EnrollmentId, ct);
                }

                if (fact.ConfirmedAt is not null)
                {
                    return await TheoryDto(record, ct);
                }

                fact.ConfirmedBy = actor.UserId;
                fact.ConfirmedAt = Now;
                record.Revision++;
                await readinessWithdrawal.RecordChangeAsync(
                    school,
                    saved.Facts.AttendanceRows.Select(x => x.EnrollmentId),
                    actor,
                    "THEORY_CONFIRMED",
                    ct,
                    InvalidationScope.ProspectiveOnly
                );
                await unitOfWork.SaveChangesAsync(ct);
                return await TheoryDto(record, ct);
            },
            ct
        );
    }

    private static void SameRoster(AttendanceInput[] attendance, Roster roster, LessonSourceSnapshot source)
    {
        if (
            roster.SchoolId != source.SchoolId
            || roster.GroupId != source.GroupId
            || roster.MembershipVersion != source.MembershipRevision
            || roster.Participants is null
            || roster.Participants.Length == 0
            || attendance is null
            || attendance.Any(x => x is null || !Enum.IsDefined(x.Attendance))
            || attendance.Select(x => x.EnrollmentId).Distinct().Count() != attendance.Length
            || attendance.Select(x => x.StudentId).Distinct().Count() != attendance.Length
            || roster.Participants.Select(x => x.EnrollmentId).Distinct().Count() != roster.Participants.Length
            || !attendance
                .Select(x => (x.EnrollmentId, x.StudentId))
                .ToHashSet()
                .SetEquals(roster.Participants.Select(x => (x.EnrollmentId, x.StudentId)))
        )
        {
            throw new UnprocessableEntityException(FailureReasons.RosterMismatch);
        }
    }
}
