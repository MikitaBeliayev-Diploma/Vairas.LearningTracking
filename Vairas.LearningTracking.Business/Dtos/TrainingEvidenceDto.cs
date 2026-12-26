namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Immutable evidence with a current release assessment; historical Ready alone grants no release.</summary>
public sealed record TrainingEvidenceDto(
    Guid SnapshotId,
    Guid EnrollmentId,
    Guid ProgramVersionId,
    EvidenceKind Kind,
    EvidenceStatus Status,
    long DependencyRevision,
    Guid? ChecklistVersionId,
    bool Current,
    EvidenceCheckDto[] Checks,
    Guid SchoolId
);
