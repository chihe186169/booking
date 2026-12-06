using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.Infra.Integration;

/// <summary>
/// Gửi sự kiện theo Integration Contract §10.2: `POST {base}/api/integration/booking-events`,
/// `Authorization: ApiKey`, `Idempotency-Key = eventId`. Không ghi API key vào log hay lỗi trả về.
/// </summary>
public sealed class HotelOpsApiClient(HttpClient httpClient, IConfiguration configuration) : IHotelOpsClient
{
    public const string BookingEventsPath = "api/integration/booking-events";

    private const int MaxErrorBodyLength = 500;

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-063</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-064</summary>
    public async Task<HotelOpsDeliveryResult> SendBookingEventAsync(
        string baseUrl,
        string apiKeyRef,
        string eventId,
        string payloadJson,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
        {
            return new HotelOpsDeliveryResult(false, "Địa chỉ HotelOps chưa được cấu hình hợp lệ.");
        }

        var apiKey = string.IsNullOrWhiteSpace(apiKeyRef) ? null : configuration[apiKeyRef];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new HotelOpsDeliveryResult(
                false,
                $"Chưa cấu hình API key HotelOps (biến '{apiKeyRef}').");
        }

        var endpoint = new Uri(EnsureTrailingSlash(baseUri), BookingEventsPath);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", apiKey);
        request.Headers.Add("Idempotency-Key", eventId);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            return Map(response.StatusCode, body);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new HotelOpsDeliveryResult(false, "HotelOps không phản hồi (timeout).");
        }
        catch (HttpRequestException exception)
        {
            return new HotelOpsDeliveryResult(false, $"Không kết nối được HotelOps: {exception.Message}");
        }
    }

    /// <summary>Map phản hồi theo bảng §10.2; chỉ 202 hoặc 200 + `duplicate = true` là xác nhận.</summary>
    private static HotelOpsDeliveryResult Map(HttpStatusCode statusCode, string body)
    {
        if (statusCode == HttpStatusCode.Accepted)
        {
            return new HotelOpsDeliveryResult(true, null);
        }

        if (statusCode == HttpStatusCode.OK && IsDuplicateAck(body))
        {
            return new HotelOpsDeliveryResult(true, null);
        }

        var reason = statusCode switch
        {
            HttpStatusCode.OK => "HotelOps trả 200 nhưng không xác nhận duplicate",
            HttpStatusCode.BadRequest => "HotelOps từ chối payload (400)",
            HttpStatusCode.Unauthorized => "HotelOps từ chối API key (401)",
            HttpStatusCode.Conflict => "HotelOps báo xung đột trạng thái (409)",
            _ when (int)statusCode >= 500 => $"HotelOps lỗi máy chủ ({(int)statusCode})",
            _ => $"HotelOps trả mã không mong đợi ({(int)statusCode})",
        };

        var trimmed = body.Length > MaxErrorBodyLength ? body[..MaxErrorBodyLength] : body;

        return new HotelOpsDeliveryResult(
            false,
            string.IsNullOrWhiteSpace(trimmed) ? reason : $"{reason}: {trimmed}");
    }

    private static bool IsDuplicateAck(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);

            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("duplicate", out var duplicate)
                && duplicate.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static Uri EnsureTrailingSlash(Uri uri) =>
        uri.AbsoluteUri.EndsWith('/') ? uri : new Uri(uri.AbsoluteUri + "/");
}
