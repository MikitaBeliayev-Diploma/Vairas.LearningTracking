namespace Vairas.LearningTracking.Business.Commands;

/// <summary>User declaration of manual reporting. It is not an external submission acknowledgement.</summary>
public sealed record DeclareReportingCommand(Guid SnapshotId, string Statement);
