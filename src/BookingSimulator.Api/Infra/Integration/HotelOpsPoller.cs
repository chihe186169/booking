using BookingSimulator.Api.UseCase.Integration;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Infra.Integration;

/// <summary>
/// Đọc trạng thái phòng từ HotelOps theo chu kỳ. Vòng lặp tuần tự nên không bao giờ chồng lấn request;
/// thời gian chờ tính từ khi lần trước kết thúc.
/// </summary>
/// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-194</summary>
public sealed class HotelOpsPoller(
    IServiceScopeFactory scopeFactory,
    IOptionsMonitor<HotelOpsOptions> options,
    ILogger<HotelOpsPoller> logger) : BackgroundService
{
    private const int MinIntervalSeconds = 2;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var interval = Math.Max(options.CurrentValue.PollIntervalSeconds, MinIntervalSeconds);
                await Task.Delay(TimeSpan.FromSeconds(interval), stoppingToken);

                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<HotelOpsMonitor>().PollAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // Chỉ ghi loại lỗi: thông điệp có thể chứa dữ liệu nhạy cảm.
                logger.LogWarning("Đồng bộ HotelOps thất bại ({ErrorType}).", exception.GetType().Name);
            }
        }
    }
}
