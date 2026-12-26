namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Programme version and complete curriculum for review and publication.</summary>
public sealed record ProgramVersionDto(
    Guid ProgramVersionId,
    Guid ProgramId,
    Guid SchoolId,
    int Version,
    ProgramStatus Status,
    long Revision,
    SaveProgramVersionCommand Curriculum
);
