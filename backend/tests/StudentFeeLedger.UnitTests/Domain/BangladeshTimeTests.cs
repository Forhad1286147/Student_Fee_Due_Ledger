using Shouldly;
using StudentFeeLedger.Domain.Common;

namespace StudentFeeLedger.UnitTests.Domain;

public class BangladeshTimeTests
{
    [Fact]
    public void ToDhakaDate_AtUtcBoundary_ShouldConvertToUtcPlus6()
    {
        var beforeMidnightDhaka = new DateTimeOffset(2026, 12, 10, 17, 59, 59, TimeSpan.Zero);
        var exactMidnightDhaka = new DateTimeOffset(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);

        BangladeshTime.ToDhakaDate(beforeMidnightDhaka).ShouldBe(new DateOnly(2026, 12, 10));
        BangladeshTime.ToDhakaDate(exactMidnightDhaka).ShouldBe(new DateOnly(2026, 12, 11));
    }

    [Fact]
    public void GetUtcRangeForDhakaDate_ShouldSpanExact24HoursFromUtcMinus6Hours()
    {
        var dhakaDate = new DateOnly(2026, 12, 11);

        var (startUtc, endUtc) = BangladeshTime.GetUtcRangeForDhakaDate(dhakaDate);

        startUtc.ShouldBe(new DateTimeOffset(2026, 12, 10, 18, 0, 0, TimeSpan.Zero));
        endUtc.ShouldBe(new DateTimeOffset(2026, 12, 11, 18, 0, 0, TimeSpan.Zero));
    }
}
