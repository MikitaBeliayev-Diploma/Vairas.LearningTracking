namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TrainingProgram : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public string CategoryCode { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public long Revision { get; set; }

    /// <summary>Moves the programme to its next revision: something stored in its own rows changed.</summary>
    public void MarkChanged()
    {
        Revision++;
    }
}
