namespace BookingSimulator.Api.UseCase.Ports;

/// <summary>Kết quả một lần gửi; `Acknowledged` chỉ true khi HotelOps xác nhận hợp lệ.</summary>
public sealed record HotelOpsDeliveryResult(bool Acknowledged, string? Error);

/// <summary>Cổng gửi sự kiện booking sang HotelOps qua REST đồng bộ.</summary>
public interface IHotelOpsClient
{
    /// <param name="apiKeyRef">Tên khóa cấu hình/biến môi trường chứa API key, không phải giá trị khóa.</param>
    Task<HotelOpsDeliveryResult> SendBookingEventAsync(
        string baseUrl,
        string apiKeyRef,
        string eventId,
        string payloadJson,
        CancellationToken cancellationToken = default);
}
