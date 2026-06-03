using Serilog.Core;
using Serilog.Events;

namespace EngineeringDigest.Infrastructure.Operations;

public static class OperationalLoggingLevelSwitch
{
    public static LoggingLevelSwitch Switch { get; } = new(LogEventLevel.Information);
}
