namespace Vairas.LearningTracking.Domain.Entities;

public sealed class PracticalTrainingRecord : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid LessonId { get; init; }
    public required Guid EnrollmentId { get; init; }
    public Guid? CurrentVersionId { get; set; }
    public long Revision { get; set; }

    /// <summary>Makes a newly written version the current one and moves the record to its next revision.</summary>
    public void Revise(Guid versionId)
    {
        CurrentVersionId = versionId;
        Revision++;
    }

    /// <summary>Moves the record to its next revision: something stored in its own rows changed.</summary>
    public void MarkChanged()
    {
        Revision++;
    }
}
