namespace Vairas.LearningTracking.Business.Services;

/// <summary>The checks every command makes on what it was given before it reads anything.</summary>
public static class InputRules
{
    public static void RequireId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }
    }

    public static void RequireText(string? value, int max = 1000)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }
    }
}
