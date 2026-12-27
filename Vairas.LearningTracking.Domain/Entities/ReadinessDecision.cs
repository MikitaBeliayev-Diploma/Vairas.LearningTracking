namespace Vairas.LearningTracking.Domain.Entities;

public sealed class ReadinessDecision : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ReadinessId { get; init; }
    public required Guid EvaluationId { get; init; }
    public required Guid ActorId { get; init; }
    public DateTimeOffset DecidedAt { get; set; }
    public Decision Decision { get; set; }
    public string Reason { get; set; } = "";
    public string AuthorityBasis { get; set; } = "";
    public required Guid CommandId { get; init; }
    public DateTimeOffset? InvalidatedAt { get; set; }
    public Guid? InvalidatedBy { get; set; }
    public string? InvalidationReason { get; set; }
    public long? InvalidationDependencyRevision { get; set; }
    public InvalidationScope? InvalidationScope { get; set; }
    public DateTimeOffset? InvalidationEffectiveAt { get; set; }
    public required Guid EnrollmentId { get; init; }

    /// <summary>Withdraws the approval: a fact it was based on changed.</summary>
    public void Invalidate(
        Guid invalidatedBy,
        DateTimeOffset invalidatedAt,
        string reason,
        long dependencyRevision,
        InvalidationScope scope,
        DateTimeOffset? effectiveAt
    )
    {
        InvalidatedAt = invalidatedAt;
        InvalidatedBy = invalidatedBy;
        InvalidationReason = reason;
        InvalidationDependencyRevision = dependencyRevision;
        InvalidationScope = scope;
        InvalidationEffectiveAt = effectiveAt;
    }
}
