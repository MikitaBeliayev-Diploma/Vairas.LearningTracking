namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Immutable enrollment-only evidence with current freshness kept separate.</summary>
public sealed record DocumentEvidenceDto(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid SnapshotId,
    string Kind,
    long DependencyRevision,
    long CurrentDependencyRevision,
    string Status,
    bool IsCurrent,
    bool SourcesVerified,
    string SourceSnapshotVersion,
    string SchemaVersion,
    DateTimeOffset PreparedAt,
    DocumentEvidenceRowDto[] Rows,
    DocumentEvidenceCheckDto[] Checks,
    Guid? ProgramVersionId = null,
    Guid? ChecklistVersionId = null,
    DocumentEvidenceRuleSourceDto[]? RuleSources = null,
    Guid? PreparedBy = null,
    int? ConfirmedTheoryMinutes = null,
    int? ConfirmedPracticalMinutes = null
);
