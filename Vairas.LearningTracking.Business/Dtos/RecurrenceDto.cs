namespace Vairas.LearningTracking.Business.Dtos;

/// <summary>Scheduling-owned recurrence request retained only for wire compatibility.</summary>
public sealed record RecurrenceDto(
    string Frequency,
    int Interval,
    int[] Weekdays,
    TimeOnly LocalStartTime,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    int? OccurrenceCount,
    Guid DemandId
);
