namespace Vairas.LearningTracking.Business.Models;

/// <summary>Internal command outcome; the HTTP adapter returns Value with appropriate replay semantics.</summary>
public sealed record CommandOutcome<T>(T Value, bool Replayed);
