namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Retained declaration of human-controlled reporting.</summary>
public sealed record ReportingDeclarationDto(Guid DeclarationId, Guid SnapshotId, DateTimeOffset DeclaredAt);
