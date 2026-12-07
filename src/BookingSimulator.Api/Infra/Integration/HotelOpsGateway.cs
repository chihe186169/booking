using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Infra.Integration;

/// <summary>
/// Cấu hình kết nối HotelOps, bind từ section <c>Integration:HotelOps</c>. API Key đặt bằng User Secrets
/// hoặc biến môi trường; không nằm trong source, database, log hay giao diện.
/// </summary>
public sealed class HotelOpsOptions
{
    public const string SectionName = "Integration:HotelOps";

    /// <summary>Có địa chỉ này và API Key thì Simulator khởi động ở chế độ tích hợp.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Khóa hệ thống với hệ thống, trùng với <c>PmsIntegration:ApiKey</c> của HotelOps.</summary>
    public string? ApiKey { get; set; }

    public int PollIntervalSeconds { get; set; } = 5;
}

/// <summary>
/// Adapter cho API tích hợp PMS <c>/api/v2/pms</c> của HotelOps. Xác thực bằng khóa hệ thống: không đăng
/// nhập, không dùng tài khoản, vai trò hay ca làm việc của nhân viên nào.
/// </summary>
public sealed class HotelOpsGateway(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<HotelOpsOptions> options) : IHotelOpsGateway
{
    public const string HttpClientName = "HotelOps";
    public const string ApiKeyHeader = "X-Pms-Api-Key";

    private const string KeyMissing = "PMS_KEY_MISSING";
    private const string KeyRejected = "PMS_KEY_REJECTED";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.CurrentValue.ApiKey);

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-185</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-187</summary>
    public async Task<HotelOpsSnapshot> ReadSnapshotAsync(
        string baseUrl,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            throw new HotelOpsUnavailableException(
                "Chưa cấu hình API Key tích hợp (chạy scripts/set-hotelops-integration.ps1).");
        }

        try
        {
            var branches = (await GetAsync<List<BranchDto>>(baseUrl, "/api/v2/pms/branches", cancellationToken))
                .ToDictionary(branch => branch.BranchId);
            if (branches.Count == 0)
            {
                throw new HotelOpsUnavailableException("HotelOps không có chi nhánh đang hoạt động.");
            }

            var rooms = await GetAsync<List<RoomDto>>(baseUrl, "/api/v2/pms/rooms", cancellationToken);

            return new HotelOpsSnapshot(
                [.. branches.Values.Select(branch => new HotelOpsBranch(branch.BranchId, branch.Code, branch.Name))],
                [.. rooms.Where(room => branches.ContainsKey(room.BranchId))
                    .Select(room => new HotelOpsRoom(ToState(room, branches[room.BranchId]), room.RowVersion))],
                []);
        }
        catch (Exception exception) when (IsTransport(exception, cancellationToken))
        {
            throw new HotelOpsUnavailableException(DescribeTransport(exception));
        }
    }

    /// <summary>Gửi đúng một lần; không bao giờ tự gửi lại một lệnh.</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-190</summary>
    public async Task<HotelOpsCommandResult> SendAsync(
        string baseUrl,
        HotelOpsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return new HotelOpsCommandResult(HotelOpsOutcome.NOT_SENT, KeyMissing, null);
        }

        try
        {
            using var request = Request(
                HttpMethod.Post, baseUrl, $"/api/v2/pms/rooms/{command.RoomId}/actions/{command.Action}");
            request.Content = JsonContent.Create(
                new
                {
                    command.RowVersion,
                    command.OperationKey,
                    command.Reason,
                    command.TargetRoomId,
                    command.TargetRowVersion,
                },
                options: Json);

            using var response = await Client().SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return new HotelOpsCommandResult(HotelOpsOutcome.SUCCESS, null, body);
            }

            // HotelOps chặn khóa sai trước khi xử lý nghiệp vụ.
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return new HotelOpsCommandResult(HotelOpsOutcome.NOT_SENT, KeyRejected, null);
            }

            var code = ReadErrorCode(body) ?? $"HTTP_{(int)response.StatusCode}";
            var outcome = code == "OPERATION_ALREADY_APPLIED"
                ? HotelOpsOutcome.ALREADY_APPLIED
                : (int)response.StatusCode >= 500
                    ? HotelOpsOutcome.UNKNOWN
                    : HotelOpsOutcome.REJECTED;

            return new HotelOpsCommandResult(outcome, code, body);
        }
        catch (HttpRequestException exception) when (NeverReachedServer(exception))
        {
            return new HotelOpsCommandResult(HotelOpsOutcome.NOT_SENT, exception.HttpRequestError.ToString(), null);
        }
        catch (Exception exception) when (IsTransport(exception, cancellationToken))
        {
            return new HotelOpsCommandResult(HotelOpsOutcome.UNKNOWN, "NO_RESPONSE", null);
        }
    }

    private static HotelOpsRoomState ToState(RoomDto room, BranchDto branch) => new(
        room.RoomId,
        branch.BranchId,
        branch.Code,
        branch.Name,
        room.Code,
        room.FloorNumber ?? 0,
        room.Floor ?? string.Empty,
        room.RoomTypeCode ?? string.Empty,
        room.RoomTypeName ?? string.Empty,
        room.Capacity,
        MapStatus(room.OperationalStatus, room.Readiness),
        room.IsBlocked,
        room.TurnoverNo,
        room.CleaningStatus);
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-186</summary>
    internal static RoomStatus MapStatus(string operationalStatus, string readiness) => operationalStatus switch
    {
        "OCCUPIED" => RoomStatus.OCCUPIED,
        "RESERVED" => RoomStatus.RESERVED,
        _ => readiness switch
        {
            "READY" => RoomStatus.READY,
            "PENDING_CLEANING" or "REWORK_REQUIRED" => RoomStatus.DIRTY,
            "CLEANING_IN_PROGRESS" => RoomStatus.CLEANING,
            "PENDING_INSPECTION" => RoomStatus.INSPECTION,
            "BLOCKED" => RoomStatus.MAINTENANCE,
            // Giá trị chưa biết không bao giờ được coi là sẵn sàng bán.
            _ => RoomStatus.OUT_OF_SERVICE,
        },
    };

    private async Task<T> GetAsync<T>(string baseUrl, string path, CancellationToken cancellationToken)
    {
        using var request = Request(HttpMethod.Get, baseUrl, path);
        using var response = await Client().SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HotelOpsUnavailableException(response.StatusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    "HotelOps từ chối API Key tích hợp. Cấu hình lại khóa ở cả hai hệ thống rồi khởi động lại.",
                HttpStatusCode.NotFound => "HotelOps đang chạy bản chưa có API tích hợp PMS.",
                _ => $"HotelOps từ chối đọc dữ liệu ({(int)response.StatusCode} "
                    + $"{ReadErrorCode(await response.Content.ReadAsStringAsync(cancellationToken))}).",
            });
        }

        return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken)
            ?? throw new HotelOpsUnavailableException("HotelOps trả dữ liệu rỗng.");
    }

    private HttpRequestMessage Request(HttpMethod method, string baseUrl, string path)
    {
        var request = new HttpRequestMessage(method, baseUrl.TrimEnd('/') + path);
        request.Headers.TryAddWithoutValidation(ApiKeyHeader, options.CurrentValue.ApiKey!.Trim());

        return request;
    }

    private HttpClient Client() => httpClientFactory.CreateClient(HttpClientName);
    private static string? ReadErrorCode(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.TryGetProperty("title", out var title) ? title.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsTransport(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException or UriFormatException or IOException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private static bool NeverReachedServer(HttpRequestException exception) => exception.HttpRequestError
        is HttpRequestError.ConnectionError
        or HttpRequestError.NameResolutionError
        or HttpRequestError.SecureConnectionError;

    private static string DescribeTransport(Exception exception) => exception switch
    {
        HttpRequestException { HttpRequestError: HttpRequestError.SecureConnectionError } =>
            "Không xác thực được chứng chỉ HTTPS của HotelOps (chạy: dotnet dev-certs https --trust).",
        OperationCanceledException => "HotelOps không trả lời trong thời gian chờ.",
        _ => "Không kết nối được HotelOps.",
    };

    private sealed record BranchDto(long BranchId, string Code, string Name);

    private sealed record RoomDto(
        long RoomId,
        long BranchId,
        string Code,
        string OperationalStatus,
        int TurnoverNo,
        string RowVersion,
        string Readiness,
        bool IsBlocked,
        string? Floor,
        int? FloorNumber,
        string? RoomTypeCode,
        string? RoomTypeName,
        int Capacity,
        string? CleaningStatus);
}
