using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

/// <summary>
/// Chuyển phòng cho khách đang lưu trú: phòng nguồn theo `sourceRoomCondition` + turnover tăng, phòng đích `OCCUPIED`,
/// ghi lịch sử và một sự kiện `ROOM_MOVE` mang mã phòng nguồn/đích.
/// </summary>
public sealed class RoomMoveHandler(
    IBookingRepository bookingRepository,
    IRoomRepository roomRepository,
    IBookingEventRepository bookingEventRepository,
    IRoomMoveHistoryRepository roomMoveHistoryRepository,
    IIntegrationSettingRepository integrationSettingRepository,
    OutboundEventFactory outboundEventFactory,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public const int ReasonMaxLength = 500;

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-031</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-032</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-033</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-034</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-035</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-036</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-037</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-038</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-039</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-100</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-101</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-102</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-105</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-135</summary>
    public Task<BookingActionResult> ExecuteAsync(
        string bookingCode,
        string targetRoomCode,
        SourceRoomCondition? sourceRoomCondition,
        bool unusedConfirmed = false,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var condition = ValidateCondition(sourceRoomCondition, unusedConfirmed, reason);
        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        return unitOfWork.ExecuteSerializableAsync(async token =>
        {
            var now = clock.UtcNow;
            var (booking, source) = await BookingLookup.GetWithRoomAsync(
                bookingRepository, roomRepository, bookingCode, token);

            var target = await roomRepository.GetByCodeAsync(source.BranchCode, targetRoomCode.Trim(), token)
                ?? throw new DomainRuleException(
                    ErrorCodes.RoomNotFound,
                    $"Không tìm thấy phòng {targetRoomCode} tại chi nhánh {source.BranchCode}.");

            if (booking.Status == BookingStatus.IN_HOUSE && booking.RoomId == target.RoomId)
            {
                // REQ-039: booking đã ở phòng đích → idempotent.
                return await BookingActionResult.IdempotentAsync(
                    bookingEventRepository, booking, target, BookingEventType.ROOM_MOVE, token);
            }

            if (booking.Status != BookingStatus.IN_HOUSE)
            {
                throw new DomainRuleException(
                    ErrorCodes.BookingStatusInvalid,
                    $"Booking {booking.BookingCode} ở trạng thái {booking.Status}, chỉ chuyển phòng cho khách đang lưu trú.");
            }

            await EnsureTargetAcceptsAsync(booking, target, token);

            var setting = await integrationSettingRepository.GetAsync(token);
            var sourceStatusAfter = SourceStatusAfter(condition, setting?.Mode, source.IsBlocked);

            source.ReleaseAfterMove(sourceStatusAfter, now);
            booking.MoveTo(target.RoomId, now);
            target.Occupy(booking.BookingId, now);

            await roomMoveHistoryRepository.AddAsync(
                RoomMoveHistory.Create(
                    booking.BookingId, source.RoomId, target.RoomId, now, condition, sourceStatusAfter, trimmedReason),
                token);

            // Payload gắn với phòng nguồn (trạng thái sau chuyển, turnover sau khi tăng) để HotelOps xử lý phòng nguồn.
            var outbound = outboundEventFactory.Create(
                BookingEventType.ROOM_MOVE,
                now,
                booking,
                source,
                source.RoomCode,
                target.RoomCode,
                condition,
                trimmedReason);
            await bookingEventRepository.AddAsync(outbound, token);
            await unitOfWork.SaveChangesAsync(token);

            return BookingActionResult.Applied(booking, target, outbound, now, source.RoomCode);
        }, cancellationToken);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-100</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-101</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-102</summary>
    private static SourceRoomCondition ValidateCondition(
        SourceRoomCondition? sourceRoomCondition, bool unusedConfirmed, string? reason)
    {
        if (sourceRoomCondition is not { } condition || !Enum.IsDefined(condition))
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "sourceRoomCondition là bắt buộc: UNUSED_CONFIRMED, INSPECTION_REQUIRED, USED hoặc MAINTENANCE_REQUIRED.");
        }

        if (reason is not null && reason.Trim().Length > ReasonMaxLength)
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                $"Mô tả lý do tối đa {ReasonMaxLength} ký tự.");
        }

        if (condition == SourceRoomCondition.UNUSED_CONFIRMED && !unusedConfirmed)
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "Cần xác nhận phòng nguồn chưa sử dụng (unusedConfirmed = true).");
        }

        if (condition == SourceRoomCondition.MAINTENANCE_REQUIRED && string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "Cần mô tả lý do bảo trì phòng nguồn.");
        }

        return condition;
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-035</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-103</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-104</summary>
    private static RoomStatus SourceStatusAfter(SourceRoomCondition condition, IntegrationMode? mode, bool sourceBlocked) =>
        condition switch
        {
            // READY chỉ ở Standalone khi phòng không bị block; Integrated chờ HotelOps xác nhận READY.
            SourceRoomCondition.UNUSED_CONFIRMED => mode == IntegrationMode.STANDALONE && !sourceBlocked
                ? RoomStatus.READY
                : RoomStatus.INSPECTION,
            SourceRoomCondition.USED => RoomStatus.DIRTY,
            SourceRoomCondition.MAINTENANCE_REQUIRED => RoomStatus.MAINTENANCE,
            _ => RoomStatus.INSPECTION,
        };

    private async Task EnsureTargetAcceptsAsync(Booking booking, Room target, CancellationToken token)
    {
        if (!target.CanHost(booking.GuestCount))
        {
            throw new DomainRuleException(
                ErrorCodes.GuestCountExceedsCapacity,
                $"Phòng {target.RoomCode} chỉ nhận tối đa {target.Capacity} khách.");
        }

        if (target.IsBlocked)
        {
            throw new DomainRuleException(
                ErrorCodes.RoomBlocked,
                $"Phòng {target.RoomCode} đang bị block.");
        }

        if (target.Status == RoomStatus.MAINTENANCE)
        {
            throw new DomainRuleException(
                ErrorCodes.RoomNotReady,
                $"Phòng {target.RoomCode} đang bảo trì, không thể chọn làm phòng đích.");
        }

        if (target.Status != RoomStatus.READY)
        {
            throw new DomainRuleException(
                ErrorCodes.RoomNotReady,
                $"Phòng {target.RoomCode} đang ở trạng thái {target.Status}, chưa sẵn sàng đón khách.");
        }

        if (await bookingRepository.HasOverlapAsync(
                target.RoomId, booking.CheckInDate, booking.CheckOutDate, booking.BookingId, token))
        {
            throw new DomainRuleException(
                ErrorCodes.BookingOverlap,
                $"Phòng {target.RoomCode} đã có booking giao với thời gian lưu trú.");
        }
    }
}
