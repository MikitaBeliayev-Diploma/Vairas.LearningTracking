namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The decision whether a document built from prepared evidence may be released.</summary>
public interface IDocumentReleaseService
{
    Task<DocumentReleaseResponse> DecideDocumentAsync(
        Guid operation,
        DocumentReleaseRequest request,
        CancellationToken ct
    );

    Task<DocumentReleaseResponse?> DocumentDecisionAsync(Guid school, Guid operation, Guid actor, CancellationToken ct);
}
