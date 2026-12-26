namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Optional assessment topic mark; never determines the overall outcome.</summary>
public sealed record TopicMarkDto(Guid AssessmentTopicId, int Mark, string? Comment = null);
