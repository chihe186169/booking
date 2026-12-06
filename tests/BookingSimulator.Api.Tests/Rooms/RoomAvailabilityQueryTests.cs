using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;
using BookingSimulator.Api.UseCase.Rooms;

namespace BookingSimulator.Api.Tests.Rooms;

/// <summary>REQ-099, REQ-133: danh mục từ dữ liệu phòng và truy vấn phòng khả dụng theo hai chế độ.</summary>
public sealed class RoomAvailabilityQueryTests
{
    private static RoomAvailabilityFilter Reservation(
        TestWorld world,
        int checkInOffset = 1,
        int nights = 2,
        int? guests = null,
        string? branch = null,
        string? type = null) =>
        new(branch, type, world.Today.AddDays(checkInOffset), world.Today.AddDays(checkInOffset + nights), guests,
            AvailabilityMode.RESERVATION);

    private static RoomAvailabilityFilter WalkIn(TestWorld world, int nights = 1, int? guests = null, string? type = null) =>
        new(null, type, null, world.Today.AddDays(nights), guests, AvailabilityMode.WALK_IN);

    private static string[] Codes(RoomAvailabilityResult result) => result.Rooms.Select(room => room.RoomCode).ToArray();

    [Fact]
    public async Task Catalog_comes_from_room_data_not_constants()
    {
        var world = new TestWorld();
        world.AddRoom("101", type: "STD", capacity: 2, branch: "HN");
        world.AddRoom("201", type: "DLX", capacity: 4, floor: 2, branch: "HN");
        world.AddRoom("301", type: "XYZ", capacity: 6, floor: 3, branch: "DN");

        var catalog = await world.Availability.GetCatalogAsync();

        Assert.Equal(["DN", "HN"], catalog.Branches);
        Assert.Equal(["DLX", "STD", "XYZ"], catalog.RoomTypes.Select(type => type.RoomTypeCode));
        Assert.Equal(6, catalog.RoomTypes.Single(type => type.RoomTypeCode == "XYZ").MaxCapacity);
        Assert.Equal(["301", "101", "201"], catalog.Rooms.Select(room => room.RoomCode));
    }

    [Fact]
    public async Task Reservation_mode_lists_sellable_statuses_and_excludes_maintenance_out_of_service_and_blocked()
    {
        var world = new TestWorld();
        foreach (var status in new[]
                 {
                     RoomStatus.READY, RoomStatus.OCCUPIED, RoomStatus.DIRTY, RoomStatus.CLEANING, RoomStatus.INSPECTION,
                 })
        {
            world.AddRoom($"S-{status}", status);
        }

        world.AddRoom("MAINT", RoomStatus.MAINTENANCE);
        world.AddRoom("OOS", RoomStatus.OUT_OF_SERVICE);
        world.AddRoom("BLK", RoomStatus.READY, blocked: true);

        var result = await world.Availability.GetAvailabilityAsync(Reservation(world));

        Assert.Equal(
            ["S-CLEANING", "S-DIRTY", "S-INSPECTION", "S-OCCUPIED", "S-READY"],
            Codes(result).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Reservation_mode_includes_a_room_held_for_another_booking_when_dates_do_not_overlap()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        await world.ReserveAsync("101", checkInOffset: 0, nights: 1);

        var later = await world.Availability.GetAvailabilityAsync(Reservation(world, checkInOffset: 1));
        var clash = await world.Availability.GetAvailabilityAsync(Reservation(world, checkInOffset: 0, nights: 2));

        Assert.Equal(["101"], Codes(later));
        Assert.Empty(clash.Rooms);
    }

    [Fact]
    public async Task Walk_in_mode_lists_only_ready_not_blocked_not_held_rooms()
    {
        var world = new TestWorld();
        world.AddRoom("READY");
        world.AddRoom("DIRTY", RoomStatus.DIRTY);
        world.AddRoom("OCC", RoomStatus.OCCUPIED);
        world.AddRoom("BLK", blocked: true);
        world.AddRoom("HELD");
        await world.ReserveAsync("HELD", checkInOffset: 0, nights: 1);

        var result = await world.Availability.GetAvailabilityAsync(WalkIn(world));

        Assert.Equal(["READY"], Codes(result));
    }

    [Fact]
    public async Task Walk_in_mode_counts_nights_from_today_and_excludes_rooms_with_upcoming_reservation_in_range()
    {
        var world = new TestWorld();
        world.AddRoom("FREE");
        world.AddRoom("SOON");
        await world.ReserveAsync("SOON", checkInOffset: 2, nights: 1);

        var result = await world.Availability.GetAvailabilityAsync(WalkIn(world, nights: 3));

        Assert.Equal(["FREE"], Codes(result));
        Assert.Equal(world.Today, result.CheckInDate);
        Assert.Equal(3, result.Nights);
    }

    [Fact]
    public async Task Filters_by_branch_type_and_capacity()
    {
        var world = new TestWorld();
        world.AddRoom("HN-S2", type: "STD", capacity: 2, branch: "HN");
        world.AddRoom("HN-S4", type: "STD", capacity: 4, branch: "HN");
        world.AddRoom("HN-D4", type: "DLX", capacity: 4, branch: "HN");
        world.AddRoom("DN-S4", type: "STD", capacity: 4, branch: "DN");

        var byBranchType = await world.Availability.GetAvailabilityAsync(Reservation(world, branch: "hn", type: "std"));
        var byCapacity = await world.Availability.GetAvailabilityAsync(Reservation(world, guests: 3, branch: "HN", type: "STD"));

        Assert.Equal(["HN-S2", "HN-S4"], Codes(byBranchType));
        Assert.Equal(["HN-S4"], Codes(byCapacity));
    }

    [Fact]
    public async Task Result_carries_backend_computed_rate_nights_and_total()
    {
        var world = new TestWorld();
        world.AddRoom("101", type: "STD");
        world.AddRoom("201", type: "DLX");

        var result = await world.Availability.GetAvailabilityAsync(Reservation(world, nights: 3));

        Assert.Equal(3, result.Nights);
        var std = result.Rooms.Single(room => room.RoomTypeCode == "STD");
        var dlx = result.Rooms.Single(room => room.RoomTypeCode == "DLX");
        Assert.Equal((500_000m, 3, 1_500_000m), (std.NightlyRate, std.Nights, std.ExpectedTotal));
        Assert.Equal((1_000_000m, 3, 3_000_000m), (dlx.NightlyRate, dlx.Nights, dlx.ExpectedTotal));
    }

    [Fact]
    public async Task Room_type_without_configured_rate_fails_with_rate_not_configured()
    {
        var world = new TestWorld();
        world.AddRoom("101", type: "XYZ");

        var code = await TestWorld.ErrorCodeOf(() => world.Availability.GetAvailabilityAsync(Reservation(world)));

        Assert.Equal(ErrorCodes.RoomRateNotConfigured, code);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, -1)]
    [InlineData(-1, 1)]
    public async Task Invalid_date_range_is_rejected(int checkInOffset, int nights)
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var code = await TestWorld.ErrorCodeOf(() =>
            world.Availability.GetAvailabilityAsync(Reservation(world, checkInOffset, nights)));

        Assert.Equal(ErrorCodes.ValidationError, code);
    }

    [Fact]
    public async Task Missing_dates_and_zero_guest_count_are_rejected()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var missing = await TestWorld.ErrorCodeOf(() => world.Availability.GetAvailabilityAsync(
            new RoomAvailabilityFilter(null, null, null, null, null, AvailabilityMode.RESERVATION)));
        var zeroGuests = await TestWorld.ErrorCodeOf(() =>
            world.Availability.GetAvailabilityAsync(Reservation(world, guests: 0)));

        Assert.Equal(ErrorCodes.ValidationError, missing);
        Assert.Equal(ErrorCodes.ValidationError, zeroGuests);
    }
}