namespace Vairas.LearningTracking.Controllers.Programs.Requests;

/// <summary>Compare-and-set revision for a lifecycle action.</summary>
public sealed record RevisionRequest(long ExpectedRevision, string? Reason = null);
