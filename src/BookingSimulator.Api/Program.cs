using System.Text.Json.Serialization;
using BookingSimulator.Api.Infra.Configuration;
using BookingSimulator.Api.Infra.Integration;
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
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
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

// REQ-062: REST đồng bộ, không background worker; timeout giới hạn để thao tác không treo khi HotelOps im lặng.
builder.Services.AddHttpClient<IHotelOpsClient, HotelOpsApiClient>(client =>
    client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddScoped<DeliverOutboundEventHandler>();
builder.Services.AddScoped<RetryOutboundEventHandler>();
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
        await db.Database.MigrateAsync();

        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        await SeedData.EnsureSeededAsync(db, clock);
    }
    catch (Exception exception)
    {
        logger.LogError(
            exception,
            "Không khởi tạo được database. API vẫn chạy nhưng endpoint cần dữ liệu sẽ trả lỗi.");
    }
}
