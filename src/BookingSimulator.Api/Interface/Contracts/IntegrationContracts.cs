using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Integration;

namespace BookingSimulator.Api.Interface.Contracts;

public sealed record IntegrationEventItemResponse(
    string EventId,
    BookingEventType EventType,
    EventDirection Direction,
    StatusSource Source,
    string RoomCode,
    int TurnoverNo,
    DateTime OccurredAt,
    DeliveryStatus Status,
    int Attempts,
    DateTime? LastAttemptAt,
    string? LastError,
    bool CanRetry);

public sealed record IntegrationEventListResponse(
    IReadOnlyList<IntegrationEventItemResponse> Items,
    int Total);

public sealed record IntegrationEventDetailResponse(
    IntegrationEventItemResponse Event,
    JsonElement Payload,
    IReadOnlyDictionary<string, string> FieldClassification);

public sealed record RetryEventResponse(
    string EventId,
    DeliveryStatus Status,
    string? LastError);

public static class IntegrationMapper
{
    public static IntegrationEventItemResponse ToItemResponse(this BookingEvent evt) => new(
        evt.EventId,
        evt.EventType,
        evt.Direction,
        evt.Source,
        evt.RoomCode,
        evt.TurnoverNo,
        evt.OccurredAt,
        evt.Status,
        evt.Attempts,
        evt.LastAttemptAt,
        evt.LastError,
        evt.CanRetry);

    public static IntegrationEventListResponse ToResponse(this IReadOnlyList<BookingEvent> events) => new(
        events.Select(ToItemResponse).ToList(),
        events.Count);

    public static IntegrationEventDetailResponse ToDetailResponse(this BookingEvent evt)
    {
        using var document = JsonDocument.Parse(evt.Payload);

        return new IntegrationEventDetailResponse(
            evt.ToItemResponse(),
            document.RootElement.Clone(),
            PayloadFieldClassification.For(evt.Direction));
    }
}

/// <summary>Payload HotelOps gửi theo SPEC §10.3.</summary>
public sealed class InboundRoomStatusRequest
{
    [Required(ErrorMessage = "schemaVersion là bắt buộc.")]
    [RegularExpression(@"^1\.[01]$", ErrorMessage = "schemaVersion phải là \"1.0\" hoặc \"1.1\".")]
    public string? SchemaVersion { get; init; }

    [Required(ErrorMessage = "eventId là bắt buộc.")]
    [StringLength(64, MinimumLength = 1)]
    public string? EventId { get; init; }

    [Required(ErrorMessage = "occurredAt là bắt buộc.")]
    public DateTime? OccurredAt { get; init; }

    [Required(ErrorMessage = "branchCode là bắt buộc.")]
    [StringLength(20, MinimumLength = 1)]
    public string? BranchCode { get; init; }

    [Required(ErrorMessage = "roomCode là bắt buộc.")]
    [StringLength(20, MinimumLength = 1)]
    public string? RoomCode { get; init; }

    [Required(ErrorMessage = "roomStatus là bắt buộc.")]
    public RoomStatus? RoomStatus { get; init; }

    [Required(ErrorMessage = "turnoverNo là bắt buộc.")]
    [Range(1, int.MaxValue, ErrorMessage = "turnoverNo phải lớn hơn 0.")]
    public int? TurnoverNo { get; init; }

    [Required(ErrorMessage = "cleaningCompleted là bắt buộc.")]
    public bool? CleaningCompleted { get; init; }

    [Required(ErrorMessage = "inspectionResult là bắt buộc.")]
    public InspectionResult? InspectionResult { get; init; }

    [Required(ErrorMessage = "blocked là bắt buộc.")]
    public bool? Blocked { get; init; }

    [Required(ErrorMessage = "hasOpenIssue là bắt buộc.")]
    public bool? HasOpenIssue { get; init; }

    public InboundRoomStatusCommand ToCommand(string payloadJson) => new(
        EventId!,
        DateTime.SpecifyKind(OccurredAt!.Value.ToUniversalTime(), DateTimeKind.Utc),
        BranchCode!,
        RoomCode!,
        RoomStatus!.Value,
        TurnoverNo!.Value,
        CleaningCompleted!.Value,
        InspectionResult!.Value,
        Blocked!.Value,
        HasOpenIssue!.Value,
        payloadJson);
}

public sealed record InboundRoomStatusResponse(
    bool Accepted,
    bool Applied,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Duplicate);