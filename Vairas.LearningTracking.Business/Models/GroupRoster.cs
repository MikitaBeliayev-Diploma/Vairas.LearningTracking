namespace Vairas.LearningTracking.Business.Models;

/// <summary>Exact historical roster, not the current group roster substituted for it.</summary>
public sealed record GroupRoster(Guid GroupId, Guid SchoolId, long MembershipVersion, RosterParticipant[] Participants);
