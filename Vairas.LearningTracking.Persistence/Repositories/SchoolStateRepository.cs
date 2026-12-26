namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class SchoolStateRepository(LearningDbContext db) : ISchoolStateRepository
{
    public Task<EnrollmentSourceState?> FindEnrollmentStateAsync(Guid enrollmentId, CancellationToken ct)
    {
        return db.OfSchool<EnrollmentSourceState>().SingleOrDefaultAsync(x => x.Id == enrollmentId, ct);
    }

    public Task<SchoolSourceState?> FindSchoolStateAsync(Guid schoolId, CancellationToken ct)
    {
        return db.OfSchool<SchoolSourceState>().SingleOrDefaultAsync(x => x.Id == schoolId, ct);
    }

    public void Add(EnrollmentSourceState state)
    {
        db.EnrollmentSourceStates.Add(state);
    }

    public void Add(SchoolSourceState state)
    {
        db.SchoolSourceStates.Add(state);
    }
}
