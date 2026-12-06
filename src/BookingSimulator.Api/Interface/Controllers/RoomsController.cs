using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Interface.Contracts;
using BookingSimulator.Api.UseCase.Rooms;
using Microsoft.AspNetCore.Mvc;

namespace BookingSimulator.Api.Interface.Controllers;

[ApiController]
[Route("api/rooms")]
public sealed class RoomsController(RoomBoardQuery roomBoardQuery, RoomAvailabilityQuery roomAvailabilityQuery) : ControllerBase
{
    /// <summary>Room Board: danh sách phòng kèm booking hiện tại/sắp tới và hành động hợp lệ.</summary>
    [HttpGet]
    public async Task<ActionResult<RoomBoardResponse>> GetRooms(
        [FromQuery] string? search,
        [FromQuery] string? branchCode,
        [FromQuery] int? floor,
        [FromQuery] string? roomTypeCode,
        [FromQuery] RoomStatus? status,
        CancellationToken cancellationToken)
    {
        var filter = new RoomBoardFilter(search, branchCode, floor, roomTypeCode, status);
        var result = await roomBoardQuery.ExecuteAsync(filter, cancellationToken);

        return Ok(result.ToResponse());
    }

    /// <summary>Danh mục chi nhánh, loại phòng và phòng lấy từ bảng Rooms.</summary>
    [HttpGet("catalog")]
    public async Task<ActionResult<RoomCatalogResponse>> GetCatalog(CancellationToken cancellationToken) =>
        Ok((await roomAvailabilityQuery.GetCatalogAsync(cancellationToken)).ToResponse());

    /// <summary>Phòng khả dụng theo chi nhánh, loại phòng, ngày, số khách và chế độ RESERVATION | WALK_IN.</summary>
    [HttpGet("availability")]
    public async Task<ActionResult<RoomAvailabilityResponse>> GetAvailability(
        [FromQuery] string? branchCode,
        [FromQuery] string? roomTypeCode,
        [FromQuery] DateOnly? checkInDate,
        [FromQuery] DateOnly? checkOutDate,
        [FromQuery] int? guestCount,
        [FromQuery] AvailabilityMode mode,
        CancellationToken cancellationToken)
    {
        var filter = new RoomAvailabilityFilter(branchCode, roomTypeCode, checkInDate, checkOutDate, guestCount, mode);
        return Ok((await roomAvailabilityQuery.GetAvailabilityAsync(filter, cancellationToken)).ToResponse());
    }
}
