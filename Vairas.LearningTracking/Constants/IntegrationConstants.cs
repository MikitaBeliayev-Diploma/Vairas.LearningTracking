namespace Vairas.LearningTracking.Constants;

/// <summary>
/// Outgoing calls and messages: the HTTP client the calls share, the routes that are called and the fixed values
/// sent or expected. A route whose name ends with <c>Format</c> has placeholders and is filled in with
/// <c>string.Format</c>.
/// </summary>
public static class IntegrationConstants
{
    /// <summary>The name does not change: the tests of several repositories put their own handler under it.</summary>
    public const string DependenciesClientName = "dependencies";

    public static readonly TimeSpan DependencyTimeout = TimeSpan.FromSeconds(5);

    /// <summary>For how long, in seconds, a checked session is trusted; never longer than the session itself.</summary>
    public const int ActorTrustSeconds = 30;

    // Authentication
    public const string TokenPath = "connect/token";
    public const string SessionValidationPath = "internal/v1/sessions/validate";

    // User Management
    public const string SelfProfilePath = "api/v1/users/me";
    public const string AssistantActorPath = "internal/v1/profiles/assistant-actor";
    public const string UserStatusPathFormat = "internal/v1/users/{0:D}/status";
    public const string ActiveUserStatus = "Active";

    // School Management
    public const string LearningAuthorityPath = "internal/v1/learning/authority";
    public const string PlanningResourcesPath = "internal/v1/learning/planning-resources";
    public const string GroupParticipantsPathFormat =
        "internal/v1/groups/{0:D}/participants?schoolId={1:D}&membershipRevision={2}&from={3}&to={4}";

    // Scheduling
    public const string TrainingSourcePathFormat = "internal/v1/lessons/{0:D}/training-source?schoolId={1:D}";
    public const string AllocationsPath = "internal/v1/learning/allocations";
    public const string AssessmentAppointmentPathFormat =
        "internal/v1/learning/assessment-appointments/{0:D}?schoolId={1:D}";

    // Service Bus: how a message that cannot be processed is set aside
    public const string EventRejectedReason = "LearningProcessingFailed";
    public const string EventRejectedDescription =
        "Investigate metadata and restore the authoritative provider before redrive.";
}
