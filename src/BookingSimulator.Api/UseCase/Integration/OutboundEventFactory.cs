using System.Text.Json;
using System.Text.Json.Serialization;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

/// <summary>Payload outbound theo Integration Contract §10.2.</summary>
public sealed record OutboundEventPayload(
    string SchemaVersion,
    string EventId,
    string EventType,
    DateTime OccurredAt,
    string BranchCode,
    string BookingCode,
    string RoomCode,
    string? SourceRoomCode,
    string? TargetRoomCode,
    RoomStatus RoomStatus,
    int TurnoverNo,
    SourceRoomCondition? SourceRoomCondition,
    string? Reason);

/// <summary>
/// Tạo bản ghi sự kiện gửi HotelOps với `eventId` mới; `eventId` được giữ nguyên khi gửi lại.
/// </summary>
public sealed class OutboundEventFactory(IIdGenerator idGenerator)
{
    private static readonly JsonSerializerOptions PayloadOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter() },
    };

    public const string SchemaVersion = "1.1";

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-105</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-137</summary>
    public BookingEvent Create(
        BookingEventType eventType,
        DateTime occurredAt,
        Booking booking,
        Room room,
        string? sourceRoomCode = null,
        string? targetRoomCode = null,
        SourceRoomCondition? sourceRoomCondition = null,
        string? reason = null)
    {
        var eventId = idGenerator.NewId();

        var payload = new OutboundEventPayload(
            SchemaVersion,
            eventId,
            eventType.ToString(),
            occurredAt,
            room.BranchCode,
            booking.BookingCode,
            room.RoomCode,
            sourceRoomCode,
            targetRoomCode,
            room.Status,
            room.TurnoverNo,
            sourceRoomCondition,
            reason);

        return BookingEvent.CreateOutbound(
            eventId,
            booking.BookingId,
            eventType,
            room.RoomCode,
            room.TurnoverNo,
            JsonSerializer.Serialize(payload, PayloadOptions),
            occurredAt);
    }
}
