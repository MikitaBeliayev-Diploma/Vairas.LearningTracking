namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class PracticalRecordRepository(LearningDbContext db) : IPracticalRecordRepository
{
    public Task<PracticalTrainingRecord?> FindAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<PracticalTrainingRecord>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<PracticalTrainingRecord?> FindByLessonAsync(Guid lessonId, Guid enrollmentId, CancellationToken ct)
    {
        return db.OfSchool<PracticalTrainingRecord>()
            .SingleOrDefaultAsync(x => x.LessonId == lessonId && x.EnrollmentId == enrollmentId, ct);
    }

    public async Task<IReadOnlyList<PracticalTrainingRecord>> ListByEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<PracticalTrainingRecord>().Where(x => x.EnrollmentId == enrollmentId).ToArrayAsync(ct);
    }

    public Task<PracticalRecordVersion?> FindVersionAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<PracticalRecordVersion>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<PracticalRecordVersion>> ListVersionsAsync(
        IReadOnlyCollection<Guid> recordIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<PracticalRecordVersion>().Where(x => recordIds.Contains(x.RecordId)).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<PracticalRecordResponse>> ListResponsesAsync(Guid recordId, CancellationToken ct)
    {
        return await db.OfSchool<PracticalRecordResponse>().Where(x => x.RecordId == recordId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<PracticalRecordResponse>> ListResponsesOfRecordsAsync(
        IReadOnlyCollection<Guid> recordIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<PracticalRecordResponse>().Where(x => recordIds.Contains(x.RecordId)).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<PracticalRecordResponse>> ListResponsesOfVersionAsync(
        Guid recordVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<PracticalRecordResponse>()
            .Where(x => x.RecordVersionId == recordVersionId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<PracticalRecordTopic>> ListTopicsAsync(Guid recordVersionId, CancellationToken ct)
    {
        return await db.OfSchool<PracticalRecordTopic>()
            .Where(x => x.RecordVersionId == recordVersionId)
            .ToArrayAsync(ct);
    }

    public void Add(PracticalTrainingRecord record)
    {
        db.PracticalTrainingRecords.Add(record);
    }

    public void Add(PracticalRecordVersion version)
    {
        db.PracticalRecordVersions.Add(version);
    }

    public void Add(PracticalRecordTopic topic)
    {
        db.PracticalRecordTopics.Add(topic);
    }

    public void Add(PracticalRecordResponse response)
    {
        db.PracticalRecordResponses.Add(response);
    }
}
