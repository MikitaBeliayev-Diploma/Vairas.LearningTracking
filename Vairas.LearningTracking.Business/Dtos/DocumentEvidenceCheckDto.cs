namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Retained owner-calculated checklist observation.</summary>
public sealed record DocumentEvidenceCheckDto(string Code, string Field, string Outcome, string Explanation);
