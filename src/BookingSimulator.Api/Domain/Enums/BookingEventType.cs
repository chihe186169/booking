namespace BookingSimulator.Api.Domain.Enums;

public enum BookingEventType
{
    RESERVATION,
    CHECK_IN,
    CHECK_OUT,
    ROOM_MOVE,
    CANCELLATION,

    /// <summary>Cập nhật trạng thái phòng nhận về (HotelOps hoặc mô phỏng Standalone).</summary>
    ROOM_STATUS,
}
