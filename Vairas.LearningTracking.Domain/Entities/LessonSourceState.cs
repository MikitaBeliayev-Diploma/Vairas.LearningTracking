namespace Vairas.LearningTracking.Domain.Entities;

public sealed class LessonSourceState : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid LessonId { get; init; }
    public required Guid CurrentSnapshotId { get; set; }
    public Freshness Freshness { get; set; }
    public DateTimeOffset LastVerifiedAt { get; set; }
    public string? Reason { get; set; }

    /// <summary>The lesson source was read from Scheduling and agrees with the current snapshot.</summary>
    public void Confirm(DateTimeOffset verifiedAt)
    {
        Freshness = Freshness.Current;
        LastVerifiedAt = verifiedAt;
        Reason = null;
    }

    /// <summary>A newer snapshot of the lesson becomes the current one.</summary>
    public void Follow(Guid snapshotId, DateTimeOffset verifiedAt)
    {
        CurrentSnapshotId = snapshotId;
        Confirm(verifiedAt);
    }

    /// <summary>Scheduling answered something that contradicts the current snapshot; the lesson waits for reconciliation.</summary>
    public void Hold(string reason)
    {
        Freshness = Freshness.ReconciliationPending;
        Reason = reason;
    }

    /// <summary>The lesson could not be read from Scheduling; the reason tells an outage from a missing lesson.</summary>
    public void MarkUnavailable(string reason)
    {
        Freshness = Freshness.Unavailable;
        Reason = reason;
    }
}
