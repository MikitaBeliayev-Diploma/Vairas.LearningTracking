namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>A practical record of the journal with its versions, topics and the answers of both participants.</summary>
public interface IPracticalRecordRepository
{
    Task<PracticalTrainingRecord?> FindAsync(Guid id, CancellationToken ct);
    Task<PracticalTrainingRecord?> FindByLessonAsync(Guid lessonId, Guid enrollmentId, CancellationToken ct);
    Task<IReadOnlyList<PracticalTrainingRecord>> ListByEnrollmentAsync(Guid enrollmentId, CancellationToken ct);
    Task<PracticalRecordVersion?> FindVersionAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PracticalRecordVersion>> ListVersionsAsync(
        IReadOnlyCollection<Guid> recordIds,
        CancellationToken ct
    );
    Task<IReadOnlyList<PracticalRecordResponse>> ListResponsesAsync(Guid recordId, CancellationToken ct);
    Task<IReadOnlyList<PracticalRecordResponse>> ListResponsesOfRecordsAsync(
        IReadOnlyCollection<Guid> recordIds,
        CancellationToken ct
    );
    Task<IReadOnlyList<PracticalRecordResponse>> ListResponsesOfVersionAsync(
        Guid recordVersionId,
        CancellationToken ct
    );
    Task<IReadOnlyList<PracticalRecordTopic>> ListTopicsAsync(Guid recordVersionId, CancellationToken ct);
    void Add(PracticalTrainingRecord record);
    void Add(PracticalRecordVersion version);
    void Add(PracticalRecordTopic topic);
    void Add(PracticalRecordResponse response);
}
