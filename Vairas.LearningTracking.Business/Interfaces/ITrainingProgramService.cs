namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Training programmes, their versions, and the start of a learner on a programme version.</summary>
public interface ITrainingProgramService
{
    Task<CommandOutcome<ProgramDto>> CreateProgramAsync(
        CreateProgramCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ProgramDto[]> ProgramsAsync(Guid school, LearningActor actor, CancellationToken ct);

    Task<ProgramVersionDto[]> ProgramVersionsAsync(
        Guid school,
        Guid program,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ProgramVersionDto> VersionAsync(Guid school, Guid version, LearningActor actor, CancellationToken ct);
}
