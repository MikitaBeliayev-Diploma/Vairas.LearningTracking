namespace Vairas.LearningTracking.Business.Constants;

/// <summary>
/// Why a lesson source changed its state. The text is stored in the source state, in the audit trail and in the
/// invalidation reason of the approvals the change withdrew.
/// </summary>
public static class SourceChangeReasons
{
    public const string RevisionConflict = "SOURCE_REVISION_CONFLICT";
    public const string SchedulingSourceChanged = "SCHEDULING_SOURCE_CHANGED";
    public const string Unavailable = "SOURCE_UNAVAILABLE";

    /// <summary>Scheduling answered that it no longer has the lesson.</summary>
    public const string Missing = "SOURCE_MISSING";
}
