namespace Vairas.LearningTracking.Mappings;

/// <summary>
/// Between the HTTP contract and the business layer. A part of a request body that is missing stays missing: the
/// service answers such a request as not valid.
/// </summary>
public static class NotificationMappings
{
    public static NotificationSourceResponse ToResponse(this NotificationSourceDto dto)
    {
        return new(
            dto.SchoolId,
            dto.SourceId,
            dto.Revision,
            dto.Kind,
            dto.Status,
            dto.StartsAt,
            dto.EndsAt,
            dto.EnrollmentIds,
            dto.TeacherId,
            dto.AssessedAt,
            dto.Outcome
        );
    }
}
