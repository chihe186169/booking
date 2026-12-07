using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Rooms;

/// <summary>Bộ lọc Room Board: tìm kiếm mã phòng một phần, chi nhánh, tầng, loại phòng, trạng thái.</summary>
public sealed record RoomBoardFilter(
    string? SearchText,
    string? BranchCode,
    int? Floor,
    string? RoomTypeCode,
    RoomStatus? Status);

public enum RoomAction
{
    RESERVE,
    CHECK_IN,
    CHECK_OUT,
    WALK_IN,
    MOVE,
    CANCEL,
}

public sealed record RoomBookingSummary(
    string BookingCode,
    string GuestName,
    int GuestCount,
    BookingStatus Status,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    BookingSource Source);

public sealed record RoomBoardItem(
    int RoomId,
    string RoomCode,
    string BranchCode,
    int Floor,
    string RoomTypeCode,
    int Capacity,
    RoomStatus Status,
    bool IsBlocked,
    bool IsReadyForGuest,
    int TurnoverNo,
    StatusSource LastStatusSource,
    DateTime? LastStatusAt,
    RoomBookingSummary? CurrentBooking,
    RoomBookingSummary? UpcomingBooking,
    IReadOnlyList<RoomAction> AvailableActions,
    long? HotelOpsRoomId = null,
    string? BranchName = null,
    string? FloorName = null,
    string? RoomTypeName = null,
    string? CleaningStatus = null);

public sealed record RoomBoardCounts(
    IReadOnlyDictionary<RoomStatus, int> ByStatus,
    int VacantRooms,
    int ReadyForGuest);

public sealed record RoomBoardResult(
    IReadOnlyList<RoomBoardItem> Items,
    int TotalRooms,
    RoomBoardFilter AppliedFilter,
    RoomBoardCounts Counts);

/// <summary>
/// Truy vấn Room Board: trả phòng kèm trạng thái vận hành, trạng thái sẵn sàng, booking hiện tại
/// và booking sắp tới, cùng danh sách hành động hợp lệ với trạng thái hiện tại.
/// </summary>
public sealed class RoomBoardQuery(
    IRoomRepository roomRepository,
    IBookingRepository bookingRepository,
    IIntegrationSettingRepository integrationSettingRepository,
    HotelOpsSyncState hotelOpsState,
    IClock clock)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-001</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-002</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-003</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-004</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-005</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-006</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-007</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-090</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-091</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-098</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-195</summary>
    public async Task<RoomBoardResult> ExecuteAsync(
        RoomBoardFilter filter,
        CancellationToken cancellationToken = default)
    {
        var integrated = (await integrationSettingRepository.GetAsync(cancellationToken))?.Mode
            == IntegrationMode.INTEGRATED;
        var rooms = (await roomRepository.ListAsync(cancellationToken))
            .Where(room => room.IsFromHotelOps == integrated)
            .ToList();
        var bookings = await bookingRepository.ListAsync(cancellationToken);
        var today = LocalTime.TodayLocal(clock.UtcNow);

        var activeByRoom = bookings
            .Where(booking => booking.IsActive)
            .ToLookup(booking => booking.RoomId);

        var items = rooms
            .Select(room => BuildItem(room, activeByRoom[room.RoomId], today))
            // Mất kết nối hoặc chi nhánh không còn hoạt động trên HotelOps thì chỉ được xem.
            .Select(item => integrated && !hotelOpsState.IsOperable(item.BranchCode)
                ? item with { AvailableActions = [] }
                : item)
            .Where(item => Matches(item, filter))
            .OrderBy(item => item.BranchCode, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Floor)
            .ThenBy(item => item.RoomCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new RoomBoardResult(items, rooms.Count, filter, CountRooms(rooms));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-098</summary>
    private static RoomBoardCounts CountRooms(IReadOnlyCollection<Room> rooms) => new(
        Enum.GetValues<RoomStatus>().ToDictionary(status => status, status => rooms.Count(room => room.Status == status)),
        rooms.Count(room => room.Status is not (RoomStatus.OCCUPIED or RoomStatus.RESERVED)),
        rooms.Count(room => room.Status == RoomStatus.READY && !room.IsBlocked && room.CurrentBookingId is null));

    private static RoomBoardItem BuildItem(
        Room room,
        IEnumerable<Booking> roomBookings,
        DateOnly today)
    {
        var active = roomBookings.ToList();

        var current = active.FirstOrDefault(booking => booking.Status == BookingStatus.IN_HOUSE);

        var upcoming = active
            .Where(booking => booking.Status == BookingStatus.RESERVED)
            .OrderBy(booking => booking.CheckInDate)
            .FirstOrDefault();

        // REQ-090/091: nhận phòng khi reservation đến hạn và phòng READY chưa giữ hoặc đang giữ cho chính booking.
        var canCheckIn = upcoming is not null
            && upcoming.CheckInDate <= today
            && today < upcoming.CheckOutDate
            && !room.IsBlocked
            && ((room.Status == RoomStatus.READY && room.CurrentBookingId is null) || room.IsHeldBy(upcoming.BookingId));

        var isReadyForGuest = !room.IsBlocked && room.Status == RoomStatus.READY;
        var canCheckOut = current is not null;

        var actions = new List<RoomAction>();

        // REQ-114: phòng bảo trì không mở hành động reservation.
        if (room.IsSellable && room.Status != RoomStatus.MAINTENANCE)
        {
            actions.Add(RoomAction.RESERVE);
        }

        if (canCheckIn)
        {
            actions.Add(RoomAction.CHECK_IN);
        }

        if (canCheckOut)
        {
            actions.Add(RoomAction.CHECK_OUT);
            actions.Add(RoomAction.MOVE);
        }

        if (isReadyForGuest && current is null)
        {
            actions.Add(RoomAction.WALK_IN);
        }

        if (upcoming is not null)
        {
            actions.Add(RoomAction.CANCEL);
        }

        return new RoomBoardItem(
            room.RoomId,
            room.RoomCode,
            room.BranchCode,
            room.Floor,
            room.RoomTypeCode,
            room.Capacity,
            room.Status,
            room.IsBlocked,
            isReadyForGuest,
            room.TurnoverNo,
            room.LastStatusSource,
            room.LastStatusAt,
            current is null ? null : ToSummary(current),
            upcoming is null ? null : ToSummary(upcoming),
            actions,
            room.HotelOpsRoomId,
            room.BranchName,
            room.FloorName,
            room.RoomTypeName,
            room.CleaningStatus);
    }

    private static bool Matches(RoomBoardItem item, RoomBoardFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.SearchText)
            && !item.RoomCode.Contains(filter.SearchText.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(filter.BranchCode)
            && !string.Equals(item.BranchCode, filter.BranchCode.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (filter.Floor is not null && item.Floor != filter.Floor)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(filter.RoomTypeCode)
            && !string.Equals(item.RoomTypeCode, filter.RoomTypeCode.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (filter.Status is not null && item.Status != filter.Status)
        {
            return false;
        }

        return true;
    }

    private static RoomBookingSummary ToSummary(Booking booking) => new(
        booking.BookingCode,
        booking.GuestName,
        booking.GuestCount,
        booking.Status,
        booking.CheckInDate,
        booking.CheckOutDate,
        booking.Source);
}
