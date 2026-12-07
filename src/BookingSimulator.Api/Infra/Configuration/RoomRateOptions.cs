using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Infra.Configuration;

/// <summary>Đơn giá mô phỏng theo mã loại phòng, bind từ section <c>RoomRates</c>. @ears .sdd/features/booking-simulator/SPEC.md#REQ-197</summary>
public sealed class RoomRateOptions
{
    public Dictionary<string, decimal> Rates { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Đọc đơn giá từ cấu hình; kiểu <c>decimal</c>, không dùng số thực dấu phẩy động.</summary>
public sealed class RoomRateProvider(IOptions<RoomRateOptions> options) : IRoomRateProvider
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-125</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-126</summary>
    public decimal GetNightlyRate(string roomTypeCode)
    {
        var rates = new Dictionary<string, decimal>(options.Value.Rates, StringComparer.OrdinalIgnoreCase);
        if (!rates.TryGetValue(roomTypeCode.Trim(), out var rate) || rate < 0)
        {
            throw new DomainRuleException(
                ErrorCodes.RoomRateNotConfigured,
                $"Loại phòng {roomTypeCode} chưa có đơn giá trong cấu hình.");
        }

        return rate;
    }
}