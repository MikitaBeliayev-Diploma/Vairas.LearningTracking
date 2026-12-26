namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>A theory record of the journal with its versions and the attendance of each learner of the group.</summary>
public interface ITheoryRecordRepository
{
    Task<TheoryTrainingRecord?> FindAsync(Guid id, CancellationToken ct);
    Task<TheoryTrainingRecord?> FindByLessonAsync(Guid lessonId, CancellationToken ct);
    Task<IReadOnlyList<TheoryTrainingRecord>> ListByLessonAsync(Guid lessonId, CancellationToken ct);
    Task<IReadOnlyList<TheoryTrainingRecord>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    Task<TheoryRecordVersion?> FindVersionAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TheoryRecordVersion>> ListVersionsByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    );
    Task<IReadOnlyList<TheoryRecordVersion>> ListVersionsOfRecordsAsync(
        IReadOnlyCollection<Guid> recordIds,
        CancellationToken ct
    );
    Task<TheoryAttendance?> FindAttendanceAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TheoryAttendance>> ListAttendanceAsync(Guid recordVersionId, CancellationToken ct);
    Task<IReadOnlyList<TheoryAttendance>> ListAttendanceOfVersionsAsync(
        IReadOnlyCollection<Guid> recordVersionIds,
        CancellationToken ct
    );
    Task<IReadOnlyList<TheoryAttendance>> ListAttendanceOfEnrollmentAsync(Guid enrollmentId, CancellationToken ct);
    void Add(TheoryTrainingRecord record);
    void Add(TheoryRecordVersion version);
    void Add(TheoryAttendance attendance);
}
