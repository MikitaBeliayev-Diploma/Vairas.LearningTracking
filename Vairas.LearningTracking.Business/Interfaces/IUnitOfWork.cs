namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>One database transaction across the repositories, always inside one school.</summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Opens a transaction that sees only the rows of the school. A writing transaction also waits for the other
    /// writers of the same school, so two commands of one school never run at the same time; a reading one sees one
    /// consistent state from start to end.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(Guid schoolId, bool write, CancellationToken ct);

    /// <summary>Sends the pending changes to the database inside the open transaction, so that later reads see them.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
