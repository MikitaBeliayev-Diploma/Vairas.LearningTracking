namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The training of one enrollment. Its identifier is the identifier of the enrollment.</summary>
public interface IStudentTrainingRepository
{
    Task<StudentTraining?> FindAsync(Guid enrollmentId, CancellationToken ct);
    void Add(StudentTraining training);
}
