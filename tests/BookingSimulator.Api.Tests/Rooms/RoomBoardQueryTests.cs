using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Tests.Fakes;
using BookingSimulator.Api.UseCase.Rooms;

namespace BookingSimulator.Api.Tests.Rooms;

public class RoomBoardQueryTests
{
    private static readonly RoomBoardFilter NoFilter = new(null, null, null, null, null);

    [Fact]
    public async Task Lists_all_rooms_with_status_readiness_and_turnover()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102", RoomStatus.DIRTY);
        world.AddRoom("103", blocked: true);

        var result = await world.Board.ExecuteAsync(NoFilter);

        Assert.Equal(3, result.TotalRooms);
        Assert.Equal(["101", "102", "103"], result.Items.Select(item => item.RoomCode));
        Assert.True(result.Items[0].IsReadyForGuest);
        Assert.False(result.Items[1].IsReadyForGuest);
        Assert.False(result.Items[2].IsReadyForGuest);
        Assert.All(result.Items, item => Assert.Equal(1, item.TurnoverNo));
    }

    [Fact]
    public async Task Filters_by_partial_code_floor_type_and_status()
    {
        var world = new TestWorld();
        world.AddRoom("101", floor: 1, type: "STD");
        world.AddRoom("201", floor: 2, type: "DLX", status: RoomStatus.DIRTY);
        world.AddRoom("202", floor: 2, type: "DLX");

        var byCode = await world.Board.ExecuteAsync(NoFilter with { SearchText = "20" });
        var byFloorAndType = await world.Board.ExecuteAsync(NoFilter with { Floor = 2, RoomTypeCode = "dlx" });
        var byStatus = await world.Board.ExecuteAsync(NoFilter with { Status = RoomStatus.DIRTY });
        var none = await world.Board.ExecuteAsync(NoFilter with { BranchCode = "HN" });

        Assert.Equal(["201", "202"], byCode.Items.Select(item => item.RoomCode));
        Assert.Equal(["201", "202"], byFloorAndType.Items.Select(item => item.RoomCode));
        Assert.Equal(["201"], byStatus.Items.Select(item => item.RoomCode));
        Assert.Empty(none.Items);
        Assert.Equal(3, none.TotalRooms);
    }

    [Fact]
    public async Task Ready_room_offers_reserve_and_walk_in_only()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var item = (await world.Board.ExecuteAsync(NoFilter)).Items.Single();

        Assert.Equal([RoomAction.RESERVE, RoomAction.WALK_IN], item.AvailableActions);
    }

    [Fact]
    public async Task Blocked_room_offers_no_action()
    {
        var world = new TestWorld();
        world.AddRoom("101", blocked: true);

        var item = (await world.Board.ExecuteAsync(NoFilter)).Items.Single();

        Assert.Empty(item.AvailableActions);
    }

    [Fact]
    public async Task Due_reservation_on_ready_room_offers_check_in_and_cancel()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102");
        var due = await world.ReserveAsync("101");
        await world.ReserveAsync("102", checkInOffset: 3);

        var items = (await world.Board.ExecuteAsync(NoFilter)).Items;

        // Reservation đến hạn giữ phòng RESERVED; chính booking giữ phòng được nhận phòng.
        Assert.Equal(RoomStatus.RESERVED, items[0].Status);
        Assert.Equal(due.BookingCode, items[0].UpcomingBooking?.BookingCode);
        Assert.Contains(RoomAction.CHECK_IN, items[0].AvailableActions);
        Assert.Contains(RoomAction.CANCEL, items[0].AvailableActions);
        Assert.DoesNotContain(RoomAction.WALK_IN, items[0].AvailableActions);

        // Reservation tương lai không đổi trạng thái phòng, chưa cho nhận phòng.
        Assert.Equal(RoomStatus.READY, items[1].Status);
        Assert.Contains(RoomAction.CANCEL, items[1].AvailableActions);
        Assert.DoesNotContain(RoomAction.CHECK_IN, items[1].AvailableActions);
    }

    [Fact]
    public async Task Blocked_held_room_does_not_offer_check_in()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        await world.ReserveAsync("101");
        world.RoomOf("101").ApplyHotelOpsStatus(RoomStatus.RESERVED, 1, true, TestWorld.Now);

        var item = (await world.Board.ExecuteAsync(NoFilter)).Items.Single();

        Assert.DoesNotContain(RoomAction.CHECK_IN, item.AvailableActions);
    }

    [Fact]
    public async Task In_house_room_shows_current_booking_and_offers_check_out_and_move()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var code = await world.InHouseAsync("101");

        var item = (await world.Board.ExecuteAsync(NoFilter)).Items.Single();

        Assert.Equal(RoomStatus.OCCUPIED, item.Status);
        Assert.Equal(code, item.CurrentBooking?.BookingCode);
        Assert.Equal(BookingStatus.IN_HOUSE, item.CurrentBooking?.Status);
        Assert.Contains(RoomAction.CHECK_OUT, item.AvailableActions);
        Assert.Contains(RoomAction.MOVE, item.AvailableActions);
        Assert.DoesNotContain(RoomAction.WALK_IN, item.AvailableActions);
    }

    [Fact]
    public async Task Counts_cover_eight_statuses_and_split_vacant_from_ready_for_guest()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102", blocked: true);
        world.AddRoom("103", RoomStatus.DIRTY);
        world.AddRoom("104", RoomStatus.MAINTENANCE);
        world.AddRoom("105");
        world.AddRoom("106");
        await world.ReserveAsync("105");
        await world.InHouseAsync("106");

        var result = await world.Board.ExecuteAsync(NoFilter);

        Assert.Equal(8, result.Counts.ByStatus.Count);
        Assert.Equal(2, result.Counts.ByStatus[RoomStatus.READY]);
        Assert.Equal(1, result.Counts.ByStatus[RoomStatus.MAINTENANCE]);
        Assert.Equal(1, result.Counts.ByStatus[RoomStatus.RESERVED]);
        Assert.Equal(1, result.Counts.ByStatus[RoomStatus.OCCUPIED]);
        Assert.Equal(4, result.Counts.VacantRooms);
        Assert.Equal(1, result.Counts.ReadyForGuest);
    }

    [Fact]
    public async Task Maintenance_room_offers_no_booking_actions()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.MAINTENANCE);

        var item = Assert.Single((await world.Board.ExecuteAsync(NoFilter)).Items);

        Assert.Empty(item.AvailableActions);
        Assert.False(item.IsReadyForGuest);
    }
}
