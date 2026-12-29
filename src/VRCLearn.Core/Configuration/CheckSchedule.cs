namespace VRCLearn.Core.Configuration;

public static class CheckSchedule
{
    public const string Startup = "startup";

    public const string Daily = "daily";

    public const string Weekly = "weekly";

    public const string Monthly = "monthly";

    public const string Off = "off";

    public static TimeSpan IntervalOf(string? frequency) => frequency switch
    {
        Startup => TimeSpan.Zero,
        Weekly => TimeSpan.FromDays(7),
        Monthly => TimeSpan.FromDays(30),
        Off => TimeSpan.MaxValue,
        _ => TimeSpan.FromDays(1),
    };

    public static bool IsDue(DateTimeOffset lastCheckedAt, string? frequency, DateTimeOffset now) =>
        frequency switch
        {
            Off => false,
            Startup => true,
            _ => now - lastCheckedAt >= IntervalOf(frequency),
        };
}
