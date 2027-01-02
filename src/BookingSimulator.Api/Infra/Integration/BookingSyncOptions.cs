namespace BookingSimulator.Api.Infra.Integration;

/// <summary>
/// Cấu hình API đồng bộ mà HotelOps gọi vào, bind từ <c>Integration:BookingSync</c>. Khóa đặt bằng User Secrets
/// hoặc biến môi trường; không nằm trong source, log hay giao diện. Simulator không gọi HotelOps nên không còn
/// cấu hình địa chỉ hay khóa của HotelOps.
/// </summary>
public sealed class BookingSyncOptions
{
    public const string SectionName = "Integration:BookingSync";
    public const string ApiKeyHeader = "X-Booking-Sync-Key";
    public const int DefaultStaleAfterSeconds = 60;
    public const int DefaultDelaySeconds = 3;

    public string? ApiKey { get; set; }

    /// <summary>Số giây không nhận được danh sách phòng thì coi là cũ và khóa thao tác.</summary>
    public int? StaleAfterSeconds { get; set; }

    /// <summary>Độ trễ đồng bộ mô phỏng theo cả hai chiều (giây, 0 đến 60); mặc định 3.</summary>
    public int? DelaySeconds { get; set; }
}
