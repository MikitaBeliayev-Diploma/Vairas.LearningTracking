namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>One independently checked prerequisite.</summary>
public sealed record RequirementCheckDto(
    Guid RequirementId,
    FormalStatus Status,
    int? ObservedMinutes,
    int? ObservedMark,
    string Explanation
);
