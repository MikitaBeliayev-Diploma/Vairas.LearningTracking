using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vairas.LearningTracking.Domain;

namespace Vairas.LearningTracking.Business;

public interface IEventSender
{
    Task SendAsync(OutboxMessage message, CancellationToken ct);
}
