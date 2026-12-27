namespace Vairas.LearningTracking.Integrations;

public sealed record SessionValidationResponse(bool Active, Guid IdentityId, Guid SessionId, DateTimeOffset ValidUntil);
