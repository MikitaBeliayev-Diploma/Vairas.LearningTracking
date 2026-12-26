namespace Vairas.LearningTracking.Domain.Exceptions;

public sealed class RuleViolation(string code) : Exception(code)
{
    public string Code { get; } = code;
}
