using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Shared.Errors;

namespace BookingSimulator.Api.UseCase.Ports;

/// <summary>Địa chỉ HotelOps lấy từ cấu hình (<c>Integration:HotelOps:BaseUrl</c>).</summary>
public sealed record HotelOpsEndpoint(string? BaseUrl)
{
    public string RequireBaseUrl() => string.IsNullOrWhiteSpace(BaseUrl)
        ? throw new DomainRuleException(
            ErrorCodes.HotelOpsUnreachable,
            "Chưa cấu hình địa chỉ HotelOps (chạy scripts/set-hotelops-integration.ps1).")
        : BaseUrl;
}
