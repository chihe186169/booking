using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

public sealed record CreateReservationCommand(
    string RoomCode,
    string? BranchCode,
    string GuestName,
    int? GuestCount,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    string? Note,
    BookingExtras? Extras = null);

public sealed record ReservationResult(
    int BookingId,
    string BookingCode,
    int RoomId,
    string RoomCode,
    BookingStatus Status,
    BookingSource Source,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    RoomStatus RoomStatus,
    int TurnoverNo,
    DateTime CreatedAt,
    string OutboundEventId,
    DeliveryStatus OutboundStatus,
    string? OutboundError = null);

/// <summary>
/// Tạo reservation: kiểm tra khoảng ngày, sức chứa, chồng lấn; reservation tương lai không đổi
/// trạng thái phòng. Sinh sự kiện `RESERVATION` cho pipeline outbound.
/// </summary>
public sealed class CreateReservationHandler(
    IRoomRepository roomRepository,
    IBookingRepository bookingRepository,
    IBookingEventRepository bookingEventRepository,
    OutboundEventFactory outboundEventFactory,
    BookingCodeGenerator bookingCodeGenerator,
    IRoomRateProvider roomRateProvider,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-114</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-117</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-125</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-126</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-127</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-008</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-009</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-010</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-011</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-012</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-013</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-014</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-086</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-087</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-088</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-089</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-134</summary>
    public Task<ReservationResult> ExecuteAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        return unitOfWork.ExecuteSerializableAsync(async token =>
        {
            var now = clock.UtcNow;
            var branchCode = string.IsNullOrWhiteSpace(command.BranchCode)
                ? HotelDefaults.BranchCode
                : command.BranchCode.Trim();

            var room = await roomRepository.GetByCodeAsync(branchCode, command.RoomCode.Trim(), token)
                ?? throw new DomainRuleException(
                    ErrorCodes.RoomNotFound,
                    $"Không tìm thấy phòng {command.RoomCode} tại chi nhánh {branchCode}.");

            if (command.CheckOutDate <= command.CheckInDate)
            {
                throw new DomainRuleException(
                    ErrorCodes.InvalidDateRange,
                    "Ngày trả dự kiến phải sau ngày nhận dự kiến.");
            }

            var today = LocalTime.TodayLocal(now);
            if (command.CheckInDate < today)
            {
                throw new DomainRuleException(
                    ErrorCodes.InvalidDateRange,
                    "Ngày nhận dự kiến không được trước ngày hiện tại.");
            }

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
                BookingInputMode.Reservation);

            if (!room.CanHost(info.GuestCount))
            {
                throw new DomainRuleException(
                    ErrorCodes.GuestCountExceedsCapacity,
                    $"Phòng {room.RoomCode} chỉ nhận tối đa {room.Capacity} khách.");
            }

            if (room.Status == RoomStatus.MAINTENANCE)
            {
                throw new DomainRuleException(
                    ErrorCodes.RoomBlocked,
                    $"Phòng {room.RoomCode} đang bảo trì, không nhận reservation.");
            }

            if (!room.IsSellable)
            {
                throw new DomainRuleException(
                    ErrorCodes.RoomBlocked,
                    $"Phòng {room.RoomCode} đang bị block hoặc ngoài hoạt động.");
            }

            if (await bookingRepository.HasOverlapAsync(
                    room.RoomId,
                    command.CheckInDate,
                    command.CheckOutDate,
                    null,
                    token))
            {
                throw new DomainRuleException(
                    ErrorCodes.BookingOverlap,
                    $"Khoảng thời gian đã có booking trên phòng {room.RoomCode}.");
            }

            var nights = command.CheckOutDate.DayNumber - command.CheckInDate.DayNumber;
            var nightlyRate = roomRateProvider.GetNightlyRate(room.RoomTypeCode);
            var expectedTotal = nightlyRate * nights;
            BookingInputValidator.ValidateDeposit(info.DepositAmount, expectedTotal);

            var bookingCode = await bookingCodeGenerator.NextAsync(token);
            var booking = Booking.Create(
                bookingCode,
                room.RoomId,
                info.GuestName,
                info.GuestCount,
                command.CheckInDate,
                command.CheckOutDate,
                BookingSource.RESERVATION,
                info.Note,
                now);
            booking.ApplyInformation(info.ToBookingInformation(nightlyRate, expectedTotal));

            await bookingRepository.AddAsync(booking, token);
            await unitOfWork.SaveChangesAsync(token);

            // HD-01: chỉ reservation hôm nay trên phòng đủ điều kiện mới giữ phòng; tương lai không đổi phòng.
            if (command.CheckInDate == today && room.CanBeHeld)
            {
                room.Reserve(booking.BookingId, now);
            }

            var outbound = outboundEventFactory.Create(
                BookingEventType.RESERVATION,
                now,
                booking,
                room);
            await bookingEventRepository.AddAsync(outbound, token);
            await unitOfWork.SaveChangesAsync(token);

            return new ReservationResult(
                booking.BookingId,
                booking.BookingCode,
                room.RoomId,
                room.RoomCode,
                booking.Status,
                booking.Source,
                booking.CheckInDate,
                booking.CheckOutDate,
                room.Status,
                room.TurnoverNo,
                booking.CreatedAt,
                outbound.EventId,
                outbound.Status);
        }, cancellationToken);
    }
}
