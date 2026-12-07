using System.Text.Json;
using System.Text.Json.Serialization;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Simulation;

public sealed record SimulatedRoomStatusResult(string EventId, string RoomCode, RoomStatus RoomStatus, int TurnoverNo);

/// <summary>
/// Mô phỏng phản hồi trạng thái phòng của HotelOps khi chạy độc lập. Kết quả luôn mang nguồn
/// `SIMULATED` và không bao giờ được coi là bằng chứng tích hợp thật.
/// </summary>
public sealed class SimulateRoomStatusHandler(
    IRoomRepository roomRepository,
    IBookingEventRepository bookingEventRepository,
    IIntegrationSettingRepository integrationSettingRepository,
    IIdGenerator idGenerator,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>Bảng chuyển trạng thái mô phỏng SPEC §5.5; trạng thái không có trong bảng không mô phỏng được.</summary>
    private static readonly Dictionary<RoomStatus, RoomStatus[]> AllowedTransitions = new()
    {
        [RoomStatus.DIRTY] = [RoomStatus.CLEANING, RoomStatus.INSPECTION, RoomStatus.READY, RoomStatus.MAINTENANCE],
        [RoomStatus.CLEANING] = [RoomStatus.CLEANING, RoomStatus.INSPECTION, RoomStatus.READY, RoomStatus.MAINTENANCE],
        [RoomStatus.INSPECTION] =
            [RoomStatus.CLEANING, RoomStatus.INSPECTION, RoomStatus.READY, RoomStatus.DIRTY, RoomStatus.MAINTENANCE],
        [RoomStatus.MAINTENANCE] =
            [RoomStatus.DIRTY, RoomStatus.CLEANING, RoomStatus.INSPECTION, RoomStatus.READY, RoomStatus.OUT_OF_SERVICE],
        [RoomStatus.READY] = [RoomStatus.MAINTENANCE],
        [RoomStatus.RESERVED] = [RoomStatus.MAINTENANCE],
    };

    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-070</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-073</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-074</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-079</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-108</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-109</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-110</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-111</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-114</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-115</summary>
    public Task<SimulatedRoomStatusResult> ExecuteAsync(
        string roomCode,
        RoomStatus roomStatus,
        bool maintenanceResolved = false,
        CancellationToken cancellationToken = default)
    {
        return unitOfWork.ExecuteSerializableAsync(async token =>
        {
            var setting = await integrationSettingRepository.GetAsync(token);
            if (setting is null || setting.Mode != IntegrationMode.STANDALONE)
            {
                throw new DomainRuleException(
                    ErrorCodes.DeliveryStateInvalid,
                    "Đang ở chế độ INTEGRATED: không áp dụng phản hồi mô phỏng vào trạng thái phòng thật.");
            }

            var room = await roomRepository.GetByCodeAsync(HotelDefaults.BranchCode, roomCode, token)
                ?? throw new DomainRuleException(ErrorCodes.RoomNotFound, $"Không có phòng {roomCode}.");

            if (room.IsFromHotelOps)
            {
                throw new DomainRuleException(
                    ErrorCodes.RoomStateConflict,
                    $"Phòng {room.RoomCode} thuộc HotelOps; mô phỏng không ghi đè dữ liệu này.");
            }

            if (room.Status == RoomStatus.OCCUPIED)
            {
                throw new DomainRuleException(
                    ErrorCodes.ValidationError,
                    $"Phòng {room.RoomCode} đang có khách lưu trú; không mô phỏng trạng thái cho phòng OCCUPIED.");
            }

            if (!AllowedTransitions.TryGetValue(room.Status, out var allowed) || !allowed.Contains(roomStatus))
            {
                throw new DomainRuleException(
                    ErrorCodes.ValidationError,
                    $"Không mô phỏng được chuyển phòng {room.RoomCode} từ {room.Status} sang {roomStatus}.");
            }

            if (roomStatus == RoomStatus.READY && room.IsBlocked)
            {
                throw new DomainRuleException(
                    ErrorCodes.ReadyConditionNotMet,
                    $"Phòng {room.RoomCode} đang bị block nên không thể READY.");
            }

            if (roomStatus == RoomStatus.READY && room.Status == RoomStatus.MAINTENANCE && !maintenanceResolved)
            {
                throw new DomainRuleException(
                    ErrorCodes.ReadyConditionNotMet,
                    $"Phòng {room.RoomCode} đang bảo trì; cần xác nhận maintenanceResolved = true trước khi READY.");
            }

            var now = clock.UtcNow;
            var eventId = idGenerator.NewId();
            room.ApplySimulatedStatus(roomStatus, now);

            var isReady = roomStatus == RoomStatus.READY;
            var payload = JsonSerializer.Serialize(new
            {
                schemaVersion = OutboundEventFactory.SchemaVersion,
                eventId,
                occurredAt = now,
                branchCode = room.BranchCode,
                roomCode = room.RoomCode,
                roomStatus,
                turnoverNo = room.TurnoverNo,
                cleaningCompleted = roomStatus != RoomStatus.CLEANING,
                inspectionResult = isReady ? InspectionResult.PASSED : InspectionResult.NOT_APPLICABLE,
                blocked = room.IsBlocked,
                hasOpenIssue = roomStatus == RoomStatus.MAINTENANCE,
                simulated = true,
            }, PayloadOptions);

            await bookingEventRepository.AddAsync(
                BookingEvent.CreateInbound(
                    eventId,
                    room.RoomCode,
                    room.TurnoverNo,
                    now,
                    StatusSource.SIMULATED,
                    payload,
                    DeliveryStatus.RECEIVED,
                    null,
                    now),
                token);
            await unitOfWork.SaveChangesAsync(token);

            return new SimulatedRoomStatusResult(eventId, room.RoomCode, room.Status, room.TurnoverNo);
        }, cancellationToken);
    }
}
