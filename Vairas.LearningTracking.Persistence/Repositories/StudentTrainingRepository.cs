namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class StudentTrainingRepository(LearningDbContext db) : IStudentTrainingRepository
{
    public Task<StudentTraining?> FindAsync(Guid enrollmentId, CancellationToken ct)
    {
        return db.OfSchool<StudentTraining>().SingleOrDefaultAsync(x => x.Id == enrollmentId, ct);
    }

    public void Add(StudentTraining training)
    {
        db.StudentTrainings.Add(training);
    }
}
