using System.Text.Json;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

public sealed record HotelOpsStatusView(
    IntegrationMode Mode,
    string HotelOpsBaseUrl,
    bool HasApiKey,
    DateTime? LastAttemptAt,
    DateTime? LastSuccessAt,
    string? LastError,
    IReadOnlyList<HotelOpsBranch> Branches,
    IReadOnlyList<string> Warnings);

/// <summary>Một thao tác gửi HotelOps; không kèm dữ liệu khách, API Key.</summary>
public sealed record HotelOpsOperationView(
    Guid OperationId,
    HotelOpsOperationKind Kind,
    HotelOpsOperationStatus Status,
    string? BookingCode,
    string BranchCode,
    string RoomCode,
    string? TargetRoomCode,
    string? LastError,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<HotelOpsStep> Steps);

/// <summary>Theo dõi kết nối HotelOps và lịch sử thao tác đã gửi.</summary>
public sealed class HotelOpsMonitor(
    IHotelOpsGateway gateway,
    IIntegrationSettingRepository settingRepository,
    IHotelOpsOperationRepository operationRepository,
    HotelOpsSyncService syncService,
    HotelOpsSyncState state,
    HotelOpsGate gate)
{
    private const int RecentOperations = 100;

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-193</summary>
    public async Task<HotelOpsStatusView> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var setting = await settingRepository.GetAsync(cancellationToken);
        var current = state.Current;

        return new HotelOpsStatusView(
            setting?.Mode ?? IntegrationMode.STANDALONE,
            setting?.HotelOpsBaseUrl ?? string.Empty,
            gateway.IsConfigured,
            current.LastAttemptAt,
            current.LastSuccessAt,
            current.LastError,
            current.Branches,
            current.Warnings);
    }

    /// <summary>Đồng bộ ngay theo yêu cầu người dùng.</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-188</summary>
    public async Task<HotelOpsStatusView> SyncNowAsync(CancellationToken cancellationToken = default)
    {
        var setting = await settingRepository.GetAsync(cancellationToken);
        if (setting is not { Mode: IntegrationMode.INTEGRATED, HotelOpsBaseUrl.Length: > 0 })
        {
            throw new DomainRuleException(ErrorCodes.RoomStateConflict, "Chế độ tích hợp HotelOps đang tắt.");
        }

        using (await gate.EnterAsync(cancellationToken))
        {
            await syncService.SyncAsync(setting.HotelOpsBaseUrl, cancellationToken);
        }

        return await GetStatusAsync(cancellationToken);
    }

    /// <summary>Đồng bộ định kỳ: bỏ qua khi tắt tích hợp, chưa có API Key hoặc đang có thao tác khác.</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-194</summary>
    public async Task PollAsync(CancellationToken cancellationToken = default)
    {
        var setting = await settingRepository.GetAsync(cancellationToken);
        if (setting is not { Mode: IntegrationMode.INTEGRATED, HotelOpsBaseUrl.Length: > 0 } || !gateway.IsConfigured)
        {
            return;
        }

        using var entered = gate.TryEnter();
        if (entered is not null)
        {
            await syncService.SyncAsync(setting.HotelOpsBaseUrl, cancellationToken);
        }
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-193</summary>
    public async Task<IReadOnlyList<HotelOpsOperationView>> ListOperationsAsync(
        CancellationToken cancellationToken = default)
    {
        var operations = await operationRepository.ListRecentAsync(RecentOperations, cancellationToken);

        return operations
            .Select(operation => new HotelOpsOperationView(
                operation.OperationId,
                operation.Kind,
                operation.Status,
                operation.BookingCode,
                operation.BranchCode,
                operation.RoomCode,
                operation.TargetRoomCode,
                operation.LastError,
                operation.CreatedAt,
                operation.UpdatedAt,
                JsonSerializer.Deserialize<List<HotelOpsStep>>(operation.StepsJson) ?? []))
            .ToList();
    }
}
