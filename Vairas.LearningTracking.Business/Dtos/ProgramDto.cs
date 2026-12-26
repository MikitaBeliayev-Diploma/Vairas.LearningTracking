namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Immutable programme identity and optimistic revision.</summary>
public sealed record ProgramDto(Guid ProgramId, Guid SchoolId, string CategoryCode, string Name, long Revision);
