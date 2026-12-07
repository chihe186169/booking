using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

public sealed record BookingListFilter(
    BookingStatus? Status,
    string? SearchText,
    string? RoomCode);

public sealed record BookingRoomInfo(
    int RoomId,
    string RoomCode,
    string BranchCode,
    int Floor,
    string RoomTypeCode,
    string? BranchName = null,
    string? FloorName = null,
    string? RoomTypeName = null);

public sealed record BookingListItem(
    int BookingId,
    string BookingCode,
    string GuestName,
    int GuestCount,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    BookingStatus Status,
    BookingSource Source,
    string? Note,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    BookingRoomInfo Room);

public sealed record BookingEventSummary(
    string EventId,
    BookingEventType EventType,
    EventDirection Direction,
    DeliveryStatus Status,
    int Attempts,
    DateTime CreatedAt,
    DateTime? LastAttemptAt,
    string? LastError);

public sealed record RoomMoveSummary(
    int FromRoomId,
    string? FromRoomCode,
    int ToRoomId,
    string? ToRoomCode,
    DateTime MovedAt,
    SourceRoomCondition? SourceRoomCondition,
    RoomStatus? SourceStatusAfter,
    string? Reason);

/// <summary>Thông tin khách/đặt phòng đầy đủ cho màn chi tiết; số giấy tờ chỉ trả dạng che (REQ-136).</summary>
public sealed record BookingInformationDetail(
    string? GuestPhone,
    string? GuestEmail,
    string? GuestIdMasked,
    bool HasGuestId,
    BookingChannel? BookingChannel,
    string? OtaReference,
    int AdultCount,
    int ChildCount,
    TimeOnly? ExpectedArrivalTime,
    TimeOnly? ExpectedDepartureTime,
    decimal? NightlyRate,
    int Nights,
    decimal? ExpectedTotal,
    decimal? DepositAmount,
    DateTime? ActualCheckInAt);

public sealed record BookingDetail(
    BookingListItem Booking,
    BookingInformationDetail Information,
    IReadOnlyList<BookingEventSummary> Events,
    IReadOnlyList<RoomMoveSummary> RoomMoves);

public sealed record BookingListResult(
    IReadOnlyList<BookingListItem> Items,
    int Total,
    BookingListFilter AppliedFilter);

/// <summary>Danh sách và chi tiết booking, kèm phòng hiện tại, sự kiện tích hợp và lịch sử chuyển phòng.</summary>
public sealed class BookingQuery(
    IBookingRepository bookingRepository,
    IRoomRepository roomRepository,
    IBookingEventRepository bookingEventRepository,
    IRoomMoveHistoryRepository roomMoveHistoryRepository,
    IIntegrationSettingRepository integrationSettingRepository)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-014</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-044</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-045</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-046</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-047</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-195</summary>
    public async Task<BookingListResult> ListAsync(
        BookingListFilter filter,
        CancellationToken cancellationToken = default)
    {
        var bookings = await bookingRepository.ListAsync(cancellationToken);
        var rooms = await roomRepository.ListAsync(cancellationToken);
        var roomById = rooms.ToDictionary(room => room.RoomId);

        var integrated = (await integrationSettingRepository.GetAsync(cancellationToken))?.Mode
            == IntegrationMode.INTEGRATED;

        var items = bookings
            .Where(booking => (roomById.TryGetValue(booking.RoomId, out var own) && own.IsFromHotelOps) == integrated)
            .Where(booking =>
                (filter.Status is null || booking.Status == filter.Status)
                && MatchesRoom(booking, filter.RoomCode, roomById)
                && MatchesSearch(booking, filter.SearchText))
            .OrderByDescending(booking => booking.CreatedAt)
            .Select(booking => ToListItem(booking, roomById))
            .ToList();

        return new BookingListResult(items, items.Count, filter);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-044</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-138</summary>
    public async Task<BookingDetail> GetByCodeAsync(
        string bookingCode,
        CancellationToken cancellationToken = default)
    {
        var booking = await bookingRepository.GetByCodeAsync(bookingCode.Trim(), cancellationToken)
            ?? throw new DomainRuleException(
                ErrorCodes.BookingNotFound,
                $"Không tìm thấy booking {bookingCode}.");

        var rooms = await roomRepository.ListAsync(cancellationToken);
        var roomById = rooms.ToDictionary(room => room.RoomId);

        var events = await bookingEventRepository.ListByBookingAsync(booking.BookingId, cancellationToken);
        var moves = await roomMoveHistoryRepository.ListByBookingAsync(booking.BookingId, cancellationToken);

        return new BookingDetail(
            ToListItem(booking, roomById),
            ToInformation(booking),
            events
                .OrderBy(evt => evt.CreatedAt)
                .Select(evt => new BookingEventSummary(
                    evt.EventId,
                    evt.EventType,
                    evt.Direction,
                    evt.Status,
                    evt.Attempts,
                    evt.CreatedAt,
                    evt.LastAttemptAt,
                    evt.LastError))
                .ToList(),
            moves
                .OrderBy(move => move.MovedAt)
                .Select(move => new RoomMoveSummary(
                    move.FromRoomId,
                    roomById.TryGetValue(move.FromRoomId, out var fromRoom) ? fromRoom.RoomCode : null,
                    move.ToRoomId,
                    roomById.TryGetValue(move.ToRoomId, out var toRoom) ? toRoom.RoomCode : null,
                    move.MovedAt,
                    move.SourceRoomCondition,
                    move.SourceStatusAfter,
                    move.Reason))
                .ToList());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-136</summary>
    private static BookingInformationDetail ToInformation(Booking booking) => new(
        booking.GuestPhone,
        booking.GuestEmail,
        MaskGuestId(booking.GuestIdNumber),
        !string.IsNullOrEmpty(booking.GuestIdNumber),
        booking.BookingChannel,
        booking.OtaReference,
        booking.AdultCount,
        booking.ChildCount,
        booking.ExpectedArrivalTime,
        booking.ExpectedDepartureTime,
        booking.NightlyRate,
        booking.CheckOutDate.DayNumber - booking.CheckInDate.DayNumber,
        booking.ExpectedTotal,
        booking.DepositAmount,
        booking.ActualCheckInAt);

    /// <summary>Chỉ giữ tối đa 3 ký tự cuối; không bao giờ trả số đầy đủ.</summary>
    internal static string? MaskGuestId(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        var visible = Math.Min(3, id.Length / 3);
        return new string('*', id.Length - visible) + id[^visible..];
    }

    private static bool MatchesRoom(
        Booking booking,
        string? roomCode,
        IReadOnlyDictionary<int, Room> roomById)
    {
        if (string.IsNullOrWhiteSpace(roomCode))
        {
            return true;
        }

        return roomById.TryGetValue(booking.RoomId, out var room)
            && string.Equals(room.RoomCode, roomCode.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool MatchesSearch(Booking booking, string? searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return true;
        }

        var term = searchText.Trim();

        return booking.BookingCode.Contains(term, StringComparison.OrdinalIgnoreCase)
            || booking.GuestName.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    private static BookingListItem ToListItem(
        Booking booking,
        IReadOnlyDictionary<int, Room> roomById)
    {
        var room = roomById.GetValueOrDefault(booking.RoomId);

        return new BookingListItem(
            booking.BookingId,
            booking.BookingCode,
            booking.GuestName,
            booking.GuestCount,
            booking.CheckInDate,
            booking.CheckOutDate,
            booking.Status,
            booking.Source,
            booking.Note,
            booking.CreatedAt,
            booking.UpdatedAt,
            new BookingRoomInfo(
                booking.RoomId,
                room?.RoomCode ?? string.Empty,
                room?.BranchCode ?? string.Empty,
                room?.Floor ?? 0,
                room?.RoomTypeCode ?? string.Empty,
                room?.BranchName,
                room?.FloorName,
                room?.RoomTypeName));
    }
}
