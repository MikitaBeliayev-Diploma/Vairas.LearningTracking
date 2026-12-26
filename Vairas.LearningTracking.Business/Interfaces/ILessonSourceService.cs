namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Keeps the stored facts of a lesson equal to what the scheduling service reports, and withdraws what relied on facts that changed.</summary>
public interface ILessonSourceService
{
    Task<LessonSourceSnapshot> ReconcileAsync(
        Guid school,
        Guid lesson,
        TrainingSource incoming,
        LearningActor actor,
        CancellationToken ct,
        Guid? eventId = null,
        IntegrationMessage? message = null
    );

    Task<LessonSourceSnapshot> FetchAsync(Guid school, Guid lesson, LearningActor actor, CancellationToken ct);

    Task<LessonSourceSnapshotResult> VerifySourceAsync(
        Guid school,
        Guid lesson,
        LearningActor actor,
        CancellationToken ct
    );

    Task<LessonSourceSnapshot> RequireCurrentAsync(Guid id, Guid lesson, CancellationToken ct);

    Task<bool> RefreshAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);

    Task RevalidateApproversAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);
}
