namespace BookingSimulator.Api.Tests.TestSupport;

/// <summary>Đồng hồ do test điều khiển để kiểm tra độ trễ đồng bộ mà không phải chờ thật.</summary>
public sealed class ManualClock : TimeProvider
{
    private DateTimeOffset now = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    public void Advance(TimeSpan by) => now += by;

    public override DateTimeOffset GetUtcNow() => now;
}
