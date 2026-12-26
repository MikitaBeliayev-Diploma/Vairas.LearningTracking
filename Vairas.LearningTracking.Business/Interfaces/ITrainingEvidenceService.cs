namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Prepared snapshots of the training evidence and the declarations made on them.</summary>
public interface ITrainingEvidenceService
{
    Task<CommandResult<EvidenceResponse>> PrepareEvidenceAsync(
        Guid school,
        Guid enrollment,
        PrepareEvidenceRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    Task<EvidenceResponse> EvidenceAsync(Guid school, Guid snapshotId, LearningActor actor, CancellationToken ct);

    Task<CommandResult<ReportingDeclarationResponse>> DeclareAsync(
        Guid school,
        Guid enrollment,
        ReportingDeclarationRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );

    /// <summary>Administrator-only history of manual reporting declarations for one enrollment, newest first.</summary>
    Task<ReportingDeclarationDetail[]> DeclarationsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    );

    Task<ConfirmedPracticalRecordsResponse> ConfirmedAsync(Guid school, Guid enrollment, CancellationToken ct);

    Task<EvidenceResponse> CompletionAsync(Guid school, Guid enrollment, CancellationToken ct);
}
