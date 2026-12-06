using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

/// <summary>Sinh mã booking dạng `BK-{năm}-{6 ký tự}` và bảo đảm không trùng trong database.</summary>
public sealed class BookingCodeGenerator(
    IBookingRepository bookingRepository,
    IIdGenerator idGenerator,
    IClock clock)
{
    public async Task<string> NextAsync(CancellationToken cancellationToken = default)
    {
        var year = LocalTime.TodayLocal(clock.UtcNow).Year;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var suffix = idGenerator.NewId().Replace("-", string.Empty)[..6].ToUpperInvariant();
            var candidate = $"BK-{year}-{suffix}";

            if (await bookingRepository.GetByCodeAsync(candidate, cancellationToken) is null)
            {
                return candidate;
            }
        }

        throw new DomainRuleException(
            ErrorCodes.ValidationError,
            "Không sinh được mã booking duy nhất, vui lòng thử lại.");
    }
}
