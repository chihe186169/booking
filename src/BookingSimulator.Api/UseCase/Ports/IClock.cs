namespace BookingSimulator.Api.UseCase.Ports;

public interface IClock
{
    DateTime UtcNow { get; }
}
