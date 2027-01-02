using System.Security.Cryptography;
using System.Text;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Infra.Integration;
using BookingSimulator.Api.Shared.Errors;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Interface.Filters;

/// <summary>
/// Chỉ cho HotelOps (người giữ khóa đồng bộ) gọi các endpoint đồng bộ. Chưa cấu hình khóa thì từ chối mọi
/// yêu cầu thay vì mở toang; khóa không bao giờ xuất hiện trong response hay log.
/// @ears .sdd/features/booking-simulator/SPEC.md#REQ-215
/// </summary>
public sealed class SyncKeyFilter(IOptionsMonitor<BookingSyncOptions> options) : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var expected = options.CurrentValue.ApiKey?.Trim();
        if (string.IsNullOrEmpty(expected))
        {
            throw new DomainRuleException(
                ErrorCodes.SyncNotConfigured,
                "Chưa cấu hình khóa đồng bộ cho HotelOps (Integration:BookingSync:ApiKey).");
        }

        var provided = context.HttpContext.Request.Headers[BookingSyncOptions.ApiKeyHeader].ToString().Trim();
        if (!Matches(expected, provided))
        {
            throw new DomainRuleException(ErrorCodes.SyncKeyRejected, "Khóa đồng bộ thiếu hoặc không đúng.");
        }
    }

    /// <summary>So sánh thời gian cố định để không lộ khóa qua độ trễ phản hồi.</summary>
    private static bool Matches(string expected, string provided) => CryptographicOperations.FixedTimeEquals(
        SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
        SHA256.HashData(Encoding.UTF8.GetBytes(provided)));
}
