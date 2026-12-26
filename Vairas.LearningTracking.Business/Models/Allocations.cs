namespace Vairas.LearningTracking.Business.Models;

/// <summary>Current allocation basis read directly from Scheduling.</summary>
public sealed record Allocations(Guid SchoolId, long Revision, Allocation[] Items);
