using System.ComponentModel.DataAnnotations;
using BookingSimulator.Api.Interface.Filters;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Sync;
using Microsoft.AspNetCore.Mvc;

namespace BookingSimulator.Api.Interface.Controllers;

public sealed record SyncResultBody(
    [Required(ErrorMessage = "Thiếu kết quả.")] SyncStatus? Outcome,
    string? ErrorCode,
    string? Message);

public sealed record RoomPushBody(IReadOnlyList<RoomPushItem?>? Rooms);

/// <summary>
/// API dành cho HotelOps: đẩy danh sách phòng, lấy các yêu cầu đang chờ rồi báo kết quả. Xác thực bằng khóa đồng
/// bộ trong header <c>X-Booking-Sync-Key</c>. Mọi lời gọi do HotelOps khởi xướng; Simulator không gọi ngược lại.
/// </summary>
[ApiController]
[Route("api/sync")]
[ServiceFilter(typeof(SyncKeyFilter))]
public sealed class SyncController(
    SyncRequestService requests,
    RoomSnapshotService rooms) : ControllerBase
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-216</summary>
    [HttpPut("rooms")]
    public IActionResult PushRooms(RoomPushBody body)
    {
        rooms.Replace(body.Rooms);
        return NoContent();
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-212</summary>
    [HttpGet("requests")]
    public SyncRequestList List([FromQuery] SyncStatus? status) => requests.List(status);

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-213</summary>
    [HttpPut("requests/{requestId:guid}/result")]
    public IActionResult Report(Guid requestId, SyncResultBody body)
    {
        requests.Report(requestId, body.Outcome, body.ErrorCode, body.Message);
        return NoContent();
    }
}
