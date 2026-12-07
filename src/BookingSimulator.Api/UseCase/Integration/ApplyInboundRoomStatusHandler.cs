using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

public sealed record InboundRoomStatusCommand(
    string EventId,
    DateTime OccurredAt,
    string BranchCode,
    string RoomCode,
    RoomStatus RoomStatus,
    int TurnoverNo,
    bool CleaningCompleted,
    InspectionResult InspectionResult,
    bool Blocked,
    bool HasOpenIssue,
    string PayloadJson);

public sealed record InboundRoomStatusResult(bool Applied, bool Duplicate);

/// <summary>
/// Nhận trạng thái phòng do HotelOps gửi. Mọi lần nhận (áp dụng hoặc từ chối) đều được ghi thành
/// bản ghi inbound để màn hình Integration Data hiển thị; từ chối không thay đổi trạng thái phòng.
/// </summary>
public sealed class ApplyInboundRoomStatusHandler(
    IRoomRepository roomRepository,
    IInboundReceiptRepository inboundReceiptRepository,
    IBookingEventRepository bookingEventRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    private static readonly RoomStatus[] AcceptedStatuses =
    [
        RoomStatus.DIRTY,
        RoomStatus.CLEANING,
        RoomStatus.INSPECTION,
        RoomStatus.READY,
        RoomStatus.OUT_OF_SERVICE,
        RoomStatus.MAINTENANCE,
    ];

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-107</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-055</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-056</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-057</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-058</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-059</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-066</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-067</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-068</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-093</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-094</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-095</summary>
    public async Task<InboundRoomStatusResult> ExecuteAsync(
        InboundRoomStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!AcceptedStatuses.Contains(command.RoomStatus))
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                $"roomStatus phải thuộc {string.Join(" | ", AcceptedStatuses)}.");
        }

        var outcome = await unitOfWork.ExecuteSerializableAsync(async token =>
        {
            var now = clock.UtcNow;
            var existing = await bookingEventRepository.GetByEventIdAsync(
                command.EventId, EventDirection.INBOUND, token);

            if (await inboundReceiptRepository.ExistsAsync(command.EventId, token)
                || existing?.Status == DeliveryStatus.RECEIVED)
            {
                return Outcome.DuplicateResult;
            }

            var room = await roomRepository.GetByCodeAsync(command.BranchCode, command.RoomCode, token);
            var latestApplied = room is null
                ? null
                : await bookingEventRepository.GetLatestAppliedInboundAsync(room.RoomCode, command.TurnoverNo, token);
            var rejection = Validate(command, room, latestApplied);

            if (rejection is null)
            {
                // AS-07: phòng RESERVED đang giữ cho booking nhận READY thì giữ nguyên hold.
                var keepsHold = room!.Status == RoomStatus.RESERVED
                    && room.CurrentBookingId is not null
                    && command.RoomStatus == RoomStatus.READY;
                if (keepsHold)
                {
                    room.ApplyHotelOpsStatus(
                        RoomStatus.RESERVED, Math.Max(command.TurnoverNo, room.TurnoverNo), command.Blocked, now);
                }
                else
                {
                    if (room.Status == RoomStatus.RESERVED)
                    {
                        room.DetachBooking();
                    }

                    // AS-01: giá trị nhận từ HotelOps không làm giảm bộ đếm cục bộ.
                    room.ApplyHotelOpsStatus(
                        command.RoomStatus,
                        Math.Max(command.TurnoverNo, room.TurnoverNo),
                        command.Blocked,
                        now);
                }
                await inboundReceiptRepository.AddAsync(
                    InboundReceipt.Create(
                        command.EventId,
                        command.RoomCode,
                        command.TurnoverNo,
                        command.RoomStatus,
                        command.InspectionResult,
                        now),
                    token);
            }

            var status = rejection is null ? DeliveryStatus.RECEIVED : DeliveryStatus.REJECTED;
            var error = rejection is null ? null : $"{rejection.ErrorCode}: {rejection.Message}";

            if (existing is null)
            {
                await bookingEventRepository.AddAsync(
                    BookingEvent.CreateInbound(
                        command.EventId,
                        command.RoomCode,
                        command.TurnoverNo,
                        command.OccurredAt,
                        StatusSource.HOTELOPS,
                        command.PayloadJson,
                        status,
                        error,
                        now),
                    token);
            }
            else
            {
                existing.RecordInboundResult(status, command.PayloadJson, error, now);
            }

            await unitOfWork.SaveChangesAsync(token);
            return rejection is null ? Outcome.AppliedResult : new Outcome(false, false, rejection);
        }, cancellationToken);

        // Bản ghi từ chối đã được commit; lỗi được trả về sau để HotelOps nhận đúng mã.
        if (outcome.Rejection is { } failure)
        {
            throw failure;
        }

        return new InboundRoomStatusResult(outcome.Applied, outcome.Duplicate);
    }

    private static DomainRuleException? Validate(
        InboundRoomStatusCommand command,
        Room? room,
        BookingEvent? latestApplied)
    {
        if (room is null)
        {
            return new DomainRuleException(
                ErrorCodes.RoomNotFound,
                $"Không có phòng {command.RoomCode} thuộc chi nhánh {command.BranchCode}.");
        }

        if (room.IsFromHotelOps)
        {
            return new DomainRuleException(
                ErrorCodes.RoomStateConflict,
                $"Phòng {room.RoomCode} đồng bộ trực tiếp từ HotelOps, không nhận trạng thái đẩy vào.");
        }

        if (command.TurnoverNo < room.TurnoverNo)
        {
            return new DomainRuleException(
                ErrorCodes.StaleTurnover,
                $"turnoverNo {command.TurnoverNo} nhỏ hơn giá trị đang lưu {room.TurnoverNo} của phòng {room.RoomCode}.");
        }

        // AS-08: occurredAt đã chuẩn hóa UTC; chỉ từ chối khi sớm hơn hẳn, bằng nhau xử lý theo thứ tự đến.
        if (latestApplied is not null && command.OccurredAt < latestApplied.OccurredAt)
        {
            return new DomainRuleException(
                ErrorCodes.StaleEvent,
                $"occurredAt {command.OccurredAt:O} sớm hơn cập nhật đã áp dụng {latestApplied.OccurredAt:O} của phòng {room.RoomCode} turnover {command.TurnoverNo}.");
        }

        // AS-07: không ghi đè phòng đang có khách; cờ blocked nhận về được giữ trong bản ghi REJECTED.
        if (room.Status == RoomStatus.OCCUPIED)
        {
            return new DomainRuleException(
                ErrorCodes.RoomStateConflict,
                $"Phòng {room.RoomCode} đang OCCUPIED, không áp dụng {command.RoomStatus}. Cảnh báo nhận về: blocked = {command.Blocked.ToString().ToLowerInvariant()}, hasOpenIssue = {command.HasOpenIssue.ToString().ToLowerInvariant()}.");
        }

        var readyConditionsMet = command.CleaningCompleted
            && command.InspectionResult == InspectionResult.PASSED
            && !command.Blocked
            && !command.HasOpenIssue;

        if (command.RoomStatus == RoomStatus.READY && !readyConditionsMet)
        {
            return new DomainRuleException(
                ErrorCodes.ReadyConditionNotMet,
                "READY cần cleaningCompleted = true, inspectionResult = PASSED, blocked = false và hasOpenIssue = false.");
        }

        return null;
    }

    private sealed record Outcome(bool Applied, bool Duplicate, DomainRuleException? Rejection)
    {
        public static readonly Outcome AppliedResult = new(true, false, null);
        public static readonly Outcome DuplicateResult = new(false, true, null);
    }
}
