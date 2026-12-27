namespace Vairas.LearningTracking.Workers;

/// <summary>
/// Compares what the service retains with its owners again and again: the lesson sources verified longest ago, and
/// every enrollment in turn. An event that was lost is caught up with here.
/// </summary>
public sealed class ReconciliationWorker(
    IServiceScopeFactory scopes,
    IOptions<ReconciliationOptions> optionsSettings,
    ILogger<ReconciliationWorker> logger
) : BackgroundService
{
    private const int LargestBatch = 500;
    private const int ShortestIntervalSeconds = 5;
    private const int LongestIntervalSeconds = 3600;
    private static readonly TimeSpan PauseAfterFailure = TimeSpan.FromSeconds(10);
    private static readonly EnrollmentReference Beginning = new(Guid.Empty, Guid.Empty);

    private readonly ReconciliationOptions options = optionsSettings.Value;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!options.Enabled)
        {
            return;
        }

        var last = Beginning;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                last = await ReconcileBatchAsync(last, ct);
                await Task.Delay(
                    TimeSpan.FromSeconds(
                        Math.Clamp(options.IntervalSeconds, ShortestIntervalSeconds, LongestIntervalSeconds)
                    ),
                    ct
                );
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception e)
            {
                logger.LogError(e, "Reconciliation queue failed");
                await Task.Delay(PauseAfterFailure, ct);
            }
        }
    }

    /// <summary>Returns the enrollment to continue after; the beginning again once the last enrollment was reached.</summary>
    private async Task<EnrollmentReference> ReconcileBatchAsync(EnrollmentReference last, CancellationToken ct)
    {
        var take = Math.Clamp(options.BatchSize, 1, LargestBatch);
        LessonSourceReference[] sources;
        EnrollmentReference[] enrollments;
        using (var scope = scopes.CreateScope())
        {
            var queue = scope.ServiceProvider.GetRequiredService<IReconciliationQueueRepository>();
            sources = await queue.ListLessonSourcesAsync(take, ct);
            enrollments = await queue.ListEnrollmentsAfterAsync(last, take, ct);
        }

        foreach (var source in sources)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope
                    .ServiceProvider.GetRequiredService<IIntegrationEventService>()
                    .ReconcileLessonAsync(source.SchoolId, source.LessonId, ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(e, "Source reconciliation failed");
            }
        }

        foreach (var enrollment in enrollments)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope
                    .ServiceProvider.GetRequiredService<IIntegrationEventService>()
                    .ReconcileEnrollmentAsync(enrollment.SchoolId, enrollment.EnrollmentId, ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(e, "Enrollment reconciliation failed");
            }

            last = enrollment;
        }

        return enrollments.Length == 0 ? Beginning : last;
    }
}
