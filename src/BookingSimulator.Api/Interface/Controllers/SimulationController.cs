using System.ComponentModel.DataAnnotations;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Simulation;
using Microsoft.AspNetCore.Mvc;

namespace BookingSimulator.Api.Interface.Controllers;

public sealed record IntegrationSettingResponse(
    IntegrationMode Mode,
    string HotelOpsBaseUrl,
    string ApiKeyRef,
    bool ApiKeyConfigured,
    DateTime UpdatedAt);

public sealed class UpdateModeRequest
{
    [Required(ErrorMessage = "mode là bắt buộc.")]
    public IntegrationMode? Mode { get; init; }

    [Required(ErrorMessage = "hotelOpsBaseUrl là bắt buộc.")]
    [StringLength(200, MinimumLength = 1)]
    public string? HotelOpsBaseUrl { get; init; }
}

public sealed class SimulateRoomStatusRequest
{
    [Required(ErrorMessage = "roomCode là bắt buộc.")]
    [StringLength(20, MinimumLength = 1)]
    public string? RoomCode { get; init; }

    [Required(ErrorMessage = "roomStatus là bắt buộc.")]
    public RoomStatus? RoomStatus { get; init; }

    public bool MaintenanceResolved { get; init; }
}

public sealed class ResetRequest
{
    public bool Confirm { get; init; }
}

[ApiController]
[Route("api/simulation")]
public sealed class SimulationController(
    SimulationModeService simulationModeService,
    SimulateRoomStatusHandler simulateRoomStatusHandler,
    ResetSimulationHandler resetSimulationHandler,
    IConfiguration configuration) : ControllerBase
{
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-069</summary>
    [HttpGet("mode")]
    public async Task<ActionResult<IntegrationSettingResponse>> GetMode(CancellationToken cancellationToken) =>
        Ok(ToResponse(await simulationModeService.GetAsync(cancellationToken)));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-071</summary>
    [HttpPut("mode")]
    public async Task<ActionResult<IntegrationSettingResponse>> UpdateMode(
        [FromBody] UpdateModeRequest request,
        CancellationToken cancellationToken) =>
        Ok(ToResponse(await simulationModeService.UpdateAsync(
            request.Mode!.Value,
            request.HotelOpsBaseUrl!,
            cancellationToken)));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-079</summary>
    [HttpPost("room-status")]
    public async Task<ActionResult<SimulatedRoomStatusResult>> SimulateRoomStatus(
        [FromBody] SimulateRoomStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await simulateRoomStatusHandler.ExecuteAsync(
            request.RoomCode!,
            request.RoomStatus!.Value,
            request.MaintenanceResolved,
            cancellationToken));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-082</summary>
    [HttpGet("reset")]
    public async Task<ActionResult<ResetScope>> PreviewReset(CancellationToken cancellationToken) =>
        Ok(await resetSimulationHandler.PreviewAsync(cancellationToken));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-081</summary>
    [HttpPost("reset")]
    public async Task<ActionResult<ResetScope>> Reset(
        [FromBody] ResetRequest request,
        CancellationToken cancellationToken) =>
        Ok(await resetSimulationHandler.ExecuteAsync(request.Confirm, CancellationToken.None));

    // REQ-063: chỉ báo đã cấu hình hay chưa, không bao giờ trả giá trị khóa.
    private IntegrationSettingResponse ToResponse(IntegrationSetting setting) => new(
        setting.Mode,
        setting.HotelOpsBaseUrl,
        setting.ApiKeyRef,
        !string.IsNullOrWhiteSpace(configuration[setting.ApiKeyRef]),
        setting.UpdatedAt);
}
