namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Current pinned programme and local dependency revision.</summary>
public sealed record TrainingEnrollmentDto(
    Guid EnrollmentId,
    Guid SchoolId,
    Guid StudentId,
    Guid? ProgramVersionId,
    long DependencyRevision
);
