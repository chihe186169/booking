using System.ComponentModel.DataAnnotations;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Sync;
using Microsoft.AspNetCore.Mvc;

namespace BookingSimulator.Api.Interface.Controllers;

public sealed record RoomActionBody(
    [Required(ErrorMessage = "Thiếu thao tác.")] RoomAction? Action,
    [Required(ErrorMessage = "Thiếu phiên bản phòng.")] string? RowVersion);

[ApiController]
[Route("api/rooms")]
public sealed class RoomsController(RoomBoardQuery board, RoomActionHandler actions) : ControllerBase
{
    [HttpGet]
    public RoomBoard Get() => board.Get();

    /// <summary>
    /// Ghi nhận yêu cầu và trả <c>202</c>: HotelOps còn phải đồng bộ rồi mới có kết quả.
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-210
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-211
    /// </summary>
    [HttpPost("{roomId:long}/actions")]
    public ActionResult<SyncRequest> Act(long roomId, RoomActionBody body) =>
        Accepted(actions.Execute(roomId, body.Action!.Value, body.RowVersion!));
}
