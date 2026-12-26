using Vairas.LearningTracking.Domain;

namespace Vairas.LearningTracking.Business;

/// <summary>
/// Derived current progress. Percent is null when the configured total is not applicable.
/// ProgramVersionId and ProgramVersion name the requirement version the figures were calculated against (AC-034, AC-056, AC-059).
/// </summary>
public sealed record ProgressResponse(
    Guid EnrollmentId,
    int TheoryMinutes,
    int PracticalMinutes,
    decimal? Percent,
    string[] OutstandingRequirements,
    int PendingRecordCount,
    int DisputedRecordCount,
    int? TheoryDeficitMinutes,
    int? PracticalDeficitMinutes,
    long DependencyRevision,
    bool SourcesVerified,
    string State = "Assigned",
    Guid? ProgramVersionId = null,
    int? ProgramVersion = null
);
