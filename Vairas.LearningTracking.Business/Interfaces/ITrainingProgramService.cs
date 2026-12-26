namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Training programmes, their versions, and the start of a learner on a programme version.</summary>
public interface ITrainingProgramService
{
    Task<CommandResult<ProgramResponse>> CreateProgramAsync(
        CreateProgramRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ProgramResponse[]> ProgramsAsync(Guid school, LearningActor actor, CancellationToken ct);

    Task<ProgramVersionResponse[]> ProgramVersionsAsync(
        Guid school,
        Guid program,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ProgramVersionResponse> VersionAsync(Guid school, Guid version, LearningActor actor, CancellationToken ct);
}
