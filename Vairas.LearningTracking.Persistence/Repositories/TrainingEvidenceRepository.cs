namespace Vairas.LearningTracking.Persistence.Repositories;

public sealed class TrainingEvidenceRepository(LearningDbContext db) : ITrainingEvidenceRepository
{
    public Task<TrainingEvidenceSnapshot?> FindSnapshotAsync(Guid id, CancellationToken ct)
    {
        return db.OfSchool<TrainingEvidenceSnapshot>().SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<TrainingEvidenceSnapshot>> ListCompletionReportsAsync(
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TrainingEvidenceSnapshot>()
            .Where(x => x.EnrollmentId == enrollmentId && x.Kind == EvidenceKind.CompletionReport)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TrainingEvidenceItem>> ListItemsAsync(
        Guid snapshotId,
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return await db.OfSchool<TrainingEvidenceItem>()
            .Where(x => x.SnapshotId == snapshotId && x.EnrollmentId == enrollmentId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<TrainingEvidenceCheck>> ListChecksAsync(Guid snapshotId, CancellationToken ct)
    {
        return await db.OfSchool<TrainingEvidenceCheck>().Where(x => x.SnapshotId == snapshotId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReportingDeclaration>> ListDeclarationsAsync(
        IReadOnlyCollection<Guid> snapshotIds,
        CancellationToken ct
    )
    {
        return await db.OfSchool<ReportingDeclaration>()
            .Where(x => snapshotIds.Contains(x.SnapshotId))
            .ToArrayAsync(ct);
    }

    public Task<DocumentReleaseDecision?> FindReleaseDecisionAsync(Guid operationId, CancellationToken ct)
    {
        return db.OfSchool<DocumentReleaseDecision>().SingleOrDefaultAsync(x => x.Id == operationId, ct);
    }

    public Task<bool> IsPublicationAcceptedAsync(Guid snapshotId, CancellationToken ct)
    {
        return db.OfSchool<DocumentReleaseDecision>()
            .AnyAsync(
                x => x.SnapshotId == snapshotId && x.Purpose == DocumentPurposes.Publication && x.Status == "Accepted",
                ct
            );
    }

    public void Add(TrainingEvidenceSnapshot snapshot)
    {
        db.TrainingEvidenceSnapshots.Add(snapshot);
    }

    public void Add(TrainingEvidenceItem item)
    {
        db.TrainingEvidenceItems.Add(item);
    }

    public void Add(TrainingEvidenceCheck check)
    {
        db.TrainingEvidenceChecks.Add(check);
    }

    public void Add(ReportingDeclaration declaration)
    {
        db.ReportingDeclarations.Add(declaration);
    }

    public void Add(DocumentReleaseDecision decision)
    {
        db.DocumentReleaseDecisions.Add(decision);
    }
}
