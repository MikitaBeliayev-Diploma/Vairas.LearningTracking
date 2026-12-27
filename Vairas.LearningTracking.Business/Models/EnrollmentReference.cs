namespace Vairas.LearningTracking.Business.Models;

/// <summary>An enrollment whose authority is due to be compared with School Management again.</summary>
public sealed record EnrollmentReference(Guid SchoolId, Guid EnrollmentId);
