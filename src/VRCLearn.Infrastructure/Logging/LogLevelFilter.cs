using Microsoft.Extensions.Logging;

namespace VRCLearn.Infrastructure.Logging;

public sealed class LogLevelFilter
{
    public LogLevel Minimum { get; set; } = LogLevel.Information;

    public static bool IsSupported(string? level) => TryParse(level, out _);

    public void Apply(string? level) =>
        Minimum = TryParse(level, out var parsed) ? parsed : LogLevel.Information;

    private static bool TryParse(string? level, out LogLevel parsed) =>
        Enum.TryParse(level, ignoreCase: true, out parsed)
        && parsed is LogLevel.Information or LogLevel.Warning or LogLevel.Error;
}
