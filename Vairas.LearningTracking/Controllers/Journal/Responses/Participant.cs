namespace Vairas.LearningTracking.Controllers.Journal.Responses;

/// <summary>One authoritative as-of roster participant.</summary>
public sealed record Participant(Guid EnrollmentId, Guid StudentId);
