namespace Vairas.LearningTracking.Persistence.DataAccess;

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<LearningDbContext>
{
    public LearningDbContext CreateDbContext(string[] args)
    {
        return new(
            new DbContextOptionsBuilder<LearningDbContext>()
                .UseNpgsql(
                    Environment.GetEnvironmentVariable("VAIRAS_MIGRATION_CONNECTION")
                        ?? "Host=localhost;Database=vairas_learning_tracking;Username=v_learning_tracking_migration"
                )
                .Options
        );
    }
}
