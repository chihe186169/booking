namespace BookingSimulator.Api.Domain.Enums;

/// <summary>Trạng thái vận hành của phòng — cùng cách phân loại với màn lễ tân của HotelOps.</summary>
/// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-204</remarks>
public enum RoomStatus
{
    RESERVED,
    OCCUPIED,
    NEEDS_CLEANING,
    READY,
    MAINTENANCE,
    OUT_OF_SERVICE,
}
