namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class AssessmentRepository(LearningDbContext db) : IAssessmentRepository
{
    public Task<Assessment?> FindAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<Assessment>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<Assessment?> FindByAppointmentAsync(Guid appointmentId, CancellationToken ct)
    {
        return db.OfSchool<Assessment>().SingleOrDefaultAsync(x => x.AppointmentId == appointmentId, ct);
    }

    public async Task<IReadOnlyList<Assessment>> ListByEnrollmentAsync(Guid enrollmentId, CancellationToken ct)
    {
        return await db.OfSchool<Assessment>().Where(x => x.EnrollmentId == enrollmentId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<Assessment>> ListAttemptsAsync(
        Guid enrollmentId,
        Guid definitionVersionId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<Assessment>()
            .Where(x => x.EnrollmentId == enrollmentId && x.DefinitionVersionId == definitionVersionId)
            .ToArrayAsync(ct);
    }

    public Task<AssessmentResultVersion?> FindResultVersionAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<AssessmentResultVersion>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<AssessmentResultVersion>> ListResultVersionsAsync(
        Guid assessmentId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AssessmentResultVersion>().Where(x => x.AssessmentId == assessmentId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<AssessmentResultVersion>> ListResultVersionsOfEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AssessmentResultVersion>().Where(x => x.EnrollmentId == enrollmentId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<AssessmentTopicResult>> ListTopicResultsAsync(
        IReadOnlyCollection<Guid> resultVersionIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<AssessmentTopicResult>()
            .Where(x => resultVersionIds.Contains(x.ResultVersionId))
            .ToArrayAsync(ct);
    }

    public void Add(Assessment assessment)
    {
        db.Assessments.Add(assessment);
    }

    public void Add(AssessmentResultVersion version)
    {
        db.AssessmentResultVersions.Add(version);
    }

    public void Add(AssessmentTopicResult topicResult)
    {
        db.AssessmentTopicResults.Add(topicResult);
    }
}
