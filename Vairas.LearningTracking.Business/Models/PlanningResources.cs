namespace Vairas.LearningTracking.Business.Models;

/// <summary>School metadata required to construct bounded candidates without calling back to Scheduling.</summary>
public sealed record PlanningResources(
    Guid SchoolId,
    string Category,
    Guid BranchId,
    Guid[] TeacherIds,
    RosterParticipant[] Participants,
    DateTimeOffset ValidUntil
);
