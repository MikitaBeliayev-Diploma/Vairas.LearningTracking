namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Teacher-reviewed theory record and its exact full roster.</summary>
public sealed record TheoryRecordDto(
    Guid RecordId,
    long Revision,
    int FactVersion,
    string Status,
    TheoryFactsDto Facts,
    Guid? ConfirmedBy,
    DateTimeOffset? ConfirmedAt,
    bool SourceCurrent = false
);
