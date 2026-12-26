namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Current practical fact version with independent aggregate revision and response state.</summary>
public sealed record PracticalRecordDto(
    Guid RecordId,
    Guid EnrollmentId,
    long Revision,
    int FactVersion,
    string Status,
    PracticalFactsDto Facts,
    ParticipantResponseDto[] Responses,
    bool CreditEligible = false
);
