namespace Vairas.LearningTracking.Business.Services;

public sealed class TheoryConfirmationService(
    IUnitOfWork unitOfWork,
    ITheoryRecordRepository theoryRepository,
    ILearningOwners owners,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IReadinessWithdrawal readinessWithdrawal,
    IProgrammeReader programmeReader,
    ILessonSourceService lessonSources,
    ITheoryRecordReader theoryRecordReader,
    ITheoryJournalService theoryJournal,
    TimeProvider clock
) : ITheoryConfirmationService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<CommandResult<TheoryRecordResult>> ConfirmTheoryAsync(
        Guid school,
        Guid id,
        long revision,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        TheoryRecordResult saved = await theoryJournal.TheoryReadAsync(school, id, actor, ct);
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
        RosterRules.RequireSame(saved.Facts.AttendanceRows, roster, source);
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
                    return await theoryRecordReader.ReadAsync(record, ct);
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
                return await theoryRecordReader.ReadAsync(record, ct);
            },
            ct
        );
    }
}
