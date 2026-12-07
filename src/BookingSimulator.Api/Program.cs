using System.Text.Json.Serialization;
using BookingSimulator.Api.Infra.Integration;
using BookingSimulator.Api.Interface.Controllers;
using BookingSimulator.Api.Interface.Middleware;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;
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
            .Where(entry => entry.Key is nameof(RoomActionBody.Action) or nameof(RoomActionBody.RowVersion))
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

// Timeout giới hạn để thao tác không treo khi HotelOps im lặng. TLS luôn được kiểm tra.
builder.Services.Configure<HotelOpsOptions>(builder.Configuration.GetSection(HotelOpsOptions.SectionName));
// Không theo chuyển hướng: header API Key không được đi sang địa chỉ khác.
builder.Services.AddHttpClient(HotelOpsGateway.HttpClientName, client =>
        client.Timeout = TimeSpan.FromSeconds(10))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<IHotelOpsGateway, HotelOpsGateway>();
builder.Services.AddSingleton(new HotelOpsEndpoint(
    builder.Configuration[$"{HotelOpsOptions.SectionName}:{nameof(HotelOpsOptions.BaseUrl)}"]));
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
