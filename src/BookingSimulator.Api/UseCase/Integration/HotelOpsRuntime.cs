using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

/// <summary>
/// Cho phép đúng một luồng đọc/ghi HotelOps tại một thời điểm: thao tác của người dùng và đồng bộ định kỳ
/// không chồng lên nhau.
/// </summary>
public sealed class HotelOpsGate
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);
        return new Releaser(_semaphore);
    }

    /// <summary>Null nghĩa là đang bận.</summary>
    public IDisposable? TryEnter() => _semaphore.Wait(0) ? new Releaser(_semaphore) : null;

    private sealed class Releaser(SemaphoreSlim semaphore) : IDisposable
    {
        public void Dispose() => semaphore.Release();
    }
}

public sealed record HotelOpsSyncStatus(
    DateTime? LastAttemptAt,
    DateTime? LastSuccessAt,
    string? LastError,
    IReadOnlyList<HotelOpsBranch> Branches,
    IReadOnlyList<string> Warnings);

/// <summary>Kết quả lần đồng bộ gần nhất, giữ trong bộ nhớ để giao diện hiển thị.</summary>
public sealed class HotelOpsSyncState
{
    private volatile HotelOpsSyncStatus _current = new(null, null, null, [], []);

    public HotelOpsSyncStatus Current => _current;

    public void Succeeded(DateTime now, IReadOnlyList<HotelOpsBranch> branches, IReadOnlyList<string> warnings) =>
        _current = new HotelOpsSyncStatus(now, now, null, branches, warnings);

    public void Failed(DateTime now, string error) =>
        _current = _current with { LastAttemptAt = now, LastError = error };

    /// <summary>Lần đồng bộ gần nhất thành công và chi nhánh còn hoạt động trên HotelOps.</summary>
    public bool IsOperable(string branchCode) =>
        _current.LastError is null && _current.Branches.Any(branch => branch.Code == branchCode);
}
