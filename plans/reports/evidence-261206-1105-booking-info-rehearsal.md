# Diễn tập migration `BookingInformation` (database cô lập)

- Ngày: 2026-12-06
- Test: `tests/BookingSimulator.Api.Tests/Persistence/BookingInformationMigrationTests.cs` (dữ liệu khách giả, DB `BookingSimulatorDB_Test_<guid>`, tự tạo và tự xóa)
- `BookingSimulatorDB` **không** bị chạm; không `database update`, không chạy API.

## Các bước (tự động trong test)

1. Migrate DB cô lập tới `20261206021156_RoomStatusV2`; chèn 2 phòng, 1 booking `IN_HOUSE` (`GuestCount = 3`, có ghi chú), 1 `BookingEvents`, 1 `RoomMoveHistories`.
2. `BACKUP DATABASE ... WITH COPY_ONLY, CHECKSUM` + `RESTORE VERIFYONLY ... WITH CHECKSUM` (thư mục Backup mặc định của instance).
3. Migrate lên `20261206034011_BookingInformation`: số dòng Rooms/Bookings/BookingEvents/RoomMoveHistories = 2/1/1/1 trước và sau (không đổi).
4. Backfill: `AdultCount = 3 = GuestCount`, `ChildCount = 0`; 11 cột mới còn lại (`GuestPhone`, `GuestEmail`, `GuestIdNumber`, `BookingChannel`, `OtaReference`, `ExpectedArrivalTime`, `ExpectedDepartureTime`, `NightlyRate`, `ExpectedTotal`, `DepositAmount`, `ActualCheckInAt`) đều `NULL`; `GuestName`, `Note` không đổi; model mới đọc được booking cũ.
5. Rollback bằng restore: `RESTORE ... WITH MOVE` sang DB tạm thứ hai → dữ liệu như trước migration, migration `BookingInformation` lại ở trạng thái pending, không có cột `GuestPhone`/`AdultCount`.
6. Xóa cả hai DB tạm và file `.bak` trong `DisposeAsync`.

## Kết quả

- Test PASS. `dotnet test BookingSimulator.slnx -c Debug --nologo`: 203 PASS / 0 FAIL / 2 SKIP (AC `[IN]` BLOCKED, không tính PASS).
- Sau test: `sys.databases` chỉ còn `BookingSimulatorDB`.
