namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>RosterParticipant response for one immutable practical fact version.</summary>
public sealed record ParticipantResponseDto(ResponseRole Role, ResponseKind Response, int FactVersion);
