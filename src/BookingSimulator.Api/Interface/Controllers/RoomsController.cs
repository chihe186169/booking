using System.ComponentModel.DataAnnotations;
using BookingSimulator.Api.UseCase.Rooms;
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
    public Task<RoomBoard> Get(CancellationToken cancellationToken) => board.GetAsync(cancellationToken);

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-210</summary>
    [HttpPost("{roomId:long}/actions")]
    public async Task<IActionResult> Act(long roomId, RoomActionBody body, CancellationToken cancellationToken)
    {
        await actions.ExecuteAsync(roomId, body.Action!.Value, body.RowVersion!, cancellationToken);
        return NoContent();
    }
}
