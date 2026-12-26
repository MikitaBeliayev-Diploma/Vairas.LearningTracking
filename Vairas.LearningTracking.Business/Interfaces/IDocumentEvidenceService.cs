namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the document service asks for: the evidence behind a document and the decision to release it.</summary>
public interface IDocumentEvidenceService
{
    Task<DocumentEvidencePayload> DocumentEvidenceAsync(
        Guid school,
        Guid enrollment,
        Guid snapshotId,
        Guid actor,
        CancellationToken ct
    );

    Task<DocumentReleaseResponse> DecideDocumentAsync(
        Guid operation,
        DocumentReleaseRequest request,
        CancellationToken ct
    );

    Task<DocumentReleaseResponse?> DocumentDecisionAsync(Guid school, Guid operation, Guid actor, CancellationToken ct);

    Task<long> DocumentRevisionAsync(Guid school, Guid enrollment, CancellationToken ct);
}
