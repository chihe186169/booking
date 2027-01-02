using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Rooms;

/// <summary>
/// Một phòng trong lần HotelOps đẩy. Các trường bắt buộc để nullable để báo được chính xác trường nào thiếu
/// thay vì để framework trả lỗi chung.
/// </summary>
public sealed record RoomPushItem(
    long? RoomId,
    long? BranchId,
    string? BranchCode,
    string? BranchName,
    string? Code,
    string? OperationalStatus,
    string? Readiness,
    bool? IsBlocked,
    string? RowVersion,
    string? Floor,
    int? FloorNumber,
    string? RoomTypeCode,
    string? RoomTypeName,
    int? Capacity,
    string? CleaningStatus);

/// <param name="StaleAfter">Không nhận được danh sách phòng mới trong chừng này thì coi là cũ và khóa mọi thao tác.</param>
/// <param name="Delay">
/// Độ trễ đồng bộ mô phỏng, theo cả hai chiều: danh sách phòng HotelOps đẩy chỉ hiển thị sau chừng này, và HotelOps
/// chỉ thấy một yêu cầu của Booking sau chừng này.
/// </param>
public sealed record RoomSyncPolicy(TimeSpan StaleAfter, TimeSpan Delay);

/// <summary>Phần HotelOps gọi vào để đẩy toàn bộ danh sách phòng sang Simulator.</summary>
public sealed class RoomSnapshotService(IRoomSnapshotStore store)
{
    public const int MaxRooms = 5000;
    private const int MaxCodeLength = 100;
    private const int MaxTextLength = 200;

    /// <summary>
    /// Thay toàn bộ danh sách phòng. Sai ở bất kỳ phòng nào thì không đổi gì: Simulator giữ nguyên lần đẩy trước.
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-216
    /// </summary>
    public int Replace(IReadOnlyList<RoomPushItem?>? items)
    {
        if (items is null)
        {
            throw Invalid("Thiếu danh sách phòng (rooms).");
        }

        if (items.Count > MaxRooms)
        {
            throw Invalid($"Tối đa {MaxRooms} phòng mỗi lần đẩy.");
        }

        var rooms = new List<HotelOpsRoom>(items.Count);
        var seen = new HashSet<long>();
        for (var index = 0; index < items.Count; index++)
        {
            var room = ToRoom(items[index], index + 1);
            if (!seen.Add(room.State.HotelOpsRoomId))
            {
                throw Invalid($"Phòng thứ {index + 1} trùng roomId {room.State.HotelOpsRoomId}.");
            }

            rooms.Add(room);
        }

        store.Replace(rooms);

        return rooms.Count;
    }

    private static HotelOpsRoom ToRoom(RoomPushItem? item, int position)
    {
        if (item is null)
        {
            throw Invalid($"Phòng thứ {position} rỗng.");
        }

        if (item.RoomId is not > 0)
        {
            throw Invalid($"Phòng thứ {position} thiếu roomId hợp lệ.");
        }

        var branchCode = Required(item.BranchCode, "branchCode", position, MaxCodeLength);
        var code = Required(item.Code, "code", position, MaxCodeLength);
        var operationalStatus = Required(item.OperationalStatus, "operationalStatus", position, MaxCodeLength);
        var readiness = Required(item.Readiness, "readiness", position, MaxCodeLength);
        var rowVersion = Required(item.RowVersion, "rowVersion", position, MaxTextLength);
        if (item.Capacity < 0 || item.FloorNumber < 0)
        {
            throw Invalid($"Phòng thứ {position} có capacity hoặc floorNumber âm.");
        }

        var state = new HotelOpsRoomState(
            item.RoomId.Value,
            item.BranchId ?? 0,
            branchCode,
            Optional(item.BranchName, "branchName", position) ?? branchCode,
            code,
            item.FloorNumber ?? 0,
            Optional(item.Floor, "floor", position) ?? string.Empty,
            Optional(item.RoomTypeCode, "roomTypeCode", position) ?? string.Empty,
            Optional(item.RoomTypeName, "roomTypeName", position) ?? string.Empty,
            item.Capacity ?? 0,
            RoomStatusMapper.MapStatus(operationalStatus, readiness),
            item.IsBlocked ?? false,
            Optional(item.CleaningStatus, "cleaningStatus", position),
            RoomStatusMapper.SecondaryReadiness(operationalStatus, readiness));

        return new HotelOpsRoom(state, rowVersion);
    }

    private static string Required(string? value, string field, int position, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Invalid($"Phòng thứ {position} thiếu {field}.");
        }

        var trimmed = value.Trim();

        return trimmed.Length <= maxLength ? trimmed : throw Invalid($"Phòng thứ {position}: {field} quá dài.");
    }

    private static string? Optional(string? value, string field, int position)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        return trimmed.Length <= MaxTextLength ? trimmed : throw Invalid($"Phòng thứ {position}: {field} quá dài.");
    }

    private static DomainRuleException Invalid(string message) => new(ErrorCodes.ValidationError, message);
}
