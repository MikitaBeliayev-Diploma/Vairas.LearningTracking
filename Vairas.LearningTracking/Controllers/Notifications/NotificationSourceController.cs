namespace Vairas.LearningTracking.Controllers.Notifications;

[
    ApiController,
    Route("internal/v1/notifications/assessments/{assessmentId:guid}"),
    Authorize(Policy = "learning.notifications.read")
]
public sealed class NotificationSourceController(INotificationSourceService service) : ControllerBase
{
    /// <summary>Read the current notification-safe assessment state, including corrections and invalidation.</summary>
    [HttpGet(Name = "getAssessmentNotificationSource")]
    public async Task<NotificationSourceResponse> Read(Guid assessmentId, Guid schoolId, CancellationToken ct)
    {
        return (await service.ReadAsync(schoolId, assessmentId, ct)).ToResponse();
    }
}
