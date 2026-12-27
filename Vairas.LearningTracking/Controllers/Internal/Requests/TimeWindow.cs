namespace Vairas.LearningTracking.Controllers.Internal.Requests;

/// <summary>Half-open UTC planning window.</summary>
public sealed record TimeWindow(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
