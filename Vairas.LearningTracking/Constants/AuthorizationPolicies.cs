namespace Vairas.LearningTracking.Constants;

/// <summary>Names of the authorization policies. A policy of an internal route has the name of the scope it requires.</summary>
public static class AuthorizationPolicies
{
    /// <summary>A person signed in to Vairas; what they may do is decided by the service for each operation.</summary>
    public const string LearningEntry = "LearningEntry";

    public const string PlanningRead = "learning.planning.read";
    public const string ReadinessRead = "learning.readiness.read";
    public const string ProgrammesRead = "learning.programmes.read";
    public const string EvidenceRead = "learning.evidence.read";
    public const string NotificationsRead = "learning.notifications.read";
    public const string DocumentsRead = "learning.documents.read";
    public const string DocumentsDecide = "learning.documents.decide";
}
