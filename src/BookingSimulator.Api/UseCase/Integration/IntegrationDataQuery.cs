using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

public sealed record IntegrationEventFilter(EventDirection? Direction, DeliveryStatus? Status);

/// <summary>
/// Phân loại field theo SPEC §10.1: dữ liệu đã xác minh từ Report, do Simulator đề xuất,
/// hoặc thuộc Integration Contract mới.
/// </summary>
public static class PayloadFieldClassification
{
    public const string VerifiedFromReport = "VERIFIED_FROM_REPORT";
    public const string SimulatorProposed = "SIMULATOR_PROPOSED";
    public const string NewIntegrationContract = "NEW_INTEGRATION_CONTRACT";

    private static readonly IReadOnlyDictionary<string, string> Fields = new Dictionary<string, string>
    {
        ["roomCode"] = VerifiedFromReport,
        ["roomStatus"] = VerifiedFromReport,
        ["cleaningCompleted"] = VerifiedFromReport,
        ["inspectionResult"] = VerifiedFromReport,
        ["blocked"] = VerifiedFromReport,
        ["hasOpenIssue"] = VerifiedFromReport,
        ["eventId"] = SimulatorProposed,
        ["schemaVersion"] = SimulatorProposed,
        ["bookingCode"] = SimulatorProposed,
        ["turnoverNo"] = SimulatorProposed,
        ["occurredAt"] = SimulatorProposed,
        ["eventType"] = NewIntegrationContract,
        ["branchCode"] = NewIntegrationContract,
        ["sourceRoomCode"] = NewIntegrationContract,
        ["targetRoomCode"] = NewIntegrationContract,
    };

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-051</summary>
    public static IReadOnlyDictionary<string, string> For(EventDirection direction) =>
        direction == EventDirection.OUTBOUND
            ? Fields.Where(pair => pair.Key is not ("cleaningCompleted" or "inspectionResult" or "blocked" or "hasOpenIssue"))
                .ToDictionary(pair => pair.Key, pair => pair.Value)
            : Fields.Where(pair => pair.Key is not ("bookingCode" or "eventType" or "sourceRoomCode" or "targetRoomCode"))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
}

/// <summary>Đọc bản ghi trao đổi hai hướng cho màn hình Integration Data.</summary>
public sealed class IntegrationDataQuery(IBookingEventRepository bookingEventRepository)
{
    public const int MaxItems = 200;

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-075</summary>
    public Task<IReadOnlyList<BookingEvent>> ListAsync(
        IntegrationEventFilter filter,
        CancellationToken cancellationToken = default) =>
        bookingEventRepository.ListRecentAsync(MaxItems, filter.Direction, filter.Status, cancellationToken);

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-076</summary>
    public async Task<BookingEvent> GetAsync(
        string eventId,
        EventDirection? direction,
        CancellationToken cancellationToken = default)
    {
        var found = direction is { } only
            ? await bookingEventRepository.GetByEventIdAsync(eventId, only, cancellationToken)
            : await bookingEventRepository.GetByEventIdAsync(eventId, EventDirection.OUTBOUND, cancellationToken)
                ?? await bookingEventRepository.GetByEventIdAsync(eventId, EventDirection.INBOUND, cancellationToken);

        return found ?? throw new DomainRuleException(
            ErrorCodes.ValidationError,
            $"Không tìm thấy bản ghi trao đổi {eventId}.");
    }
}
