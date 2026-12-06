using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.Shared;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
