namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Builds the evidence of an enrollment from the journal and compares a prepared snapshot with it.</summary>
public interface ITrainingEvidenceReader
{
    Task<(TrainingEvidenceItem[] Items, TrainingEvidenceCheck[] Checks)> BuildBasisAsync(
        CreditState c,
        Guid snapshot,
        EvidenceKind kind,
        CancellationToken ct
    );

    Task<TrainingEvidenceDto> CurrentAsync(TrainingEvidenceSnapshot snapshot, CancellationToken ct);
}
