namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Immutable published programme rule edition and verification provenance.</summary>
public sealed record DocumentEvidenceRuleSourceDto(
    string Code,
    string SourceUri,
    string Edition,
    string Applicability,
    Guid? VerifiedBy,
    DateTimeOffset? VerifiedAt
);
