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

    Task<CommandResult<ProgramVersionResponse>> SaveVersionAsync(
        Guid program,
        Guid? versionId,
        ProgramVersionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    /// <summary>The topics of the programme an enrollment follows, for whoever may act on that enrollment (the instructor records them).</summary>
    Task<TopicInput[]> EnrollmentTopicsAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);

    Task<DefinitionInput[]> EnrollmentDefinitionsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ProgramVersionResponse> VersionAsync(Guid school, Guid version, LearningActor actor, CancellationToken ct);

    Task<CommandResult<ProgramVersionResponse>> LifecycleAsync(
        Guid school,
        Guid version,
        string action,
        RevisionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<CommandResult<TrainingEnrollmentResponse>> StartAsync(
        StartTrainingRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
