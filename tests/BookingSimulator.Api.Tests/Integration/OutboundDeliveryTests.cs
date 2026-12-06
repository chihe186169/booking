using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.Tests.Integration;

/// <summary>
/// Giao nhận outbound qua cổng HotelOps viết tay. Các test này chỉ kiểm tra cách Simulator ghi nhận
/// kết quả; việc HotelOps thật nhận và xác nhận sự kiện chưa được chứng minh ở đây.
/// </summary>
public class OutboundDeliveryTests
{
    [Fact]
    public async Task Standalone_mode_never_calls_hotelops_and_keeps_event_pending()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101");

        var outcome = await world.Deliver.DeliverAsync(reservation.OutboundEventId);

        Assert.Equal(DeliveryStatus.PENDING, outcome.Status);
        Assert.Empty(world.HotelOps.Calls);
        Assert.Equal(0, world.Events.Events.Single().Attempts);
    }

    [Fact]
    public async Task Integrated_delivery_sends_stored_payload_with_same_event_id()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101");
        world.HotelOps.Responses.Enqueue(new HotelOpsDeliveryResult(true, null));

        var outcome = await world.Deliver.DeliverAsync(reservation.OutboundEventId);

        var call = Assert.Single(world.HotelOps.Calls);
        var evt = world.Events.Events.Single();
        Assert.Equal(evt.EventId, call.EventId);
        Assert.Equal(evt.Payload, call.Payload);
        Assert.Equal(DeliveryStatus.ACKNOWLEDGED, outcome.Status);
        Assert.Null(evt.LastError);
        Assert.Equal(1, evt.Attempts);
    }

    [Fact]
    public async Task Failed_delivery_is_recorded_without_rolling_back_the_booking()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101");
        var code = await world.InHouseAsync("101");
        var checkOut = await world.CheckOut.ExecuteAsync(code);
        world.HotelOps.Responses.Enqueue(new HotelOpsDeliveryResult(false, "HTTP 503"));

        var outcome = await world.Deliver.DeliverAsync(checkOut.OutboundEventId!);

        Assert.Equal(DeliveryStatus.FAILED, outcome.Status);
        Assert.Equal("HTTP 503", outcome.Error);
        Assert.Equal(BookingStatus.CHECKED_OUT, world.BookingOf(code).Status);
        Assert.Equal(RoomStatus.DIRTY, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Retry_resends_failed_event_with_same_event_id_until_acknowledged()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101");
        var eventId = (await world.ReserveAsync("101")).OutboundEventId;
        world.HotelOps.Responses.Enqueue(new HotelOpsDeliveryResult(false, "timeout"));
        world.HotelOps.Responses.Enqueue(new HotelOpsDeliveryResult(false, "HTTP 500"));
        world.HotelOps.Responses.Enqueue(new HotelOpsDeliveryResult(true, null));
        await world.Deliver.DeliverAsync(eventId);

        var second = await world.Retry.ExecuteAsync(eventId);
        var third = await world.Retry.ExecuteAsync(eventId);

        Assert.Equal(DeliveryStatus.FAILED, second.Status);
        Assert.Equal("HTTP 500", second.Error);
        Assert.Equal(DeliveryStatus.ACKNOWLEDGED, third.Status);
        Assert.All(world.HotelOps.Calls, call => Assert.Equal(eventId, call.EventId));
        Assert.Equal(3, world.Events.Events.Single().Attempts);
        Assert.Single(world.Events.Events);
    }

    [Fact]
    public async Task Retry_is_rejected_for_events_that_are_not_failed()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101");
        var pending = (await world.ReserveAsync("101")).OutboundEventId;

        Assert.Equal(ErrorCodes.DeliveryStateInvalid,
            await TestWorld.ErrorCodeOf(() => world.Retry.ExecuteAsync(pending)));

        world.HotelOps.Responses.Enqueue(new HotelOpsDeliveryResult(true, null));
        await world.Deliver.DeliverAsync(pending);
        Assert.Equal(ErrorCodes.DeliveryStateInvalid,
            await TestWorld.ErrorCodeOf(() => world.Retry.ExecuteAsync(pending)));

        Assert.Equal(ErrorCodes.ValidationError,
            await TestWorld.ErrorCodeOf(() => world.Retry.ExecuteAsync("missing-event")));
        Assert.Single(world.HotelOps.Calls);
    }

    [Fact]
    public async Task Retry_is_rejected_in_standalone_mode()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101");
        var eventId = (await world.ReserveAsync("101")).OutboundEventId;
        await world.Deliver.DeliverAsync(eventId); // không có phản hồi → FAILED
        world.UseMode(IntegrationMode.STANDALONE);

        var code = await TestWorld.ErrorCodeOf(() => world.Retry.ExecuteAsync(eventId));

        Assert.Equal(ErrorCodes.DeliveryStateInvalid, code);
        Assert.Single(world.HotelOps.Calls);
        Assert.Equal(DeliveryStatus.FAILED, world.Events.Events.Single().Status);
    }

    [Fact]
    public async Task Integration_data_lists_both_directions_and_filters()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101");
        world.AddRoom("102", RoomStatus.DIRTY);
        var outboundId = (await world.ReserveAsync("101")).OutboundEventId;
        await world.Deliver.DeliverAsync(outboundId); // FAILED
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

    /// <summary>AC [IN]: cần HotelOps chạy thật; fake không được dùng làm bằng chứng.</summary>
    [Fact(Skip = "BLOCKED: HotelOps endpoint chưa tồn tại; ACKNOWLEDGED từ HotelOps thật chưa kiểm chứng.")]
    public void Real_hotelops_acknowledges_outbound_event()
    {
    }
}
