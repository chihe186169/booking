namespace BookingSimulator.Api.Domain.Enums;

/// <summary>Trạng thái vận hành của phòng — đúng tám giá trị.</summary>
/// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-098</remarks>
public enum RoomStatus
{
    RESERVED,
    OCCUPIED,
    DIRTY,
    CLEANING,
    INSPECTION,
    READY,
    MAINTENANCE,
    OUT_OF_SERVICE,
}
