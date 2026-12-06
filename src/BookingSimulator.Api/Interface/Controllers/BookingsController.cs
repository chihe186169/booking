using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Interface.Contracts;
using BookingSimulator.Api.UseCase.Bookings;
using BookingSimulator.Api.UseCase.Integration;
using Microsoft.AspNetCore.Mvc;

namespace BookingSimulator.Api.Interface.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController(
    CreateReservationHandler createReservationHandler,
    CheckInHandler checkInHandler,
    WalkInHandler walkInHandler,
    CheckOutHandler checkOutHandler,
    RoomMoveHandler roomMoveHandler,
    CancelBookingHandler cancelBookingHandler,
    BookingQuery bookingQuery,
    DeliverOutboundEventHandler deliverOutboundEventHandler) : ControllerBase
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-024</summary>
    [HttpPost("{bookingCode}/check-out")]
    [ProducesResponseType(typeof(BookingActionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingActionResponse>> CheckOut(
        string bookingCode,
        CancellationToken cancellationToken)
    {
        var result = await checkOutHandler.ExecuteAsync(bookingCode, cancellationToken);

        return Ok(await DeliverAsync(result));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-031</summary>
    [HttpPost("{bookingCode}/room-move")]
    [ProducesResponseType(typeof(BookingActionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingActionResponse>> MoveRoom(
        string bookingCode,
        [FromBody] RoomMoveRequest request,
        CancellationToken cancellationToken)
    {
        var result = await roomMoveHandler.ExecuteAsync(
            bookingCode,
            request.TargetRoomCode,
            request.SourceRoomCondition,
            request.UnusedConfirmed,
            request.Reason,
            cancellationToken);

        return Ok(await DeliverAsync(result));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-040</summary>
    [HttpPost("{bookingCode}/cancel")]
    [ProducesResponseType(typeof(BookingActionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingActionResponse>> Cancel(
        string bookingCode,
        CancellationToken cancellationToken)
    {
        var result = await cancelBookingHandler.ExecuteAsync(bookingCode, cancellationToken);

        return Ok(await DeliverAsync(result));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-015</summary>
    [HttpPost("{bookingCode}/check-in")]
    [ProducesResponseType(typeof(BookingActionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingActionResponse>> CheckIn(
        string bookingCode,
        [FromBody] CheckInRequest? request,
        CancellationToken cancellationToken)
    {
        var result = await checkInHandler.ExecuteAsync(
            bookingCode,
            request?.ToSupplement(),
            cancellationToken);

        return Ok(await DeliverAsync(result));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-021</summary>
    [HttpPost("walk-in")]
    [ProducesResponseType(typeof(BookingActionResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookingActionResponse>> WalkIn(
        [FromBody] WalkInRequest request,
        CancellationToken cancellationToken)
    {
        var result = await walkInHandler.ExecuteAsync(request.ToCommand(), cancellationToken);

        return CreatedAtAction(
            nameof(GetBooking),
            new { bookingCode = result.BookingCode },
            await DeliverAsync(result));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-008</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ReservationResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReservationResponse>> CreateReservation(
        [FromBody] CreateReservationRequest request,
        CancellationToken cancellationToken)
    {
        var created = await createReservationHandler.ExecuteAsync(
            request.ToCommand(),
            cancellationToken);
        var outcome = await deliverOutboundEventHandler.DeliverAsync(
            created.OutboundEventId,
            CancellationToken.None);
        var result = created with { OutboundStatus = outcome.Status, OutboundError = outcome.Error };

        return CreatedAtAction(
            nameof(GetBooking),
            new { bookingCode = result.BookingCode },
            result.ToResponse());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-044</summary>
    [HttpGet]
    [ProducesResponseType(typeof(BookingListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingListResponse>> ListBookings(
        [FromQuery] BookingStatus? status,
        [FromQuery] string? search,
        [FromQuery] string? roomCode,
        CancellationToken cancellationToken)
    {
        var result = await bookingQuery.ListAsync(
            new BookingListFilter(status, search, roomCode),
            cancellationToken);

        return Ok(result.ToResponse());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-045</summary>
    [HttpGet("{bookingCode}")]
    [ProducesResponseType(typeof(BookingDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingDetailResponse>> GetBooking(
        string bookingCode,
        CancellationToken cancellationToken)
    {
        var detail = await bookingQuery.GetByCodeAsync(bookingCode, cancellationToken);

        return Ok(detail.ToResponse());
    }

    /// <summary>
    /// Gửi sự kiện vừa phát sinh sau khi nghiệp vụ đã commit; yêu cầu lặp lại (idempotent) không gửi lại.
    /// Không dùng token của request để lần gửi đã bắt đầu luôn được ghi nhận kết quả.
    /// </summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-048</summary>
    private async Task<BookingActionResponse> DeliverAsync(BookingActionResult result)
    {
        if (result.Idempotent || result.OutboundEventId is null)
        {
            return result.ToResponse();
        }

        var outcome = await deliverOutboundEventHandler.DeliverAsync(result.OutboundEventId, CancellationToken.None);

        return (result with { OutboundStatus = outcome.Status, OutboundError = outcome.Error }).ToResponse();
    }
}