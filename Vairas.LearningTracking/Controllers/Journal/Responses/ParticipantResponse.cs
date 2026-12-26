namespace Vairas.LearningTracking.Controllers.Journal.Responses;

/// <summary>Participant response for one immutable practical fact version.</summary>
public sealed record ParticipantResponse(ResponseRole Role, ResponseKind Response, int FactVersion);
