using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Infra.Sync;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;

namespace BookingSimulator.Api.Tests.Rooms;

/// <summary>Phần HotelOps đẩy toàn bộ danh sách phòng sang Simulator.</summary>
public sealed class RoomSnapshotTests
{
    private readonly InMemoryRoomSnapshotStore store =
        new(TimeProvider.System, new RoomSyncPolicy(TimeSpan.FromDays(1), TimeSpan.Zero));
    private readonly RoomSnapshotService service;

    public RoomSnapshotTests() => service = new RoomSnapshotService(store);

    private RoomSnapshot? Current() => store.View()?.Shown;

    private static RoomPushItem Item(long id = 1, string code = "101") => new(
        id, 413, "DVBV", "Chi nhánh Bùi Viện", code, "READY", "READY", false, "AAAA", "Tầng 1", 1,
        "STD", "Standard", 2, null);

    /// <summary>
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-216
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-204
    /// </summary>
    [Fact]
    public void A_valid_push_is_mapped_to_the_reception_board_states()
    {
        var count = service.Replace(
        [
            Item(1, "101"),
            Item(2, "102") with { OperationalStatus = "RESERVED", Readiness = "PENDING_CLEANING" },
            Item(3, "103") with { OperationalStatus = "OCCUPIED", Readiness = "READY" },
            Item(4, "104") with { OperationalStatus = "OUT_OF_SERVICE", Readiness = "BLOCKED", IsBlocked = true },
        ]);

        Assert.Equal(4, count);
        var rooms = Current()!.Rooms.ToDictionary(room => room.State.RoomCode);
        Assert.Equal(RoomStatus.READY, rooms["101"].State.Status);
        Assert.Equal((RoomStatus.RESERVED, "PENDING_CLEANING"), (rooms["102"].State.Status, rooms["102"].State.SecondaryReadiness));
        Assert.Equal(RoomStatus.OCCUPIED, rooms["103"].State.Status);
        Assert.Equal((RoomStatus.MAINTENANCE, true), (rooms["104"].State.Status, rooms["104"].State.IsBlocked));
        Assert.Equal("AAAA", rooms["101"].RowVersion);
        Assert.Equal(("DVBV", "Chi nhánh Bùi Viện", 1, "Tầng 1", "Standard", 2),
            (rooms["101"].State.BranchCode, rooms["101"].State.BranchName, rooms["101"].State.Floor,
                rooms["101"].State.FloorName, rooms["101"].State.RoomTypeName, rooms["101"].State.Capacity));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-216</summary>
    [Fact]
    public void Optional_fields_fall_back_and_text_is_trimmed()
    {
        service.Replace(
        [
            new RoomPushItem(5, null, " DVBV ", null, " 105 ", " READY ", " READY ", null, " v5 ", null, null, null, null, null, null),
        ]);

        var room = Assert.Single(Current()!.Rooms);
        Assert.Equal(("DVBV", "DVBV", "105", "v5"), (room.State.BranchCode, room.State.BranchName, room.State.RoomCode, room.RowVersion));
        Assert.Equal((RoomStatus.READY, false, 0, 0), (room.State.Status, room.State.IsBlocked, room.State.Floor, room.State.Capacity));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-216</summary>
    [Fact]
    public void An_empty_list_is_a_valid_push_that_clears_the_rooms()
    {
        service.Replace([Item()]);

        service.Replace([]);

        Assert.Empty(Current()!.Rooms);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-216</summary>
    [Fact]
    public void Any_invalid_room_rejects_the_whole_push_and_keeps_the_previous_list()
    {
        service.Replace([Item(1, "101")]);
        var before = Current();

        var error = Assert.Throws<DomainRuleException>(
            () => service.Replace([Item(2, "102"), Item(3, "103") with { RowVersion = " " }]));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.Contains("Phòng thứ 2", error.Message, StringComparison.Ordinal);
        Assert.Contains("rowVersion", error.Message, StringComparison.Ordinal);
        Assert.Same(before, Current());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-216</summary>
    [Theory]
    [InlineData("roomId")]
    [InlineData("branchCode")]
    [InlineData("code")]
    [InlineData("operationalStatus")]
    [InlineData("readiness")]
    [InlineData("rowVersion")]
    public void Each_required_field_is_reported_by_name(string field)
    {
        var broken = field switch
        {
            "roomId" => Item() with { RoomId = null },
            "branchCode" => Item() with { BranchCode = null },
            "code" => Item() with { Code = "" },
            "operationalStatus" => Item() with { OperationalStatus = null },
            "readiness" => Item() with { Readiness = " " },
            _ => Item() with { RowVersion = null },
        };

        var error = Assert.Throws<DomainRuleException>(() => service.Replace([broken]));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.Contains(field, error.Message, StringComparison.Ordinal);
        Assert.Null(Current());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-216</summary>
    [Fact]
    public void Missing_list_null_room_duplicate_id_negative_numbers_and_too_many_rooms_are_refused()
    {
        Assert.Equal(ErrorCodes.ValidationError, Assert.Throws<DomainRuleException>(() => service.Replace(null)).ErrorCode);
        Assert.Equal(ErrorCodes.ValidationError, Assert.Throws<DomainRuleException>(() => service.Replace([null])).ErrorCode);
        Assert.Equal(ErrorCodes.ValidationError, Assert.Throws<DomainRuleException>(
            () => service.Replace([Item(1, "101"), Item(1, "102")])).ErrorCode);
        Assert.Equal(ErrorCodes.ValidationError, Assert.Throws<DomainRuleException>(
            () => service.Replace([Item() with { RoomId = 0 }])).ErrorCode);
        Assert.Equal(ErrorCodes.ValidationError, Assert.Throws<DomainRuleException>(
            () => service.Replace([Item() with { Capacity = -1 }])).ErrorCode);
        Assert.Equal(ErrorCodes.ValidationError, Assert.Throws<DomainRuleException>(
            () => service.Replace([.. Enumerable.Range(1, RoomSnapshotService.MaxRooms + 1).Select(i => Item(i, $"R{i}"))])).ErrorCode);
        Assert.Null(Current());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-204</summary>
    [Theory]
    [InlineData("READY", "READY", RoomStatus.READY, null)]
    [InlineData("DIRTY", "PENDING_CLEANING", RoomStatus.NEEDS_CLEANING, null)]
    [InlineData("DIRTY", "CLEANING_IN_PROGRESS", RoomStatus.NEEDS_CLEANING, null)]
    [InlineData("DIRTY", "PENDING_INSPECTION", RoomStatus.NEEDS_CLEANING, null)]
    [InlineData("DIRTY", "REWORK_REQUIRED", RoomStatus.NEEDS_CLEANING, null)]
    [InlineData("OUT_OF_SERVICE", "BLOCKED", RoomStatus.MAINTENANCE, null)]
    [InlineData("READY", "INACTIVE", RoomStatus.OUT_OF_SERVICE, null)]
    [InlineData("READY", "SOMETHING_NEW", RoomStatus.OUT_OF_SERVICE, null)]
    [InlineData("RESERVED", "READY", RoomStatus.RESERVED, null)]
    [InlineData("OCCUPIED", "BLOCKED", RoomStatus.OCCUPIED, "BLOCKED")]
    [InlineData("RESERVED", "PENDING_CLEANING", RoomStatus.RESERVED, "PENDING_CLEANING")]
    [InlineData("OCCUPIED", "CLEANING_IN_PROGRESS", RoomStatus.OCCUPIED, "CLEANING_IN_PROGRESS")]
    public void Room_status_matches_the_hotelops_reception_board(
        string operationalStatus, string readiness, RoomStatus status, string? secondary)
    {
        Assert.Equal(status, RoomStatusMapper.MapStatus(operationalStatus, readiness));
        Assert.Equal(secondary, RoomStatusMapper.SecondaryReadiness(operationalStatus, readiness));
    }
}
