using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Sync;

namespace BookingSimulator.Api.Infra.Sync;

/// <summary>
/// Giữ yêu cầu trong bộ nhớ tiến trình: không database, mất khi API khởi động lại. Chỉ bỏ bớt các yêu cầu
/// đã có kết quả; yêu cầu đang chờ không bao giờ bị xóa.
/// </summary>
public sealed class InMemorySyncRequestStore(TimeProvider clock) : ISyncRequestStore
{
    public const int MaxResolvedKept = 500;

    private readonly object gate = new();
    private readonly List<SyncRequest> requests = [];

    public SyncRequest? TrySubmit(long roomId, RoomAction action, string rowVersion)
    {
        lock (gate)
        {
            if (requests.Any(request => request.RoomId == roomId && request.Status == SyncStatus.PENDING_SYNC))
            {
                return null;
            }

            var created = new SyncRequest(
                Guid.NewGuid(), roomId, action, rowVersion, SyncStatus.PENDING_SYNC, clock.GetUtcNow(), null, null, null);
            requests.Add(created);

            return created;
        }
    }

    public IReadOnlyList<SyncRequest> List(SyncStatus? status)
    {
        lock (gate)
        {
            return [.. requests.Where(request => status is null || request.Status == status)];
        }
    }

    public IReadOnlyDictionary<long, SyncRequest> LatestByRoom()
    {
        lock (gate)
        {
            // Danh sách theo thứ tự tạo nên bản ghi sau ghi đè bản ghi trước.
            var latest = new Dictionary<long, SyncRequest>();
            foreach (var request in requests)
            {
                latest[request.RoomId] = request;
            }

            return latest;
        }
    }

    public SyncResolution Resolve(Guid requestId, SyncStatus outcome, string? errorCode, string? message)
    {
        lock (gate)
        {
            var index = requests.FindIndex(request => request.RequestId == requestId);
            if (index < 0)
            {
                return new SyncResolution(SyncResolveKind.NotFound, null);
            }

            var current = requests[index];
            if (current.Status != SyncStatus.PENDING_SYNC)
            {
                return new SyncResolution(
                    current.Status == outcome ? SyncResolveKind.AlreadyResolved : SyncResolveKind.Conflict,
                    current);
            }

            var resolved = current with
            {
                Status = outcome,
                ResolvedAt = clock.GetUtcNow(),
                ErrorCode = errorCode,
                Message = message,
            };
            requests[index] = resolved;
            DropOldestResolved();

            return new SyncResolution(SyncResolveKind.Resolved, resolved);
        }
    }

    private void DropOldestResolved()
    {
        var excess = requests.Count(request => request.Status != SyncStatus.PENDING_SYNC) - MaxResolvedKept;
        for (var i = 0; i < requests.Count && excess > 0; )
        {
            if (requests[i].Status != SyncStatus.PENDING_SYNC)
            {
                requests.RemoveAt(i);
                excess--;
            }
            else
            {
                i++;
            }
        }
    }
}
