using System.Text.Json.Serialization;
using BookingSimulator.Api.Infra.Integration;
using BookingSimulator.Api.Infra.Sync;
using BookingSimulator.Api.Interface.Controllers;
using BookingSimulator.Api.Interface.Filters;
using BookingSimulator.Api.Interface.Middleware;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Sync;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        // Lỗi đọc JSON không được lộ tên kiểu nội bộ ra response.
        options.AllowInputFormatterExceptionMessages = false;
    });
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    // Model-state failure trả cùng schema ENG-02 với error middleware.
    options.InvalidModelStateResponseFactory = context =>
    {
        // Chỉ giữ thông báo của ứng dụng; lỗi đọc body do framework sinh được thay bằng câu chung.
        var messages = context.ModelState
            .Where(entry => entry.Key is nameof(RoomActionBody.Action)
                or nameof(RoomActionBody.RowVersion)
                or nameof(SyncResultBody.Outcome))
            .SelectMany(entry => entry.Value!.Errors.Select(error => error.ErrorMessage))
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

// Simulator không gọi HotelOps: HotelOps đẩy danh sách phòng và đồng bộ yêu cầu qua /api/sync.
// Phòng và yêu cầu nằm trong bộ nhớ: không database, mất khi API khởi động lại.
builder.Services.Configure<BookingSyncOptions>(builder.Configuration.GetSection(BookingSyncOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ISyncRequestStore, InMemorySyncRequestStore>();
builder.Services.AddSingleton<IRoomSnapshotStore, InMemoryRoomSnapshotStore>();
builder.Services.AddSingleton(provider =>
{
    var section = provider.GetRequiredService<IConfiguration>().GetSection(BookingSyncOptions.SectionName);
    var stale = section.GetValue<int?>(nameof(BookingSyncOptions.StaleAfterSeconds));
    var delay = section.GetValue<int?>(nameof(BookingSyncOptions.DelaySeconds));

    return new RoomSyncPolicy(
        TimeSpan.FromSeconds(stale is > 0 ? stale.Value : BookingSyncOptions.DefaultStaleAfterSeconds),
        TimeSpan.FromSeconds(delay is >= 0 and <= 60 ? delay.Value : BookingSyncOptions.DefaultDelaySeconds));
});
builder.Services.AddScoped<SyncKeyFilter>();
builder.Services.AddScoped<SyncRequestService>();
builder.Services.AddScoped<RoomSnapshotService>();
builder.Services.AddScoped<RoomBoardQuery>();
builder.Services.AddScoped<RoomActionHandler>();

var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
