namespace Vairas.LearningTracking.Domain.Entities;

public sealed class SchoolSourceState : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public long Revision { get; set; }
    public DateTimeOffset LastVerifiedAt { get; set; }

    /// <summary>Notes a revision reported by School Management. An older report never moves the revision back.</summary>
    public void Observe(long revision, DateTimeOffset verifiedAt)
    {
        Revision = Math.Max(Revision, revision);
        LastVerifiedAt = verifiedAt;
    }
}
