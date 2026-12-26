namespace Vairas.LearningTracking.Business.Services;

public static class LearningTime
{
    /// <summary>The system clock can step back. A later fact is never recorded earlier than the fact it follows.</summary>
    public static DateTimeOffset NotBefore(DateTimeOffset now, DateTimeOffset? floor)
    {
        return floor is { } f && now < f ? f : now;
    }

    /// <summary>The calendar day in Lithuania, where the schools work and the programmes take effect.</summary>
    public static DateOnly Today(TimeProvider clock)
    {
        return DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById("Europe/Vilnius")).DateTime
        );
    }
}
