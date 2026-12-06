namespace BookingSimulator.Api.Domain.Enums;

/// <summary>Tình trạng phòng nguồn do người vận hành khai báo khi chuyển phòng.</summary>
/// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-100</remarks>
public enum SourceRoomCondition
{
    UNUSED_CONFIRMED,
    INSPECTION_REQUIRED,
    USED,
    MAINTENANCE_REQUIRED,
}
