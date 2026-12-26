namespace Vairas.LearningTracking.Business.Interfaces;

/// <summary>What the notification service may know about an assessment: that it happened and how it ended.</summary>
public interface INotificationSourceService
{
    Task<NotificationSourceResponse> ReadAsync(Guid school, Guid assessment, CancellationToken ct);
}
