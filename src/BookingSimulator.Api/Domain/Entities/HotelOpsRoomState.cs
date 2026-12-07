using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.Domain.Entities;

/// <summary>Ảnh chụp một phòng theo HotelOps, đã quy đổi sang trạng thái của Booking Simulator.</summary>
public sealed record HotelOpsRoomState(
    long HotelOpsRoomId,
    long HotelOpsBranchId,
    string BranchCode,
    string BranchName,
    string RoomCode,
    int Floor,
    string FloorName,
    string RoomTypeCode,
    string RoomTypeName,
    int Capacity,
    RoomStatus Status,
    bool IsBlocked,
    int TurnoverNo,
    string? CleaningStatus,
    string? SecondaryReadiness = null);
