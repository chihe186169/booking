using System.Text.Json.Serialization;
using BookingSimulator.Api.Infra.Configuration;
using BookingSimulator.Api.Infra.Integration;
using BookingSimulator.Api.Interface.Contracts;
using BookingSimulator.Api.Interface.Middleware;
using BookingSimulator.Api.Infra.Persistence;
using BookingSimulator.Api.Infra.Persistence.Repositories;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Bookings;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Simulation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    });
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    // Model-state failure trả cùng schema ENG-02 với error middleware.
    options.InvalidModelStateResponseFactory = context =>
    {
        var messages = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .SelectMany(entry => entry.Value!.Errors.Select(error =>
                string.IsNullOrWhiteSpace(error.ErrorMessage)
                    ? $"'{entry.Key}' không hợp lệ."
                    : error.ErrorMessage))
            .ToList();

        var message = messages.Count == 0
            ? "Dữ liệu gửi lên không hợp lệ."
            : string.Join(" ", messages);

        var requestId = context.HttpContext.Items[RequestIdMiddleware.ItemKey] as string ?? string.Empty;

        return new BadRequestObjectResult(
            ErrorPayload.Create(ErrorCodes.ValidationError, message, requestId));
    };
});

builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("BookingSimulator")
    ?? "Server=localhost,1433;Database=BookingSimulatorDB;Trusted_Connection=True;TrustServerCertificate=True";

builder.Services.AddDbContext<BookingSimulatorDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IBookingEventRepository, BookingEventRepository>();
builder.Services.AddScoped<IInboundReceiptRepository, InboundReceiptRepository>();
builder.Services.AddScoped<IRoomMoveHistoryRepository, RoomMoveHistoryRepository>();
builder.Services.AddScoped<IIntegrationSettingRepository, IntegrationSettingRepository>();

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IIdGenerator, GuidIdGenerator>();

builder.Services.AddScoped<RoomBoardQuery>();
builder.Services.AddScoped<RoomAvailabilityQuery>();
builder.Services.AddScoped<BookingQuery>();

builder.Services.AddScoped<OutboundEventFactory>();
builder.Services.AddScoped<BookingCodeGenerator>();
builder.Services.Configure<RoomRateOptions>(options =>
    builder.Configuration.GetSection("RoomRates").Bind(options.Rates));
builder.Services.AddSingleton<IRoomRateProvider, RoomRateProvider>();
builder.Services.AddScoped<CreateReservationHandler>();
builder.Services.AddScoped<CheckInHandler>();
builder.Services.AddScoped<WalkInHandler>();
builder.Services.AddScoped<CheckOutHandler>();
builder.Services.AddScoped<RoomMoveHandler>();
builder.Services.AddScoped<CancelBookingHandler>();

// Timeout giới hạn để thao tác không treo khi HotelOps im lặng. TLS luôn được kiểm tra.
builder.Services.Configure<HotelOpsOptions>(builder.Configuration.GetSection(HotelOpsOptions.SectionName));
// Không theo chuyển hướng: header API Key không được đi sang địa chỉ khác.
builder.Services.AddHttpClient(HotelOpsGateway.HttpClientName, client =>
        client.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<IHotelOpsGateway, HotelOpsGateway>();
builder.Services.AddSingleton<HotelOpsGate>();
builder.Services.AddSingleton<HotelOpsSyncState>();
builder.Services.AddScoped<IHotelOpsOperationRepository, HotelOpsOperationRepository>();
builder.Services.AddScoped<HotelOpsSyncService>();
builder.Services.AddScoped<BookingCommandService>();
builder.Services.AddScoped<HotelOpsMonitor>();
builder.Services.AddHostedService<HotelOpsPoller>();
builder.Services.AddScoped<IntegrationDataQuery>();
builder.Services.AddScoped<ApplyInboundRoomStatusHandler>();

builder.Services.AddScoped<ISimulationResetStore, SimulationResetStore>();
builder.Services.AddScoped<SimulationModeService>();
builder.Services.AddScoped<SimulateRoomStatusHandler>();
builder.Services.AddScoped<ResetSimulationHandler>();

var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();
app.MapControllers();

await InitializeDatabaseAsync(app);

app.Run();

static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    try
    {
        var db = scope.ServiceProvider.GetRequiredService<BookingSimulatorDbContext>();
        // Database đã có dữ liệu chỉ được nâng schema khi người vận hành cho phép (sau khi backup).
        // @ears .sdd/features/booking-simulator/SPEC.md#REQ-198
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count > 0
            && (await db.Database.GetAppliedMigrationsAsync()).Any()
            && !app.Configuration.GetValue<bool>("Database:AutoMigrate"))
        {
            logger.LogWarning(
                "Còn {Count} migration chưa áp dụng ({Migrations}). Backup database rồi đặt Database:AutoMigrate = true.",
                pending.Count,
                string.Join(", ", pending));
            return;
        }

        await db.Database.MigrateAsync();

        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        await SeedData.EnsureSeededAsync(db, clock);

        // Database test cô lập không được tự trỏ vào HotelOps thật dù máy đã lưu cấu hình kết nối.
        // @ears .sdd/features/booking-simulator/SPEC.md#REQ-200
        if (!db.Database.GetDbConnection().Database.StartsWith(
                "BookingSimulatorDB_Test_", StringComparison.OrdinalIgnoreCase)
            && await scope.ServiceProvider.GetRequiredService<SimulationModeService>()
                .ActivateConfiguredIntegrationAsync(
                    app.Configuration[$"{HotelOpsOptions.SectionName}:{nameof(HotelOpsOptions.BaseUrl)}"],
                    scope.ServiceProvider.GetRequiredService<IHotelOpsGateway>().IsConfigured))
        {
            logger.LogInformation("Đã cấu hình kết nối HotelOps: chạy ở chế độ tích hợp.");
        }
    }
    catch (Exception exception)
    {
        logger.LogError(
            exception,
            "Không khởi tạo được database. API vẫn chạy nhưng endpoint cần dữ liệu sẽ trả lỗi.");
    }
}
