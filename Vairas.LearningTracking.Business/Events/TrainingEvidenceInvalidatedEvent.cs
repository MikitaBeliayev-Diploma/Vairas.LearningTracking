namespace Vairas.LearningTracking.Business.Events;

/// <summary>Something the evidence of an enrollment was built on has changed; what was prepared from it is stale.</summary>
public sealed record TrainingEvidenceInvalidatedEvent(
    Guid SchoolId,
    Guid EnrollmentId,
    long DependencyRevision,
    string Reason
);
