namespace Vairas.LearningTracking.Persistence;

public sealed class UnitOfWork(LearningDbContext db) : IUnitOfWork
{
    /// <summary>
    /// The statements below have no equivalent in EF Core, so they stay raw SQL. All of them last until the
    /// transaction ends.
    /// </summary>
    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(Guid schoolId, bool write, CancellationToken ct)
    {
        if (schoolId == Guid.Empty)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        // A writer reads what was committed before it got the lock of the school. A reader sees one state throughout.
        var transaction = await db.Database.BeginTransactionAsync(
            write ? IsolationLevel.ReadCommitted : IsolationLevel.RepeatableRead,
            ct
        );
        try
        {
            db.SchoolId = schoolId;
            db.ChangeTracker.QueryTrackingBehavior = write
                ? QueryTrackingBehavior.TrackAll
                : QueryTrackingBehavior.NoTracking;
            // Row-level security shows only the rows of this school; without the setting no row is visible.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT set_config('vairas.school_id',{schoolId.ToString("D")},true)",
                ct
            );
            // A statement waits for a lock a few seconds at most instead of hanging. The foreign keys are checked
            // at commit, so the rows of one change can be saved in any order.
            await db.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout='3s'; SET CONSTRAINTS ALL DEFERRED", ct);
            if (write)
            {
                // The lock serializes the commands of a school, also when there is no row to lock yet.
                var key = BinaryPrimitives.ReadInt64LittleEndian(schoolId.ToByteArray());
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", ct);
            }

            return new UnitOfWorkTransaction(this, db, transaction);
        }
        catch
        {
            await transaction.DisposeAsync();
            db.SchoolId = Guid.Empty;
            throw;
        }
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        // A row of another school is refused before the database is asked.
        if (
            db
                .ChangeTracker.Entries<ISchoolRow>()
                .Any(x => x.State == EntityState.Added && x.Entity.SchoolId != db.SchoolId)
        )
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        return db.SaveChangesAsync(ct);
    }
}
