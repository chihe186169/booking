using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;

namespace BookingSimulator.Api.Tests.Integration;

/// <summary>Nhật ký sự kiện hai chiều của Simulator. Giao nhận với HotelOps thật không được chứng minh ở đây.</summary>
public class OutboundDeliveryTests
{
    [Fact]
    public async Task Local_booking_actions_keep_outbound_events_unsent()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        world.AddRoom("101");

        await world.ReserveAsync("101");

        var evt = Assert.Single(world.Events.Events);
        Assert.Equal(DeliveryStatus.PENDING, evt.Status);
        Assert.Equal(0, evt.Attempts);
    }

    [Fact]
    public async Task Integration_data_lists_both_directions_and_filters()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101");
        world.AddRoom("102", RoomStatus.DIRTY);
        var outboundId = (await world.ReserveAsync("101")).OutboundEventId;
        world.Events.Events.Single().RecordAttempt(false, "HTTP 503", TestWorld.Now);
        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("in-1", "102", RoomStatus.CLEANING, 1));

        var all = await world.IntegrationData.ListAsync(new(null, null));
        var failed = await world.IntegrationData.ListAsync(new(null, DeliveryStatus.FAILED));
        var inbound = await world.IntegrationData.ListAsync(new(EventDirection.INBOUND, null));

        Assert.Equal(2, all.Count);
        Assert.Equal(outboundId, Assert.Single(failed).EventId);
        Assert.Equal("in-1", Assert.Single(inbound).EventId);
        Assert.Equal("in-1", (await world.IntegrationData.GetAsync("in-1", null)).EventId);
        Assert.Equal(ErrorCodes.ValidationError,
            await TestWorld.ErrorCodeOf(() => world.IntegrationData.GetAsync("unknown", null)));
    }
}
