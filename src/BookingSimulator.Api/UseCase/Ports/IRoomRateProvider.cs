namespace BookingSimulator.Api.UseCase.Ports;

/// <summary>Đơn giá mỗi đêm theo mã loại phòng (VND), lấy từ cấu hình backend.</summary>
public interface IRoomRateProvider
{
    /// <summary>Ném <c>ROOM_RATE_NOT_CONFIGURED</c> khi loại phòng chưa có đơn giá.</summary>
    decimal GetNightlyRate(string roomTypeCode);
}