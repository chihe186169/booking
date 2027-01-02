using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;

namespace BookingSimulator.Api.Infra.Sync;

/// <summary>
/// Giữ các lần đẩy gần đây trong bộ nhớ tiến trình: không database, mất khi API khởi động lại. Chỉ giữ lần đang hiển
/// thị và các lần mới hơn nó; mỗi lần đẩy là bất biến nên người đọc không bao giờ thấy một lần đẩy dở dang.
/// </summary>
public sealed class InMemoryRoomSnapshotStore(TimeProvider clock, RoomSyncPolicy policy) : IRoomSnapshotStore
{
    private readonly object gate = new();
    private readonly List<RoomSnapshot> snapshots = [];

    public RoomSnapshotView? View()
    {
        lock (gate)
        {
            if (snapshots.Count == 0)
            {
                return null;
            }

            Trim();

            return new RoomSnapshotView(snapshots[ShownIndex()], snapshots[^1].ReceivedAt);
        }
    }

    public void Replace(IReadOnlyList<HotelOpsRoom> rooms)
    {
        lock (gate)
        {
            snapshots.Add(new RoomSnapshot(clock.GetUtcNow(), rooms));
            Trim();
        }
    }

    /// <summary>Lần mới nhất đã nhận từ <c>Delay</c> trở lên; chưa có lần nào đủ lâu thì lấy lần cũ nhất.</summary>
    private int ShownIndex()
    {
        var shownBefore = clock.GetUtcNow() - policy.Delay;
        for (var i = snapshots.Count - 1; i >= 0; i--)
        {
            if (snapshots[i].ReceivedAt <= shownBefore)
            {
                return i;
            }
        }

        return 0;
    }

    private void Trim() => snapshots.RemoveRange(0, ShownIndex());
}
