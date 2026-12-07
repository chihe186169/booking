using System.Text.Json;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Simulation;

namespace BookingSimulator.Api.Tests.Simulation;

public class SimulationTests
{
    [Fact]
    public async Task Simulated_cleaning_cycle_is_labelled_simulated_and_closes_the_loop()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        world.AddRoom("101");
        var first = await world.InHouseAsync("101");
        await world.CheckOut.ExecuteAsync(first); // DIRTY, turnover 2

        await world.Simulate.ExecuteAsync("101", RoomStatus.CLEANING);
        await world.Simulate.ExecuteAsync("101", RoomStatus.INSPECTION);
        var ready = await world.Simulate.ExecuteAsync("101", RoomStatus.READY);
        var second = await world.InHouseAsync("101");

        Assert.Equal(RoomStatus.READY, ready.RoomStatus);
        Assert.Equal(2, ready.TurnoverNo);
        var simulated = world.Events.Events.Where(evt => evt.Direction == EventDirection.INBOUND).ToList();
        Assert.Equal(3, simulated.Count);
        Assert.All(simulated, evt => Assert.Equal(StatusSource.SIMULATED, evt.Source));
        using var payload = JsonDocument.Parse(simulated[^1].Payload);
        Assert.True(payload.RootElement.GetProperty("simulated").GetBoolean());
        Assert.Equal("PASSED", payload.RootElement.GetProperty("inspectionResult").GetString());
        Assert.Equal(BookingStatus.IN_HOUSE, world.BookingOf(second).Status);
        Assert.Equal(RoomStatus.OCCUPIED, world.RoomOf("101").Status);
        Assert.All(
            world.Events.Events.Where(evt => evt.Direction == EventDirection.OUTBOUND),
            evt => Assert.Equal(0, evt.Attempts));
    }

    [Fact]
    public async Task Simulation_is_refused_in_integrated_mode()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101", RoomStatus.DIRTY);

        var error = await TestWorld.ErrorCodeOf(() => world.Simulate.ExecuteAsync("101", RoomStatus.READY));

        Assert.Equal(ErrorCodes.DeliveryStateInvalid, error);
        Assert.Equal(RoomStatus.DIRTY, world.RoomOf("101").Status);
        Assert.Empty(world.Events.Events);
    }

    [Theory]
    [InlineData(RoomStatus.DIRTY, RoomStatus.OCCUPIED, ErrorCodes.ValidationError)]
    [InlineData(RoomStatus.READY, RoomStatus.CLEANING, ErrorCodes.ValidationError)]
    [InlineData(RoomStatus.OCCUPIED, RoomStatus.READY, ErrorCodes.ValidationError)]
    public async Task Simulation_only_moves_turnover_rooms_to_cleaning_inspection_or_ready(
        RoomStatus current, RoomStatus requested, string expected)
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        world.AddRoom("101", current);

        var error = await TestWorld.ErrorCodeOf(() => world.Simulate.ExecuteAsync("101", requested));

        Assert.Equal(expected, error);
        Assert.Equal(current, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Simulation_cannot_make_a_blocked_room_ready_or_target_unknown_room()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        world.AddRoom("101", RoomStatus.INSPECTION, blocked: true);

        Assert.Equal(ErrorCodes.ReadyConditionNotMet,
            await TestWorld.ErrorCodeOf(() => world.Simulate.ExecuteAsync("101", RoomStatus.READY)));
        Assert.Equal(ErrorCodes.RoomNotFound,
            await TestWorld.ErrorCodeOf(() => world.Simulate.ExecuteAsync("999", RoomStatus.CLEANING)));
        Assert.Equal(RoomStatus.INSPECTION, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Mode_update_changes_mode_and_url_but_keeps_api_key_reference()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);

        var updated = await world.Mode.UpdateAsync(IntegrationMode.INTEGRATED, "https://hotelops.local:7001/");

        Assert.Equal(IntegrationMode.INTEGRATED, updated.Mode);
        Assert.Equal("https://hotelops.local:7001", updated.HotelOpsBaseUrl);
        Assert.Equal("HOTELOPS_API_KEY", updated.ApiKeyRef);
        Assert.Equal(1, world.UnitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hotelops.local")]
    [InlineData("ftp://hotelops.local")]
    public async Task Mode_update_rejects_non_http_urls(string url)
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);

        var error = await TestWorld.ErrorCodeOf(() => world.Mode.UpdateAsync(IntegrationMode.INTEGRATED, url));

        Assert.Equal(ErrorCodes.ValidationError, error);
        Assert.Equal(IntegrationMode.STANDALONE, world.Settings.Setting!.Mode);
    }

    [Fact]
    public async Task Configured_connection_switches_to_integrated_once_and_then_leaves_it_alone()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);

        Assert.True(await world.Mode.ActivateConfiguredIntegrationAsync("http://127.0.0.1:5081/", hasApiKey: true));
        Assert.True(await world.Mode.ActivateConfiguredIntegrationAsync("http://127.0.0.1:5081", hasApiKey: true));

        Assert.Equal(IntegrationMode.INTEGRATED, world.Settings.Setting!.Mode);
        Assert.Equal("http://127.0.0.1:5081", world.Settings.Setting.HotelOpsBaseUrl);
        Assert.Equal(1, world.UnitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(IntegrationMode.STANDALONE, null, true)]
    [InlineData(IntegrationMode.STANDALONE, "hotelops.local", true)]
    [InlineData(IntegrationMode.STANDALONE, "http://127.0.0.1:5081", false)]
    [InlineData(IntegrationMode.INTEGRATED, null, false)]
    public async Task Incomplete_connection_configuration_never_changes_the_saved_mode(
        IntegrationMode saved, string? url, bool hasApiKey)
    {
        var world = new TestWorld();
        world.UseMode(saved);

        Assert.False(await world.Mode.ActivateConfiguredIntegrationAsync(url, hasApiKey));

        Assert.Equal(saved, world.Settings.Setting!.Mode);
        Assert.Equal(0, world.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Reset_requires_explicit_confirmation_and_otherwise_touches_nothing()
    {
        var store = new RecordingResetStore();
        var handler = new ResetSimulationHandler(store, new InMemoryIntegrationSettingRepository());

        var error = await TestWorld.ErrorCodeOf(() => handler.ExecuteAsync(confirm: false));

        Assert.Equal(ErrorCodes.ResetConfirmationRequired, error);
        Assert.Equal(0, store.ResetCalls);
    }

    [Fact]
    public async Task Confirmed_reset_delegates_to_the_simulator_store_only()
    {
        var store = new RecordingResetStore();
        var handler = new ResetSimulationHandler(store, new InMemoryIntegrationSettingRepository());

        var preview = await handler.PreviewAsync();
        var result = await handler.ExecuteAsync(confirm: true);

        Assert.Equal(store.Scope, preview);
        Assert.Equal(store.Scope, result);
        Assert.Equal(1, store.ResetCalls);
    }

    [Fact]
    public async Task Reset_is_not_allowed_in_integrated_mode()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        var store = new RecordingResetStore();
        var handler = new ResetSimulationHandler(store, world.Settings);

        var error = await TestWorld.ErrorCodeOf(() => handler.ExecuteAsync(confirm: true));

        Assert.Equal(ErrorCodes.ResetNotAllowed, error);
        Assert.Equal(0, store.ResetCalls);
    }

    /// <summary>
    /// Chỉ kiểm tra cổng xác nhận của usecase. Việc xóa dữ liệu thật nằm ở adapter SQL Server
    /// và được kiểm tra bằng smoke trên `BookingSimulatorDB`, không phải ở đây.
    /// </summary>
    private sealed class RecordingResetStore : ISimulationResetStore
    {
        public ResetScope Scope { get; } = new(2, 5, 1, 1, ["103"]);

        public int ResetCalls { get; private set; }

        public Task<ResetScope> PreviewAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Scope);

        public Task<ResetScope> ResetAsync(CancellationToken cancellationToken = default)
        {
            ResetCalls++;
            return Task.FromResult(Scope);
        }
    }
}
