namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Compare-and-set revision for a lifecycle action.</summary>
public sealed record ChangeProgramVersionStatusCommand(long ExpectedRevision, string? Reason = null);
