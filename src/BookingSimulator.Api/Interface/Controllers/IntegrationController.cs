using BookingSimulator.Api.Domain.Enums;
using System.Text.Json;
using System.Text.Json.Serialization;
using BookingSimulator.Api.Interface.Contracts;
using BookingSimulator.Api.Interface.Filters;
using BookingSimulator.Api.UseCase.Integration;
using Microsoft.AspNetCore.Mvc;

namespace BookingSimulator.Api.Interface.Controllers;

[ApiController]
[Route("api/integration")]
public sealed class IntegrationController(
    IntegrationDataQuery integrationDataQuery,
    RetryOutboundEventHandler retryOutboundEventHandler,
    ApplyInboundRoomStatusHandler applyInboundRoomStatusHandler) : ControllerBase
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

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-077</summary>
    [HttpPost("events/{eventId}/retry")]
    [ProducesResponseType(typeof(RetryEventResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<RetryEventResponse>> RetryEvent(
        string eventId,
        CancellationToken cancellationToken)
    {
        var outcome = await retryOutboundEventHandler.ExecuteAsync(eventId, CancellationToken.None);

        return Ok(new RetryEventResponse(eventId, outcome.Status, outcome.Error));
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