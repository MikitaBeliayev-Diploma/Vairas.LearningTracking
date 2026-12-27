namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Current exact applicability and approval evidence; no examination is conducted here.</summary>
public sealed record AssessmentEvidenceDto(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid AssessmentDefinitionVersionId,
    Guid ReadinessEvaluationId,
    Guid StudentId,
    TrainingKind Kind,
    string Category,
    bool Allowed,
    bool LegalApplicabilityVerified,
    DateTimeOffset ValidUntil
);
