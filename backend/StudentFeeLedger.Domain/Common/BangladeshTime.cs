namespace StudentFeeLedger.Domain.Common;

/// <summary>
/// Helpers for Asia/Dhaka (UTC+6) calendar date boundaries regardless of server timezone.
/// </summary>
public static class BangladeshTime
{
    public static readonly TimeSpan DhakaOffset = TimeSpan.FromHours(6);

    public static DateOnly ToDhakaDate(DateTimeOffset timestamp)
    {
        return DateOnly.FromDateTime(timestamp.ToOffset(DhakaOffset).DateTime);
    }

    public static DateTimeOffset ToDhakaDateTime(DateTimeOffset timestamp)
    {
        return timestamp.ToOffset(DhakaOffset);
    }

    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtc) GetUtcRangeForDhakaDate(DateOnly dhakaDate)
    {
        var dhakaMidnight = new DateTimeOffset(dhakaDate.ToDateTime(TimeOnly.MinValue), DhakaOffset);
        var startUtc = dhakaMidnight.ToUniversalTime();
        var endUtc = startUtc.AddDays(1);
        return (startUtc, endUtc);
    }
}
