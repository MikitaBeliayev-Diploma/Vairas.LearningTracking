namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class TheoryRecordRepository(LearningDbContext db) : ITheoryRecordRepository
{
    public Task<TheoryTrainingRecord?> FindAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<TheoryTrainingRecord>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<TheoryTrainingRecord?> FindByLessonAsync(Guid lessonId, CancellationToken ct)
    {
        return db.OfSchool<TheoryTrainingRecord>().SingleOrDefaultAsync(x => x.LessonId == lessonId, ct);
    }

    public async Task<IReadOnlyList<TheoryTrainingRecord>> ListByLessonAsync(Guid lessonId, CancellationToken ct)
    {
        return await db.OfSchool<TheoryTrainingRecord>().Where(x => x.LessonId == lessonId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TheoryTrainingRecord>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TheoryTrainingRecord>().Where(x => ids.Contains(x.Id)).ToArrayAsync(ct);
    }

    public Task<TheoryRecordVersion?> FindVersionAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<TheoryRecordVersion>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<TheoryRecordVersion>> ListVersionsByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TheoryRecordVersion>().Where(x => ids.Contains(x.Id)).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TheoryRecordVersion>> ListVersionsOfRecordsAsync(
        IReadOnlyCollection<Guid> recordIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TheoryRecordVersion>().Where(x => recordIds.Contains(x.RecordId)).ToArrayAsync(ct);
    }

    public Task<TheoryAttendance?> FindAttendanceAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<TheoryAttendance>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<TheoryAttendance>> ListAttendanceAsync(Guid recordVersionId, CancellationToken ct)
    {
        return await db.OfSchool<TheoryAttendance>().Where(x => x.RecordVersionId == recordVersionId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TheoryAttendance>> ListAttendanceOfVersionsAsync(
        IReadOnlyCollection<Guid> recordVersionIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TheoryAttendance>()
            .Where(x => recordVersionIds.Contains(x.RecordVersionId))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TheoryAttendance>> ListAttendanceOfEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TheoryAttendance>().Where(x => x.EnrollmentId == enrollmentId).ToArrayAsync(ct);
    }

    public void Add(TheoryTrainingRecord record)
    {
        db.TheoryTrainingRecords.Add(record);
    }

    public void Add(TheoryRecordVersion version)
    {
        db.TheoryRecordVersions.Add(version);
    }

    public void Add(TheoryAttendance attendance)
    {
        db.TheoryAttendances.Add(attendance);
    }
}
