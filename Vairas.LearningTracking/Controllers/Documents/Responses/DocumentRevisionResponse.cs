namespace Vairas.LearningTracking.Controllers;

/// <summary>Current owner watermark; never a release authorization.</summary>
public sealed record DocumentRevisionResponse(long DependencyRevision);
