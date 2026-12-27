namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>One normalized snapshot or evidence-item check.</summary>
public sealed record EvidenceCheckDto(
    string Code,
    string Field,
    CheckScope Scope,
    Guid? EvidenceItemId,
    CheckOutcome Outcome,
    string Explanation
);
