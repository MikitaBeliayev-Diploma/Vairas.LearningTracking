namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The facts of a lesson as the scheduling service reported them, and which report is the current one.</summary>
public interface ILessonSourceRepository
{
    Task<LessonSourceSnapshot?> FindSnapshotAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<LessonSourceSnapshot>> ListSnapshotsOfEnrollmentAsync(Guid enrollmentId, CancellationToken ct);
    Task<IReadOnlyList<LessonSourceSnapshot>> ListSnapshotsOfLessonsAsync(
        IReadOnlyCollection<Guid> lessonIds,
        CancellationToken ct
    );
    Task<LessonSourceState?> FindStateAsync(Guid lessonId, CancellationToken ct);
    Task<IReadOnlyList<LessonSourceState>> ListStatesAsync(IReadOnlyCollection<Guid> lessonIds, CancellationToken ct);
    void Add(LessonSourceSnapshot snapshot);
    void Add(LessonSourceState state);
}
