using StudentFeeLedger.Application.Interfaces.Infrastructure;

namespace StudentFeeLedger.Infrastructure.Time;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
