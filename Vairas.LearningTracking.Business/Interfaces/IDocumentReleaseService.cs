namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The decision whether a document built from prepared evidence may be released.</summary>
public interface IDocumentReleaseService
{
    Task<DocumentReleaseDto> DecideDocumentAsync(
        Guid operation,
        DecideDocumentReleaseCommand command,
        CancellationToken ct
    );

    Task<DocumentReleaseDto?> DocumentDecisionAsync(Guid school, Guid operation, Guid actor, CancellationToken ct);
}
