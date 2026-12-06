namespace BookingSimulator.Api.Domain.Enums;

/// <summary>Nguồn đặt phòng (kênh bán), tách biệt với <see cref="BookingSource"/>.</summary>
public enum BookingChannel
{
    WALK_UP_HOTLINE,
    BOOKING_COM,
    AGODA,
    COMPANY,
    ZALO_FACEBOOK,
    OTHER,
    DIRECT_WALK_IN,
}