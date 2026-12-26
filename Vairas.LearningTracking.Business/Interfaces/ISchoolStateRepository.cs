namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the school service last said about an enrollment and about the school as a whole.</summary>
public interface ISchoolStateRepository
{
    Task<EnrollmentSourceState?> FindEnrollmentStateAsync(Guid enrollmentId, CancellationToken ct);
    Task<SchoolSourceState?> FindSchoolStateAsync(Guid schoolId, CancellationToken ct);
    void Add(EnrollmentSourceState state);
    void Add(SchoolSourceState state);
}
