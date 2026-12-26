namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The versions of a training programme: the draft with its curriculum and the way to publication and withdrawal.</summary>
public interface IProgramVersionService
{
    Task<CommandResult<ProgramVersionResponse>> SaveVersionAsync(
        Guid program,
        Guid? versionId,
        ProgramVersionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<CommandResult<ProgramVersionResponse>> LifecycleAsync(
        Guid school,
        Guid version,
        string action,
        RevisionRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
