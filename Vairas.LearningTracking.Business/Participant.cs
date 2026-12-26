using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.LearningTracking.Business;

/// <summary>One authoritative as-of roster participant.</summary>
public sealed record Participant(Guid EnrollmentId, Guid StudentId);
