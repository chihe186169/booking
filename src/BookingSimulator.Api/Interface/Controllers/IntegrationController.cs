using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using System.Text.Json;
using System.Text.Json.Serialization;
using BookingSimulator.Api.Interface.Contracts;
using BookingSimulator.Api.Interface.Filters;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Integration;
using Microsoft.AspNetCore.Mvc;

namespace BookingSimulator.Api.Interface.Controllers;

[ApiController]
[Route("api/integration")]
public sealed class IntegrationController(
    IntegrationDataQuery integrationDataQuery,
    ApplyInboundRoomStatusHandler applyInboundRoomStatusHandler,
    HotelOpsMonitor hotelOpsMonitor,
    BookingCommandService bookingCommandService) : ControllerBase
{
    private static readonly JsonSerializerOptions PayloadJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-075</summary>
    [HttpGet("events")]
    [ProducesResponseType(typeof(IntegrationEventListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<IntegrationEventListResponse>> ListEvents(
        [FromQuery] EventDirection? direction,
        [FromQuery] DeliveryStatus? status,
        CancellationToken cancellationToken)
    {
        var events = await integrationDataQuery.ListAsync(
            new IntegrationEventFilter(direction, status),
            cancellationToken);

        return Ok(events.ToResponse());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-076</summary>
    [HttpGet("events/{eventId}")]
    [ProducesResponseType(typeof(IntegrationEventDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<IntegrationEventDetailResponse>> GetEvent(
        string eventId,
        [FromQuery] EventDirection? direction,
        CancellationToken cancellationToken)
    {
        var evt = await integrationDataQuery.GetAsync(eventId, direction, cancellationToken);

        return Ok(evt.ToDetailResponse());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-193</summary>
    [HttpGet("hotelops/status")]
    public async Task<ActionResult<HotelOpsStatusView>> GetHotelOpsStatus(CancellationToken cancellationToken) =>
        Ok(await hotelOpsMonitor.GetStatusAsync(cancellationToken));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-188</summary>
    [HttpPost("hotelops/sync")]
    public async Task<ActionResult<HotelOpsStatusView>> SyncHotelOps(CancellationToken cancellationToken) =>
        Ok(await hotelOpsMonitor.SyncNowAsync(cancellationToken));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-193</summary>
    [HttpGet("operations")]
    public async Task<ActionResult<IReadOnlyList<HotelOpsOperationView>>> ListOperations(
        CancellationToken cancellationToken) =>
        Ok(await hotelOpsMonitor.ListOperationsAsync(cancellationToken));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-190</summary>
    [HttpPost("operations/{operationId:guid}/resume")]
    public async Task<IActionResult> ResumeOperation(Guid operationId)
    {
        await bookingCommandService.ResumeAsync(operationId, CancellationToken.None);

        return NoContent();
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-190</summary>
    [HttpPost("operations/{operationId:guid}/abandon")]
    public async Task<IActionResult> AbandonOperation(Guid operationId, [FromBody] ResetRequest request)
    {
        if (!request.Confirm)
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "Cần xác nhận đã đối chiếu trên HotelOps (confirm = true).");
        }

        await bookingCommandService.AbandonAsync(operationId, CancellationToken.None);

        return NoContent();
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-054</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-071</summary>
    [HttpPost("room-status")]
    [ApiKeyAuthentication]
    [ProducesResponseType(typeof(InboundRoomStatusResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<InboundRoomStatusResponse>> ReceiveRoomStatus(
        [FromBody] InboundRoomStatusRequest request,
        CancellationToken cancellationToken)
    {
        var payloadJson = JsonSerializer.Serialize(request, PayloadJsonOptions);
        var result = await applyInboundRoomStatusHandler.ExecuteAsync(
            request.ToCommand(payloadJson),
            CancellationToken.None);

        return Ok(new InboundRoomStatusResponse(true, result.Applied, result.Duplicate ? true : null));
    }
}
