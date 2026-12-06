using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Simulation;

/// <summary>
/// Reset chỉ tác động database Simulator: xóa booking và bản ghi trao đổi, đưa phòng về seed,
/// giữ nguyên phòng có trạng thái nhận từ HotelOps. Không gửi bất kỳ lệnh nào tới HotelOps.
/// </summary>
public sealed class ResetSimulationHandler(
    ISimulationResetStore resetStore,
    IIntegrationSettingRepository integrationSettingRepository)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-082</summary>
    public Task<ResetScope> PreviewAsync(CancellationToken cancellationToken = default) =>
        resetStore.PreviewAsync(cancellationToken);

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-081</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-083</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-084</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-085</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-097</summary>
    public async Task<ResetScope> ExecuteAsync(bool confirm, CancellationToken cancellationToken = default)
    {
        var setting = await integrationSettingRepository.GetAsync(cancellationToken);
        if (setting?.Mode == IntegrationMode.INTEGRATED)
        {
            throw new DomainRuleException(
                ErrorCodes.ResetNotAllowed,
                "Không reset khi đang ở Integrated Mode. Chuyển sang Standalone Mode trước. Dữ liệu được giữ nguyên.");
        }

        if (!confirm)
        {
            throw new DomainRuleException(
                ErrorCodes.ResetConfirmationRequired,
                "Cần xác nhận tường minh (confirm = true) trước khi reset. Dữ liệu được giữ nguyên.");
        }

        return await resetStore.ResetAsync(cancellationToken);
    }
}
