using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Rooms;

public enum AvailabilityMode
{
    RESERVATION,
    WALK_IN,
}

public sealed record RoomCatalogRoom(
    int RoomId,
    string RoomCode,
    string BranchCode,
    int Floor,
    string RoomTypeCode,
    int Capacity,
    string? BranchName = null,
    string? FloorName = null,
    string? RoomTypeName = null);

public sealed record RoomCatalogRoomType(string RoomTypeCode, int MaxCapacity);

public sealed record RoomCatalogResult(
    IReadOnlyList<string> Branches,
    IReadOnlyList<RoomCatalogRoomType> RoomTypes,
    IReadOnlyList<RoomCatalogRoom> Rooms);

public sealed record RoomAvailabilityFilter(
    string? BranchCode,
    string? RoomTypeCode,
    DateOnly? CheckInDate,
    DateOnly? CheckOutDate,
    int? GuestCount,
    AvailabilityMode Mode);

public sealed record AvailableRoom(
    int RoomId,
    string RoomCode,
    string BranchCode,
    int Floor,
    string RoomTypeCode,
    int Capacity,
    RoomStatus Status,
    decimal NightlyRate,
    int Nights,
    decimal ExpectedTotal);

public sealed record RoomAvailabilityResult(
    AvailabilityMode Mode,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Nights,
    IReadOnlyList<AvailableRoom> Rooms);

/// <summary>
/// Danh mục chi nhánh/loại phòng/phòng lấy từ bảng Rooms và truy vấn phòng khả dụng cho form reservation
/// và walk-in. Đơn giá, số đêm và tổng dự kiến do backend tính.
/// </summary>
public sealed class RoomAvailabilityQuery(
    IRoomRepository roomRepository,
    IBookingRepository bookingRepository,
    IRoomRateProvider roomRateProvider,
    IIntegrationSettingRepository integrationSettingRepository,
    IClock clock)
{
    private static readonly RoomStatus[] ReservationStatuses =
    [
        RoomStatus.READY,
        RoomStatus.RESERVED,
        RoomStatus.OCCUPIED,
        RoomStatus.DIRTY,
        RoomStatus.CLEANING,
        RoomStatus.INSPECTION,
    ];

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-133</summary>
    public async Task<RoomCatalogResult> GetCatalogAsync(CancellationToken cancellationToken = default)
    {
        var rooms = await ListForModeAsync(cancellationToken);

        var branches = rooms
            .Select(room => room.BranchCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var types = rooms
            .GroupBy(room => room.RoomTypeCode, StringComparer.OrdinalIgnoreCase)
            .Select(group => new RoomCatalogRoomType(group.Key, group.Max(room => room.Capacity)))
            .OrderBy(type => type.RoomTypeCode, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var items = rooms
            .OrderBy(room => room.BranchCode, StringComparer.OrdinalIgnoreCase)
            .ThenBy(room => room.Floor)
            .ThenBy(room => room.RoomCode, StringComparer.OrdinalIgnoreCase)
            .Select(room => new RoomCatalogRoom(
                room.RoomId, room.RoomCode, room.BranchCode, room.Floor, room.RoomTypeCode, room.Capacity,
                room.BranchName, room.FloorName, room.RoomTypeName))
            .ToList();

        return new RoomCatalogResult(branches, types, items);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-099</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-133</summary>
    public async Task<RoomAvailabilityResult> GetAvailabilityAsync(
        RoomAvailabilityFilter filter,
        CancellationToken cancellationToken = default)
    {
        var today = LocalTime.TodayLocal(clock.UtcNow);
        var checkIn = filter.Mode == AvailabilityMode.WALK_IN ? today : filter.CheckInDate;
        var checkOut = filter.CheckOutDate;

        if (checkIn is null || checkOut is null || checkOut <= checkIn)
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "Trường checkOutDate không hợp lệ: bắt buộc và phải sau ngày nhận phòng.");
        }

        if (filter.Mode == AvailabilityMode.RESERVATION && checkIn < today)
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "Trường checkInDate không hợp lệ: không được trong quá khứ.");
        }

        if (filter.GuestCount is < 1)
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "Trường guestCount không hợp lệ: tối thiểu 1.");
        }

        var from = checkIn.Value;
        var to = checkOut.Value;
        var nights = to.DayNumber - from.DayNumber;

        var rooms = await ListForModeAsync(cancellationToken);
        var bookings = await bookingRepository.ListAsync(cancellationToken);
        var occupiedRoomIds = bookings
            .Where(booking => booking.IsActive && from < booking.CheckOutDate && booking.CheckInDate < to)
            .Select(booking => booking.RoomId)
            .ToHashSet();

        var rates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var available = new List<AvailableRoom>();

        foreach (var room in rooms
                     .Where(room => Matches(room, filter) && IsOpenForMode(room, filter.Mode))
                     .Where(room => filter.GuestCount is not { } guests || room.CanHost(guests))
                     .Where(room => !occupiedRoomIds.Contains(room.RoomId))
                     .OrderBy(room => room.BranchCode, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(room => room.Floor)
                     .ThenBy(room => room.RoomCode, StringComparer.OrdinalIgnoreCase))
        {
            if (!rates.TryGetValue(room.RoomTypeCode, out var rate))
            {
                rate = roomRateProvider.GetNightlyRate(room.RoomTypeCode);
                rates[room.RoomTypeCode] = rate;
            }

            available.Add(new AvailableRoom(
                room.RoomId, room.RoomCode, room.BranchCode, room.Floor, room.RoomTypeCode,
                room.Capacity, room.Status, rate, nights, rate * nights));
        }

        return new RoomAvailabilityResult(filter.Mode, from, to, nights, available);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-195</summary>
    private async Task<IReadOnlyList<Room>> ListForModeAsync(CancellationToken cancellationToken)
    {
        var integrated = (await integrationSettingRepository.GetAsync(cancellationToken))?.Mode
            == IntegrationMode.INTEGRATED;

        return (await roomRepository.ListAsync(cancellationToken))
            .Where(room => room.IsFromHotelOps == integrated)
            .ToList();
    }

    private static bool Matches(Room room, RoomAvailabilityFilter filter) =>
        (string.IsNullOrWhiteSpace(filter.BranchCode)
            || string.Equals(room.BranchCode, filter.BranchCode.Trim(), StringComparison.OrdinalIgnoreCase))
        && (string.IsNullOrWhiteSpace(filter.RoomTypeCode)
            || string.Equals(room.RoomTypeCode, filter.RoomTypeCode.Trim(), StringComparison.OrdinalIgnoreCase));

    private static bool IsOpenForMode(Room room, AvailabilityMode mode) => mode switch
    {
        AvailabilityMode.WALK_IN => room.CanBeHeld,
        _ => !room.IsBlocked && ReservationStatuses.Contains(room.Status),
    };
}