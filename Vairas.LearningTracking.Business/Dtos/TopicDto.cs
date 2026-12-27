namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>One version-owned topic. IDs remain stable while editing a draft.</summary>
public sealed record TopicDto(Guid TopicId, string Key, string Name, string? Description = null);
