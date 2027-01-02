using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.UseCase.Rooms;

/// <summary>Quy đổi trạng thái HotelOps gửi sang trạng thái hiển thị theo màn "Tình trạng phòng" của lễ tân.</summary>
public static class RoomStatusMapper
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-204</summary>
    public static RoomStatus MapStatus(string operationalStatus, string readiness) => operationalStatus switch
    {
        "OCCUPIED" => RoomStatus.OCCUPIED,
        "RESERVED" => RoomStatus.RESERVED,
        _ => FromReadiness(readiness),
    };

    /// <summary>
    /// Phòng đã đặt hoặc có khách vẫn có thể đang chờ dọn hay bảo trì; giữ mã chi tiết của HotelOps.
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-204
    /// </summary>
    public static string? SecondaryReadiness(string operationalStatus, string readiness) =>
        operationalStatus is "OCCUPIED" or "RESERVED" && readiness != "READY" ? readiness : null;

    private static RoomStatus FromReadiness(string readiness) => readiness switch
    {
        "READY" => RoomStatus.READY,
        "PENDING_CLEANING" or "CLEANING_IN_PROGRESS" or "PENDING_INSPECTION" or "REWORK_REQUIRED"
            => RoomStatus.NEEDS_CLEANING,
        "BLOCKED" => RoomStatus.MAINTENANCE,
        // Giá trị chưa biết không bao giờ được coi là sẵn sàng bán.
        _ => RoomStatus.OUT_OF_SERVICE,
    };
}
