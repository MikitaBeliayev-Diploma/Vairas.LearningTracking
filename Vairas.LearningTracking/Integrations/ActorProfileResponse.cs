namespace Vairas.LearningTracking.Integrations;

public sealed record ActorProfileResponse(Guid UserId, string Status, Guid? StudentId, Guid? TeacherId);
