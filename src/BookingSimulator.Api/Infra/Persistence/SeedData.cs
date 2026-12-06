using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence;

/// <summary>Nạp dữ liệu ban đầu: 10 phòng của một chi nhánh và một dòng cấu hình tích hợp.</summary>
/// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-116</remarks>
public static class SeedData
{
    public const string DefaultBranchCode = HotelDefaults.BranchCode;
    public const string DefaultHotelOpsBaseUrl = "http://localhost:5300";
    public const string DefaultApiKeyRef = "HOTELOPS_API_KEY";

    public static async Task EnsureSeededAsync(
        BookingSimulatorDbContext db,
        IClock clock,
        CancellationToken cancellationToken = default)
    {
        if (await db.Rooms.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Rooms.AddRange(CreateDefaultRooms());
        db.IntegrationSettings.Add(CreateDefaultSetting(clock.UtcNow));

        await db.SaveChangesAsync(cancellationToken);
    }

    public static Room[] CreateDefaultRooms() =>
    [
        Room.Create("101", DefaultBranchCode, 1, "STD", 2, RoomStatus.DIRTY, false),
        Room.Create("102", DefaultBranchCode, 1, "STD", 2, RoomStatus.READY, false),
        Room.Create("103", DefaultBranchCode, 1, "STD", 2, RoomStatus.DIRTY, false),
        Room.Create("104", DefaultBranchCode, 1, "STD", 2, RoomStatus.READY, true),
        Room.Create("201", DefaultBranchCode, 2, "DLX", 3, RoomStatus.READY, false),
        Room.Create("202", DefaultBranchCode, 2, "DLX", 3, RoomStatus.DIRTY, false),
        Room.Create("203", DefaultBranchCode, 2, "DLX", 3, RoomStatus.MAINTENANCE, false),
        Room.Create("204", DefaultBranchCode, 2, "DLX", 3, RoomStatus.OUT_OF_SERVICE, false),
        Room.Create("301", DefaultBranchCode, 3, "SUP", 4, RoomStatus.READY, false),
        Room.Create("302", DefaultBranchCode, 3, "SUP", 4, RoomStatus.DIRTY, false),
    ];

    public static IntegrationSetting CreateDefaultSetting(DateTime now) =>
        IntegrationSetting.Create(
            IntegrationMode.STANDALONE,
            DefaultHotelOpsBaseUrl,
            DefaultApiKeyRef,
            now);
}
