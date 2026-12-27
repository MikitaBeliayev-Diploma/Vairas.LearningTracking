namespace Vairas.LearningTracking.Controllers.Journal.Responses;

/// <summary>Exact historical roster, not the current group roster substituted for it.</summary>
public sealed record Roster(Guid GroupId, Guid SchoolId, long MembershipVersion, Participant[] Participants);
