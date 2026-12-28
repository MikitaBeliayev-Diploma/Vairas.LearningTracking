namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the reconciliation worker goes through. It reads the rows of every school, so it works outside a unit of work.</summary>
public interface IReconciliationQueueRepository
{
    /// <summary>The next lesson sources after the given one, in the order of school and lesson.</summary>
    Task<LessonSourceReference[]> ListLessonSourcesAfterAsync(
        LessonSourceReference last,
        int take,
        CancellationToken ct
    );

    /// <summary>The next enrollments after the given one, in the order of school and enrollment.</summary>
    Task<EnrollmentReference[]> ListEnrollmentsAfterAsync(EnrollmentReference last, int take, CancellationToken ct);
}
