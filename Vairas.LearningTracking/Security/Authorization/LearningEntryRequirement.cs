namespace Vairas.LearningTracking.Security.Authorization;

/// <param name="Scope">The scope a workload needs on an internal route; none on a public route.</param>
public sealed record LearningEntryRequirement(string? Scope = null) : IAuthorizationRequirement;
