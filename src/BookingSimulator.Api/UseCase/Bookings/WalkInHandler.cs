using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

public sealed record WalkInCommand(
    string RoomCode,
    string? BranchCode,
    string GuestName,
    int? GuestCount,
    DateOnly CheckOutDate,
    string? Note,
    BookingExtras? Extras = null);

/// <summary>
/// Walk-in: tạo booking nguồn `WALK_IN` và nhận phòng ngay trong một transaction.
/// Bất kỳ điều kiện nào thất bại thì không tạo booking và không tạo sự kiện.
/// </summary>
public sealed class WalkInHandler(
    IRoomRepository roomRepository,
    IBookingRepository bookingRepository,
    IBookingEventRepository bookingEventRepository,
    OutboundEventFactory outboundEventFactory,
    BookingCodeGenerator bookingCodeGenerator,
    IRoomRateProvider roomRateProvider,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-021</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-120</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-125</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-129</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-022</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-023</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-130</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-134</summary>
    public Task<BookingActionResult> ExecuteAsync(
        WalkInCommand command,
        CancellationToken cancellationToken = default)
    {
        return unitOfWork.ExecuteSerializableAsync(async token =>
        {
            var now = clock.UtcNow;
            var today = LocalTime.TodayLocal(now);
            var branchCode = string.IsNullOrWhiteSpace(command.BranchCode)
                ? HotelDefaults.BranchCode
                : command.BranchCode.Trim();

            var room = await roomRepository.GetByCodeAsync(branchCode, command.RoomCode.Trim(), token)
                ?? throw new DomainRuleException(
                    ErrorCodes.RoomNotFound,
                    $"Không tìm thấy phòng {command.RoomCode} tại chi nhánh {branchCode}.");

            var extras = command.Extras ?? new BookingExtras();
            if (extras.RoomTypeCode is { } sentType
                && !string.Equals(sentType.Trim(), room.RoomTypeCode, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainRuleException(
                    ErrorCodes.ValidationError,
                    "Trường roomTypeCode không hợp lệ: phải khớp loại phòng của phòng đã chọn.");
            }

            var info = BookingInputValidator.Validate(
                extras.ToRaw(command.GuestName, command.GuestCount, command.Note),
                BookingInputMode.WalkIn);

            if (command.CheckOutDate <= today)
            {
                throw new DomainRuleException(
                    ErrorCodes.InvalidDateRange,
                    "Ngày trả dự kiến phải sau ngày hôm nay.");
            }

            if (!room.CanHost(info.GuestCount))
            {
                throw new DomainRuleException(
                    ErrorCodes.GuestCountExceedsCapacity,
                    $"Phòng {room.RoomCode} chỉ nhận tối đa {room.Capacity} khách.");
            }

            if (room.IsBlocked)
            {
                throw new DomainRuleException(
                    ErrorCodes.RoomBlocked,
                    $"Phòng {room.RoomCode} đang bị block.");
            }

            if (room.Status == RoomStatus.MAINTENANCE)
            {
                // REQ-114: phòng bảo trì không nhận walk-in.
                throw new DomainRuleException(
                    ErrorCodes.RoomNotReady,
                    $"Phòng {room.RoomCode} đang bảo trì, chưa sẵn sàng đón khách.");
            }

            if (room.Status != RoomStatus.READY)
            {
                throw new DomainRuleException(
                    ErrorCodes.RoomNotReady,
                    $"Phòng {room.RoomCode} đang ở trạng thái {room.Status}, chưa sẵn sàng đón khách.");
            }

            if (await bookingRepository.HasOverlapAsync(room.RoomId, today, command.CheckOutDate, null, token))
            {
                throw new DomainRuleException(
                    ErrorCodes.BookingOverlap,
                    $"Khoảng thời gian đã có booking trên phòng {room.RoomCode}.");
            }

            var nights = command.CheckOutDate.DayNumber - today.DayNumber;
            var nightlyRate = roomRateProvider.GetNightlyRate(room.RoomTypeCode);
            var expectedTotal = nightlyRate * nights;
            BookingInputValidator.ValidateDeposit(info.DepositAmount, expectedTotal);

            var bookingCode = await bookingCodeGenerator.NextAsync(token);
            var booking = Booking.Create(
                bookingCode,
                room.RoomId,
                info.GuestName,
                info.GuestCount,
                today,
                command.CheckOutDate,
                BookingSource.WALK_IN,
                info.Note,
                now);
            booking.ApplyInformation(info.ToBookingInformation(nightlyRate, expectedTotal));

            await bookingRepository.AddAsync(booking, token);
            await unitOfWork.SaveChangesAsync(token);

            booking.CheckIn(now);
            room.Occupy(booking.BookingId, now);

            var outbound = outboundEventFactory.Create(BookingEventType.CHECK_IN, now, booking, room);
            await bookingEventRepository.AddAsync(outbound, token);
            await unitOfWork.SaveChangesAsync(token);

            return new BookingActionResult(
                booking.BookingCode,
                room.RoomCode,
                booking.Status,
                room.Status,
                room.TurnoverNo,
                now,
                false,
                outbound.EventId,
                outbound.Status);
        }, cancellationToken);
    }
}
