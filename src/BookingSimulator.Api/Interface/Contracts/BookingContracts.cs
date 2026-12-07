using System.ComponentModel.DataAnnotations;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Bookings;

namespace BookingSimulator.Api.Interface.Contracts;

public sealed record CreateReservationRequest : IValidatableObject
{
    [Required(ErrorMessage = "RoomCode là bắt buộc.")]
    [MaxLength(20, ErrorMessage = "RoomCode tối đa 20 ký tự.")]
    public string RoomCode { get; init; } = string.Empty;

    [MaxLength(20, ErrorMessage = "BranchCode tối đa 20 ký tự.")]
    public string? BranchCode { get; init; }

    [Required(ErrorMessage = "GuestName là bắt buộc.")]
    [MaxLength(200, ErrorMessage = "GuestName tối đa 200 ký tự.")]
    public string GuestName { get; init; } = string.Empty;

    /// <summary>Tùy chọn; nếu gửi phải bằng AdultCount + ChildCount.</summary>
    public int? GuestCount { get; init; }

    public DateOnly CheckInDate { get; init; }

    public DateOnly CheckOutDate { get; init; }

    [MaxLength(500, ErrorMessage = "Note tối đa 500 ký tự.")]
    public string? Note { get; init; }

    [MaxLength(5, ErrorMessage = "ExpectedArrivalTime phải theo định dạng HH:mm.")]
    public string? ExpectedArrivalTime { get; init; }

    [MaxLength(20, ErrorMessage = "GuestPhone tối đa 20 ký tự.")]
    public string? GuestPhone { get; init; }

    [MaxLength(254, ErrorMessage = "GuestEmail tối đa 254 ký tự.")]
    public string? GuestEmail { get; init; }

    [MaxLength(30, ErrorMessage = "GuestIdNumber tối đa 30 ký tự.")]
    public string? GuestIdNumber { get; init; }

    [MaxLength(20, ErrorMessage = "BookingChannel tối đa 20 ký tự.")]
    public string? BookingChannel { get; init; }

    [MaxLength(50, ErrorMessage = "OtaReference tối đa 50 ký tự.")]
    public string? OtaReference { get; init; }

    public int? AdultCount { get; init; }

    public int? ChildCount { get; init; }

    [MaxLength(5, ErrorMessage = "ExpectedDepartureTime phải theo định dạng HH:mm.")]
    public string? ExpectedDepartureTime { get; init; }

    public decimal? DepositAmount { get; init; }

    [MaxLength(20, ErrorMessage = "RoomTypeCode tối đa 20 ký tự.")]
    public string? RoomTypeCode { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckInDate == default)
        {
            yield return new ValidationResult(
                "CheckInDate là bắt buộc.",
                [nameof(CheckInDate)]);
        }

        if (CheckOutDate == default)
        {
            yield return new ValidationResult(
                "CheckOutDate là bắt buộc.",
                [nameof(CheckOutDate)]);
        }
    }

    public CreateReservationCommand ToCommand() => new(
        RoomCode.Trim(),
        string.IsNullOrWhiteSpace(BranchCode) ? null : BranchCode.Trim(),
        GuestName,
        GuestCount,
        CheckInDate,
        CheckOutDate,
        Note,
        new BookingExtras(
            GuestPhone,
            GuestEmail,
            GuestIdNumber,
            BookingChannel,
            OtaReference,
            AdultCount,
            ChildCount,
            ExpectedArrivalTime,
            ExpectedDepartureTime,
            DepositAmount,
            RoomTypeCode));
}

public sealed record WalkInRequest : IValidatableObject
{
    [Required(ErrorMessage = "RoomCode là bắt buộc.")]
    [MaxLength(20, ErrorMessage = "RoomCode tối đa 20 ký tự.")]
    public string RoomCode { get; init; } = string.Empty;

    [MaxLength(20, ErrorMessage = "BranchCode tối đa 20 ký tự.")]
    public string? BranchCode { get; init; }

    [Required(ErrorMessage = "GuestName là bắt buộc.")]
    [MaxLength(200, ErrorMessage = "GuestName tối đa 200 ký tự.")]
    public string GuestName { get; init; } = string.Empty;

    public DateOnly CheckOutDate { get; init; }

    [MaxLength(500, ErrorMessage = "Note tối đa 500 ký tự.")]
    public string? Note { get; init; }

    [MaxLength(20, ErrorMessage = "GuestPhone tối đa 20 ký tự.")]
    public string? GuestPhone { get; init; }

    [MaxLength(254, ErrorMessage = "GuestEmail tối đa 254 ký tự.")]
    public string? GuestEmail { get; init; }

    [MaxLength(30, ErrorMessage = "GuestIdNumber tối đa 30 ký tự.")]
    public string? GuestIdNumber { get; init; }

    [MaxLength(20, ErrorMessage = "BookingChannel tối đa 20 ký tự.")]
    public string? BookingChannel { get; init; }

    [MaxLength(50, ErrorMessage = "OtaReference tối đa 50 ký tự.")]
    public string? OtaReference { get; init; }

    public int? AdultCount { get; init; }

    public int? ChildCount { get; init; }

    [MaxLength(5, ErrorMessage = "ExpectedDepartureTime phải theo định dạng HH:mm.")]
    public string? ExpectedDepartureTime { get; init; }

    public decimal? DepositAmount { get; init; }

    [MaxLength(20, ErrorMessage = "RoomTypeCode tối đa 20 ký tự.")]
    public string? RoomTypeCode { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckOutDate == default)
        {
            yield return new ValidationResult(
                "CheckOutDate là bắt buộc.",
                [nameof(CheckOutDate)]);
        }
    }

    public WalkInCommand ToCommand() => new(
        RoomCode.Trim(),
        string.IsNullOrWhiteSpace(BranchCode) ? null : BranchCode.Trim(),
        GuestName,
        null,
        CheckOutDate,
        Note,
        new BookingExtras(
            GuestPhone,
            GuestEmail,
            GuestIdNumber,
            BookingChannel,
            OtaReference,
            AdultCount,
            ChildCount,
            null,
            ExpectedDepartureTime,
            DepositAmount,
            RoomTypeCode));
}

public sealed record CheckInRequest
{
    [MaxLength(30, ErrorMessage = "GuestIdNumber tối đa 30 ký tự.")]
    public string? GuestIdNumber { get; init; }

    [MaxLength(20, ErrorMessage = "GuestPhone tối đa 20 ký tự.")]
    public string? GuestPhone { get; init; }

    public CheckInSupplement ToSupplement() => new(GuestIdNumber, GuestPhone);
}

public sealed record BookingActionResponse(
    string BookingCode,
    string RoomCode,
    BookingStatus Status,
    RoomStatus RoomStatus,
    int TurnoverNo,
    DateTime? OccurredAt,
    bool Idempotent,
    string? OutboundEventId,
    DeliveryStatus? OutboundStatus,
    string? SourceRoomCode,
    string? OutboundError);

public sealed record RoomMoveRequest
{
    [Required(ErrorMessage = "TargetRoomCode là bắt buộc.")]
    [MaxLength(20, ErrorMessage = "TargetRoomCode tối đa 20 ký tự.")]
    public string TargetRoomCode { get; init; } = string.Empty;

    [Required(ErrorMessage = "SourceRoomCondition là bắt buộc.")]
    public SourceRoomCondition? SourceRoomCondition { get; init; }

    public bool UnusedConfirmed { get; init; }

    [MaxLength(500, ErrorMessage = "Reason tối đa 500 ký tự.")]
    public string? Reason { get; init; }
}

public sealed record ReservationResponse(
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
    string? OutboundError);

public sealed record BookingRoomResponse(
    int RoomId,
    string RoomCode,
    string BranchCode,
    int Floor,
    string RoomTypeCode,
    string? BranchName = null,
    string? FloorName = null,
    string? RoomTypeName = null);

public sealed record BookingListItemResponse(
    int BookingId,
    string BookingCode,
    string GuestName,
    int GuestCount,
    DateOnly CheckInDate,
    DateOnly CheckOutDate,
    BookingStatus Status,
    BookingSource Source,
    string? Note,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    BookingRoomResponse Room);

public sealed record BookingEventResponse(
    string EventId,
    BookingEventType EventType,
    EventDirection Direction,
    DeliveryStatus Status,
    int Attempts,
    DateTime CreatedAt,
    DateTime? LastAttemptAt,
    string? LastError);

public sealed record RoomMoveResponse(
    int FromRoomId,
    string? FromRoomCode,
    int ToRoomId,
    string? ToRoomCode,
    DateTime MovedAt,
    SourceRoomCondition? SourceRoomCondition,
    RoomStatus? SourceStatusAfter,
    string? Reason);

public sealed record BookingInformationResponse(
    string? GuestPhone,
    string? GuestEmail,
    string? GuestIdMasked,
    bool HasGuestId,
    BookingChannel? BookingChannel,
    string? OtaReference,
    int AdultCount,
    int ChildCount,
    string? ExpectedArrivalTime,
    string? ExpectedDepartureTime,
    decimal? NightlyRate,
    int Nights,
    decimal? ExpectedTotal,
    decimal? DepositAmount,
    DateTime? ActualCheckInAt);

public sealed record BookingDetailResponse(
    BookingListItemResponse Booking,
    BookingInformationResponse Information,
    IReadOnlyList<BookingEventResponse> Events,
    IReadOnlyList<RoomMoveResponse> RoomMoves);

public sealed record BookingFilterResponse(
    BookingStatus? Status,
    string? SearchText,
    string? RoomCode);

public sealed record BookingListResponse(
    IReadOnlyList<BookingListItemResponse> Items,
    int Total,
    BookingFilterResponse AppliedFilter);

public static class BookingMapper
{
    public static ReservationResponse ToResponse(this ReservationResult result) => new(
        result.BookingId,
        result.BookingCode,
        result.RoomId,
        result.RoomCode,
        result.Status,
        result.Source,
        result.CheckInDate,
        result.CheckOutDate,
        result.RoomStatus,
        result.TurnoverNo,
        result.CreatedAt,
        result.OutboundEventId,
        result.OutboundStatus,
        result.OutboundError);

    public static BookingListResponse ToResponse(this BookingListResult result) => new(
        result.Items.Select(ToResponse).ToList(),
        result.Total,
        new BookingFilterResponse(
            result.AppliedFilter.Status,
            result.AppliedFilter.SearchText,
            result.AppliedFilter.RoomCode));

    public static BookingDetailResponse ToResponse(this BookingDetail detail) => new(
        ToResponse(detail.Booking),
        new BookingInformationResponse(
            detail.Information.GuestPhone,
            detail.Information.GuestEmail,
            detail.Information.GuestIdMasked,
            detail.Information.HasGuestId,
            detail.Information.BookingChannel,
            detail.Information.OtaReference,
            detail.Information.AdultCount,
            detail.Information.ChildCount,
            detail.Information.ExpectedArrivalTime?.ToString("HH:mm"),
            detail.Information.ExpectedDepartureTime?.ToString("HH:mm"),
            detail.Information.NightlyRate,
            detail.Information.Nights,
            detail.Information.ExpectedTotal,
            detail.Information.DepositAmount,
            detail.Information.ActualCheckInAt),
        detail.Events.Select(evt => new BookingEventResponse(
            evt.EventId,
            evt.EventType,
            evt.Direction,
            evt.Status,
            evt.Attempts,
            evt.CreatedAt,
            evt.LastAttemptAt,
            evt.LastError)).ToList(),
        detail.RoomMoves.Select(move => new RoomMoveResponse(
            move.FromRoomId,
            move.FromRoomCode,
            move.ToRoomId,
            move.ToRoomCode,
            move.MovedAt,
            move.SourceRoomCondition,
            move.SourceStatusAfter,
            move.Reason)).ToList());

    public static BookingActionResponse ToResponse(this BookingActionResult result) => new(
        result.BookingCode,
        result.RoomCode,
        result.Status,
        result.RoomStatus,
        result.TurnoverNo,
        result.OccurredAt,
        result.Idempotent,
        result.OutboundEventId,
        result.OutboundStatus,
        result.SourceRoomCode,
        result.OutboundError);

    private static BookingListItemResponse ToResponse(BookingListItem item) => new(
        item.BookingId,
        item.BookingCode,
        item.GuestName,
        item.GuestCount,
        item.CheckInDate,
        item.CheckOutDate,
        item.Status,
        item.Source,
        item.Note,
        item.CreatedAt,
        item.UpdatedAt,
        new BookingRoomResponse(
            item.Room.RoomId,
            item.Room.RoomCode,
            item.Room.BranchCode,
            item.Room.Floor,
            item.Room.RoomTypeCode,
            item.Room.BranchName,
            item.Room.FloorName,
            item.Room.RoomTypeName));
}
