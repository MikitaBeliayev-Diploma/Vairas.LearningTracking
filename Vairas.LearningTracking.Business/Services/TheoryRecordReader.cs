namespace Vairas.LearningTracking.Business.Services;

public sealed class TheoryRecordReader(
    ILessonSourceRepository sourceRepository,
    ITheoryRecordRepository theoryRepository
) : ITheoryRecordReader
{
    public async Task<TheoryRecordResult> ReadAsync(TheoryTrainingRecord record, CancellationToken ct)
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
}
