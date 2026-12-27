namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The versions of a training programme: the draft with its curriculum and the way to publication and withdrawal.</summary>
public interface IProgramVersionService
{
    Task<CommandOutcome<ProgramVersionDto>> SaveVersionAsync(
        Guid program,
        Guid? versionId,
        SaveProgramVersionCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<CommandOutcome<ProgramVersionDto>> LifecycleAsync(
        Guid school,
        Guid version,
        string action,
        ChangeProgramVersionStatusCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
