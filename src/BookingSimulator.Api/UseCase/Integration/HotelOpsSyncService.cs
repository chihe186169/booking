using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

/// <summary>
/// Đưa chi nhánh, tầng, loại phòng và trạng thái phòng của HotelOps về database của Simulator, ánh xạ bằng
/// ID HotelOps. Chỉ thêm và cập nhật; không xóa dữ liệu. Người gọi phải đang giữ <see cref="HotelOpsGate"/>.
/// </summary>
public sealed class HotelOpsSyncService(
    IHotelOpsGateway gateway,
    IRoomRepository roomRepository,
    IBookingRepository bookingRepository,
    IHotelOpsOperationRepository operationRepository,
    IUnitOfWork unitOfWork,
    HotelOpsSyncState state,
    IClock clock)
{
    private const int CodeMaxLength = 16;

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-185</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-187</summary>
    public async Task<HotelOpsSyncStatus> SyncAsync(string baseUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            var snapshot = await gateway.ReadSnapshotAsync(baseUrl, cancellationToken);
            var warnings = new List<string>(snapshot.Problems);
            warnings.AddRange(await ApplyAsync(snapshot.Rooms, cancellationToken));
            state.Succeeded(clock.UtcNow, snapshot.Branches, warnings);
        }
        catch (HotelOpsUnavailableException exception)
        {
            state.Failed(clock.UtcNow, exception.Message);
        }

        return state.Current;
    }

    /// <summary>
    /// Áp các phòng đã đọc. Phòng đang có thao tác chưa rõ kết quả được giữ nguyên để hoàn tất đúng được.
    /// </summary>
    public async Task<IReadOnlyList<string>> ApplyAsync(
        IReadOnlyList<HotelOpsRoom> remoteRooms,
        CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var warnings = new List<string>();
        var unresolved = await operationRepository.ListUnresolvedAsync(cancellationToken);
        var mapped = (await roomRepository.ListMappedForUpdateAsync(cancellationToken))
            .ToDictionary(room => room.HotelOpsRoomId!.Value);

        foreach (var remote in remoteRooms)
        {
            var incoming = remote.State;
            if (incoming.BranchCode.Length > CodeMaxLength
                || incoming.RoomCode.Length > CodeMaxLength
                || incoming.RoomTypeCode.Length > CodeMaxLength)
            {
                warnings.Add($"Bỏ qua phòng {incoming.BranchCode}/{incoming.RoomCode}: mã dài hơn {CodeMaxLength} ký tự.");
                continue;
            }

            if (mapped.TryGetValue(incoming.HotelOpsRoomId, out var room))
            {
                if (!unresolved.Any(operation => operation.Involves(room.RoomId)))
                {
                    room.ApplyHotelOpsState(incoming, now);
                }

                continue;
            }

            if (await roomRepository.GetByCodeAsync(incoming.BranchCode, incoming.RoomCode, cancellationToken)
                is not null)
            {
                warnings.Add(
                    $"Bỏ qua phòng {incoming.BranchCode}/{incoming.RoomCode}: trùng mã với phòng riêng của Simulator.");
                continue;
            }

            await roomRepository.AddAsync(Room.CreateFromHotelOps(incoming, now), cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        warnings.AddRange(await FindMismatchesAsync(mapped.Values, cancellationToken));

        return warnings;
    }

    /// <summary>Booking đang lưu trú mà HotelOps không còn coi phòng là có khách: cần người kiểm tra.</summary>
    private async Task<IReadOnlyList<string>> FindMismatchesAsync(
        IEnumerable<Room> rooms,
        CancellationToken cancellationToken)
    {
        var freeRooms = rooms.Where(room => room.Status != RoomStatus.OCCUPIED).ToDictionary(room => room.RoomId);
        var bookings = await bookingRepository.ListAsync(cancellationToken);

        return bookings
            .Where(booking => booking.Status == BookingStatus.IN_HOUSE && freeRooms.ContainsKey(booking.RoomId))
            .Select(booking =>
                $"Booking {booking.BookingCode} đang lưu trú nhưng HotelOps báo phòng "
                + $"{freeRooms[booking.RoomId].RoomCode} là {freeRooms[booking.RoomId].Status}. "
                + "Nếu khách đã trả phòng, mở booking và chọn \"Đóng booking đã trả trên HotelOps\".")
            .ToList();
    }
}
