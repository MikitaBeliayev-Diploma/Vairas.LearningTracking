namespace Vairas.LearningTracking.Controllers.Training.Responses;

/// <summary>Retained declaration of human-controlled reporting.</summary>
public sealed record ReportingDeclarationResponse(Guid DeclarationId, Guid SnapshotId, DateTimeOffset DeclaredAt);
