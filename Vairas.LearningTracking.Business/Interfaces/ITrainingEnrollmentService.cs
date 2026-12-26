namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>The start of a learner on a programme version, and what that version asks of the enrollment.</summary>
public interface ITrainingEnrollmentService
{
    /// <summary>The topics of the programme an enrollment follows, for whoever may act on that enrollment (the instructor records them).</summary>
    Task<TopicInput[]> EnrollmentTopicsAsync(Guid school, Guid enrollment, LearningActor actor, CancellationToken ct);

    Task<DefinitionInput[]> EnrollmentDefinitionsAsync(
        Guid school,
        Guid enrollment,
        LearningActor actor,
        CancellationToken ct
    );

    Task<CommandResult<TrainingEnrollmentResponse>> StartAsync(
        StartTrainingRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    );
}
