namespace Vairas.LearningTracking.Security;

public sealed record EntryRequirement(string? Scope = null) : IAuthorizationRequirement;
