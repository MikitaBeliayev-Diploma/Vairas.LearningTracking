namespace Vairas.LearningTracking.Controllers.Training.Requests;

/// <summary>Prepare an immutable journal or completion report evidence evaluation.</summary>
public sealed record PrepareEvidenceRequest(EvidenceKind Kind);
