namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>Admits an actor: the admission must not have expired, and the school service must vouch for the actor in the school and the enrollment.</summary>
public interface ILearningAdmission
{
    Task<LearningAuthority> AuthorizeDocumentAsync(
        Guid school,
        Guid enrollment,
        Guid actor,
        CancellationToken ct,
        bool admin = true,
        Guid? teacher = null
    );

    void Admit(LearningActor actor);

    Task<LearningAuthority> AuthorizeAsync(
        Guid school,
        LearningActor actor,
        Guid? enrollment,
        CancellationToken ct,
        Guid? teacher = null,
        Guid? group = null,
        bool instructsLesson = false
    );

    Task<LearningAuthority> AuthorizeInternalAsync(Guid school, Guid enrollment, CancellationToken ct);
}
