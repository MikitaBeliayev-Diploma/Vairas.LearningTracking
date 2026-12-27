namespace Vairas.LearningTracking.Business.Models;

/// <summary>One authoritative as-of roster participant.</summary>
public sealed record RosterParticipant(Guid EnrollmentId, Guid StudentId);
