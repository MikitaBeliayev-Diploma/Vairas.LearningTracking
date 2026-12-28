namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>
/// A prepared snapshot of the training evidence with its items and checks, the declarations made on it and the
/// decisions about documents built from it.
/// </summary>
public interface ITrainingEvidenceRepository
{
    Task<TrainingEvidenceSnapshot?> FindSnapshotAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TrainingEvidenceSnapshot>> ListCompletionReportsAsync(Guid enrollmentId, CancellationToken ct);
    Task<IReadOnlyList<TrainingEvidenceItem>> ListItemsAsync(Guid snapshotId, Guid enrollmentId, CancellationToken ct);
    Task<IReadOnlyList<TrainingEvidenceCheck>> ListChecksAsync(Guid snapshotId, CancellationToken ct);
    Task<IReadOnlyList<ReportingDeclaration>> ListDeclarationsAsync(
        IReadOnlyCollection<Guid> snapshotIds,
        CancellationToken ct
    );
    Task<DocumentReleaseDecision?> FindReleaseDecisionAsync(Guid operationId, CancellationToken ct);

    /// <summary>
    /// Whether a document rendered from the snapshot was accepted for publication. Document Management asks for that
    /// only after an administrator reviewed the document.
    /// </summary>
    Task<bool> IsPublicationAcceptedAsync(Guid snapshotId, CancellationToken ct);
    void Add(TrainingEvidenceSnapshot snapshot);
    void Add(TrainingEvidenceItem item);
    void Add(TrainingEvidenceCheck check);
    void Add(ReportingDeclaration declaration);
    void Add(DocumentReleaseDecision decision);
}
