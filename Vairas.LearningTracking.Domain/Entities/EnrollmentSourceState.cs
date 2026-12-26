namespace Vairas.LearningTracking.Domain.Entities;

public sealed class EnrollmentSourceState : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public long Revision { get; set; }
    public string Status { get; set; } = "";
    public DateTimeOffset VerifiedAt { get; set; }

    /// <summary>Notes the revision and status of the enrollment reported by School Management.</summary>
    public void Observe(long revision, string status, DateTimeOffset verifiedAt)
    {
        Revision = revision;
        Status = status;
        VerifiedAt = verifiedAt;
    }
}
