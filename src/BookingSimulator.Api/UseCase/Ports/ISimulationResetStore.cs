namespace BookingSimulator.Api.UseCase.Ports;

/// <summary>Số bản ghi sẽ bị xóa hoặc đã bị xóa khi reset, cùng các phòng giữ nguyên.</summary>
public sealed record ResetScope(
    int Bookings,
    int BookingEvents,
    int RoomMoveHistories,
    int InboundReceipts,
    IReadOnlyList<string> PreservedHotelOpsRoomCodes);

/// <summary>Thao tác reset chỉ trên database Simulator.</summary>
public interface ISimulationResetStore
{
    Task<ResetScope> PreviewAsync(CancellationToken cancellationToken = default);

    /// <summary>Xóa dữ liệu mô phỏng và đưa phòng về seed trong một transaction.</summary>
    Task<ResetScope> ResetAsync(CancellationToken cancellationToken = default);
}
