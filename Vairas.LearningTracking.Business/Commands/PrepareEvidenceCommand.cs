namespace Vairas.LearningTracking.Business.Commands;

/// <summary>Prepare an immutable journal or completion report evidence evaluation.</summary>
public sealed record PrepareEvidenceCommand(EvidenceKind Kind);
