namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>An internal declaration that reporting was done manually outside the system; never an external acknowledgement.</summary>
public sealed record ReportingDeclarationDetailDto(
    Guid DeclarationId,
    Guid SnapshotId,
    Guid ActorUserId,
    DateTimeOffset DeclaredAt,
    string Statement
);
