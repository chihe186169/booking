using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Rooms;

namespace BookingSimulator.Api.Interface.Contracts;

public sealed record RoomBookingResponse(
    string BookingCode,
    string GuestName,
    int GuestCount,
    BookingStatus Status,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    BookingSource Source);

public sealed record RoomBoardItemResponse(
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
    RoomBookingResponse? CurrentBooking,
    RoomBookingResponse? UpcomingBooking,
    IReadOnlyList<string> AvailableActions,
    long? HotelOpsRoomId,
    string? BranchName,
    string? FloorName,
    string? RoomTypeName,
    string? CleaningStatus);

public sealed record RoomBoardFilterResponse(
    string? SearchText,
    string? BranchCode,
    int? Floor,
    string? RoomTypeCode,
    RoomStatus? Status);

public sealed record RoomBoardCountsResponse(
    IReadOnlyDictionary<string, int> ByStatus,
    int VacantRooms,
    int ReadyForGuest);

public sealed record RoomBoardResponse(
    IReadOnlyList<RoomBoardItemResponse> Items,
    int TotalRooms,
    RoomBoardFilterResponse AppliedFilter,
    RoomBoardCountsResponse Counts);

public static class RoomBoardMapper
{
    public static RoomBoardResponse ToResponse(this RoomBoardResult result) => new(
        result.Items.Select(ToResponse).ToList(),
        result.TotalRooms,
        new RoomBoardFilterResponse(
            result.AppliedFilter.SearchText,
            result.AppliedFilter.BranchCode,
            result.AppliedFilter.Floor,
            result.AppliedFilter.RoomTypeCode,
            result.AppliedFilter.Status),
        new RoomBoardCountsResponse(
            result.Counts.ByStatus.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
            result.Counts.VacantRooms,
            result.Counts.ReadyForGuest));

    private static RoomBoardItemResponse ToResponse(RoomBoardItem item) => new(
        item.RoomId,
        item.RoomCode,
        item.BranchCode,
        item.Floor,
        item.RoomTypeCode,
        item.Capacity,
        item.Status,
        item.IsBlocked,
        item.IsReadyForGuest,
        item.TurnoverNo,
        item.LastStatusSource,
        item.LastStatusAt,
        ToResponse(item.CurrentBooking),
        ToResponse(item.UpcomingBooking),
        item.AvailableActions.Select(action => action.ToString()).ToList(),
        item.HotelOpsRoomId,
        item.BranchName,
        item.FloorName,
        item.RoomTypeName,
        item.CleaningStatus);

    private static RoomBookingResponse? ToResponse(RoomBookingSummary? booking) =>
        booking is null
            ? null
            : new RoomBookingResponse(
                booking.BookingCode,
                booking.GuestName,
                booking.GuestCount,
                booking.Status,
                booking.CheckInDate,
                booking.CheckOutDate,
                booking.Source);
}

public sealed record RoomCatalogRoomResponse(
    int RoomId,
    string RoomCode,
    string BranchCode,
    int Floor,
    string RoomTypeCode,
    int Capacity,
    string? BranchName,
    string? FloorName,
    string? RoomTypeName);

public sealed record RoomCatalogRoomTypeResponse(string RoomTypeCode, int MaxCapacity);

public sealed record RoomCatalogResponse(
    IReadOnlyList<string> Branches,
    IReadOnlyList<RoomCatalogRoomTypeResponse> RoomTypes,
    IReadOnlyList<RoomCatalogRoomResponse> Rooms);

public sealed record AvailableRoomResponse(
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

public sealed record RoomAvailabilityResponse(
    string Mode,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    int Nights,
    IReadOnlyList<AvailableRoomResponse> Rooms);

public static class RoomAvailabilityMapper
{
    public static RoomCatalogResponse ToResponse(this RoomCatalogResult result) => new(
        result.Branches,
        result.RoomTypes.Select(type => new RoomCatalogRoomTypeResponse(type.RoomTypeCode, type.MaxCapacity)).ToList(),
        result.Rooms.Select(room => new RoomCatalogRoomResponse(
            room.RoomId, room.RoomCode, room.BranchCode, room.Floor, room.RoomTypeCode, room.Capacity,
            room.BranchName, room.FloorName, room.RoomTypeName)).ToList());

    public static RoomAvailabilityResponse ToResponse(this RoomAvailabilityResult result) => new(
        result.Mode.ToString(),
        result.CheckInDate,
        result.CheckOutDate,
        result.Nights,
        result.Rooms.Select(room => new AvailableRoomResponse(
            room.RoomId, room.RoomCode, room.BranchCode, room.Floor, room.RoomTypeCode, room.Capacity,
            room.Status, room.NightlyRate, room.Nights, room.ExpectedTotal)).ToList());
}
