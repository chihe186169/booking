namespace BookingSimulator.Api.Shared;

/// <summary>
/// Hệ thống lưu UTC và hiển thị theo giờ Việt Nam (Asia/Ho_Chi_Minh).
/// </summary>
public static class LocalTime
{
    private static readonly TimeZoneInfo Zone = ResolveZone();

    public const string ZoneId = "Asia/Ho_Chi_Minh";

    public static DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static DateOnly TodayLocal(DateTime utc) => DateOnly.FromDateTime(ToLocal(utc));

    private static TimeZoneInfo ResolveZone()
    {
        // Windows dùng "SE Asia Standard Time"; Linux/macOS và ICU dùng IANA id.
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }
}
