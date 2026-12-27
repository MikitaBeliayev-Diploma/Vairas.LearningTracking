namespace Vairas.LearningTracking.Domain.Entities;

public sealed class StudentTraining : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid StudentId { get; init; }
    public string CategoryCode { get; set; } = "";
    public Guid? ProgramVersionId { get; set; }
    public Guid? ProgramAssignedBy { get; set; }
    public DateTimeOffset? ProgramAssignedAt { get; set; }
    public long DependencyRevision { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Binds the training to a programme version. The binding is made once.</summary>
    public void AssignProgramme(Guid programVersionId, Guid assignedBy, DateTimeOffset assignedAt)
    {
        ProgramVersionId = programVersionId;
        ProgramAssignedBy = assignedBy;
        ProgramAssignedAt = assignedAt;
    }

    /// <summary>Something the readiness of this training depends on changed.</summary>
    public void MarkDependencyChanged()
    {
        DependencyRevision++;
    }
}
