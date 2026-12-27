namespace Vairas.LearningTracking.Domain.Entities;

public sealed class Assessment : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public required Guid ProgramVersionId { get; init; }
    public required Guid DefinitionVersionId { get; init; }
    public int AttemptNumber { get; set; }
    public Guid? AppointmentId { get; set; }
    public long Revision { get; set; }

    /// <summary>Moves the assessment to its next revision: something stored in its own rows changed.</summary>
    public void MarkChanged()
    {
        Revision++;
    }
}
