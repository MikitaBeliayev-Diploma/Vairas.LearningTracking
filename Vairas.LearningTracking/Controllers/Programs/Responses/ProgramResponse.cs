namespace Vairas.LearningTracking.Controllers.Programs.Responses;

/// <summary>Immutable programme identity and optimistic revision.</summary>
public sealed record ProgramResponse(Guid ProgramId, Guid SchoolId, string CategoryCode, string Name, long Revision);
