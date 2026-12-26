namespace Vairas.LearningTracking.Configuration.Options;

public sealed class ChecklistOptionsValidator(IHostEnvironment environment) : IValidateOptions<ChecklistOptions>
{
    public ValidateOptionsResult Validate(string? name, ChecklistOptions options)
    {
        return
            !environment.IsEnvironment(ConfigurationConstants.TestingEnvironment)
            && !environment.IsDevelopment()
            && options.SyntheticMode
            ? ValidateOptionsResult.Fail("Synthetic policy mode is restricted to development and tests.")
            : ValidateOptionsResult.Success;
    }
}
