namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Prepared snapshots of the training evidence and the declarations made on them.</summary>
public interface ITrainingEvidenceService
{
    Task<CommandOutcome<TrainingEvidenceDto>> PrepareEvidenceAsync(
        Guid school,
        Guid enrollment,
        PrepareEvidenceCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<TrainingEvidenceDto> EvidenceAsync(Guid school, Guid snapshotId, LearningActor actor, CancellationToken ct);

    Task<CommandOutcome<ReportingDeclarationDto>> DeclareAsync(
        Guid school,
        Guid enrollment,
        DeclareReportingCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    /// <summary>Administrator-only history of manual reporting declarations for one enrollment, newest first.</summary>
    Task<ReportingDeclarationDetailDto[]> DeclarationsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ConfirmedPracticalRecordsDto> ConfirmedAsync(Guid school, Guid enrollment, CancellationToken ct);

    Task<TrainingEvidenceDto> CompletionAsync(Guid school, Guid enrollment, CancellationToken ct);
}
