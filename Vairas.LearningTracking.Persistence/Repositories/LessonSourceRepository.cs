namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class LessonSourceRepository(LearningDbContext db) : ILessonSourceRepository
{
    public Task<LessonSourceSnapshot?> FindSnapshotAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<LessonSourceSnapshot>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<LessonSourceSnapshot>> ListSnapshotsOfEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<LessonSourceSnapshot>().Where(x => x.EnrollmentId == enrollmentId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<LessonSourceSnapshot>> ListSnapshotsOfLessonsAsync(
        IReadOnlyCollection<Guid> lessonIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<LessonSourceSnapshot>().Where(x => lessonIds.Contains(x.LessonId)).ToArrayAsync(ct);
    }

    public Task<LessonSourceState?> FindStateAsync(Guid lessonId, CancellationToken ct)
    {
        return db.OfSchool<LessonSourceState>().SingleOrDefaultAsync(x => x.LessonId == lessonId, ct);
    }

    public async Task<IReadOnlyList<LessonSourceState>> ListStatesAsync(
        IReadOnlyCollection<Guid> lessonIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<LessonSourceState>().Where(x => lessonIds.Contains(x.LessonId)).ToArrayAsync(ct);
    }

    public void Add(LessonSourceSnapshot snapshot)
    {
        db.LessonSourceSnapshots.Add(snapshot);
    }

    public void Add(LessonSourceState state)
    {
        db.LessonSourceStates.Add(state);
    }
}
