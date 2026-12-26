namespace Vairas.LearningTracking.Business.Commands;

/// <summary>First programme identity within one school and category.</summary>
public sealed record CreateProgramCommand(Guid SchoolId, string CategoryCode, string Name);
