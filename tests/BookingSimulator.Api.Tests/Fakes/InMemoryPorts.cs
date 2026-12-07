using System.Reflection;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.Tests.Fakes;

/// <summary>Gán khóa chính như database sinh ra (setter private của entity).</summary>
internal static class EntityId
{
    public static void Assign<T>(T entity, string property, int value) =>
        typeof(T).GetProperty(property, BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(entity, value);
}

internal sealed class FixedClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; set; } = utcNow;
}

internal sealed class SequentialIdGenerator : IIdGenerator
{
    public string NewId() => Guid.NewGuid().ToString();
}

internal sealed class InMemoryRoomRepository : IRoomRepository
{
    public List<Room> Rooms { get; } = [];

    public Room Add(Room room)
    {
        EntityId.Assign(room, nameof(Room.RoomId), Rooms.Count + 1);
        Rooms.Add(room);
        return room;
    }

    public Task<Room?> GetByIdAsync(int roomId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Rooms.FirstOrDefault(room => room.RoomId == roomId));

    public Task<Room?> GetByCodeAsync(string branchCode, string roomCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(Rooms.FirstOrDefault(room => room.BranchCode == branchCode && room.RoomCode == roomCode));

    public Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Room>>(Rooms.ToList());

    public Task<int> CountAsync(CancellationToken cancellationToken = default) => Task.FromResult(Rooms.Count);

    public Task<IReadOnlyList<Room>> ListMappedForUpdateAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Room>>(Rooms.Where(room => room.IsFromHotelOps).ToList());

    public Task AddAsync(Room room, CancellationToken cancellationToken = default)
    {
        Add(room);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryBookingRepository : IBookingRepository
{
    public List<Booking> Bookings { get; } = [];

    public Task<Booking?> GetByIdAsync(int bookingId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Bookings.FirstOrDefault(booking => booking.BookingId == bookingId));

    public Task<Booking?> GetByCodeAsync(string bookingCode, CancellationToken cancellationToken = default) =>
        Task.FromResult(Bookings.FirstOrDefault(booking => booking.BookingCode == bookingCode));

    public Task<IReadOnlyList<Booking>> ListAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Booking>>(Bookings.OrderByDescending(booking => booking.CreatedAt).ToList());

    public Task<IReadOnlyList<Booking>> ListActiveByRoomAsync(int roomId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Booking>>(Bookings
            .Where(booking => booking.RoomId == roomId && booking.Status != BookingStatus.CANCELLED)
            .ToList());

    /// <summary>Cùng điều kiện với adapter EF: khoảng ngày giao nhau, chỉ booking RESERVED/IN_HOUSE.</summary>
    public Task<bool> HasOverlapAsync(
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        int? excludeBookingId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Bookings.Any(booking =>
            booking.RoomId == roomId
            && booking.IsActive
            && booking.CheckInDate < checkOutDate
            && booking.CheckOutDate > checkInDate
            && (excludeBookingId == null || booking.BookingId != excludeBookingId)));

    public Task AddAsync(Booking booking, CancellationToken cancellationToken = default)
    {
        EntityId.Assign(booking, nameof(Booking.BookingId), Bookings.Count + 1);
        Bookings.Add(booking);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryBookingEventRepository : IBookingEventRepository
{
    public List<BookingEvent> Events { get; } = [];

    public Task AddAsync(BookingEvent bookingEvent, CancellationToken cancellationToken = default)
    {
        EntityId.Assign(bookingEvent, nameof(BookingEvent.BookingEventId), Events.Count + 1);
        Events.Add(bookingEvent);
        return Task.CompletedTask;
    }

    public Task<BookingEvent?> GetByEventIdAsync(
        string eventId,
        EventDirection direction,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Events.FirstOrDefault(evt => evt.EventId == eventId && evt.Direction == direction));

    public Task<IReadOnlyList<BookingEvent>> ListRecentAsync(
        int take,
        EventDirection? direction = null,
        DeliveryStatus? status = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BookingEvent>>(Events
            .Where(evt => (direction == null || evt.Direction == direction) && (status == null || evt.Status == status))
            .OrderByDescending(evt => evt.CreatedAt)
            .ThenByDescending(evt => evt.BookingEventId)
            .Take(take)
            .ToList());

    public Task<BookingEvent?> GetLatestAppliedInboundAsync(
        string roomCode,
        int turnoverNo,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Events
            .Where(evt => evt.Direction == EventDirection.INBOUND && evt.Status == DeliveryStatus.RECEIVED
                && evt.RoomCode == roomCode && evt.TurnoverNo == turnoverNo)
            .OrderByDescending(evt => evt.OccurredAt)
            .FirstOrDefault());

    public Task<IReadOnlyList<BookingEvent>> ListByBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BookingEvent>>(Events.Where(evt => evt.BookingId == bookingId).ToList());
}

internal sealed class InMemoryRoomMoveHistoryRepository : IRoomMoveHistoryRepository
{
    public List<RoomMoveHistory> Moves { get; } = [];

    public Task AddAsync(RoomMoveHistory history, CancellationToken cancellationToken = default)
    {
        Moves.Add(history);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<RoomMoveHistory>> ListByBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RoomMoveHistory>>(Moves.Where(move => move.BookingId == bookingId).ToList());
}

internal sealed class InMemoryInboundReceiptRepository : IInboundReceiptRepository
{
    public List<InboundReceipt> Receipts { get; } = [];

    public Task<bool> ExistsAsync(string eventId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Receipts.Any(receipt => receipt.EventId == eventId));

    public Task AddAsync(InboundReceipt receipt, CancellationToken cancellationToken = default)
    {
        Receipts.Add(receipt);
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryIntegrationSettingRepository : IIntegrationSettingRepository
{
    public IntegrationSetting? Setting { get; set; }

    public Task<IntegrationSetting?> GetAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Setting);

    public Task AddAsync(IntegrationSetting setting, CancellationToken cancellationToken = default)
    {
        Setting = setting;
        return Task.CompletedTask;
    }
}

/// <summary>Đếm số lần lưu; transaction chạy trực tiếp vì dữ liệu nằm trong bộ nhớ.</summary>
internal sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(0);
    }

    public Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default) => operation(cancellationToken);

    /// <summary>Bộ nhớ không hoàn tác được; luồng có chạy thử được kiểm tra trên SQL Server cô lập.</summary>
    public Task<T> DryRunAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Unit test không mô phỏng chạy thử rồi hoàn tác.");

    public void DiscardChanges()
    {
    }
}
