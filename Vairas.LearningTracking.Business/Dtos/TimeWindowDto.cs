namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Half-open UTC planning window.</summary>
public sealed record TimeWindowDto(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
