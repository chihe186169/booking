using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.Shared;

public sealed class GuidIdGenerator : IIdGenerator
{
    public string NewId() => Guid.NewGuid().ToString("D");
}
