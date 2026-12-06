# Human Migration Gate — booking-simulator T037 (migration `BookingInformation`)

- Ngày lập: 2026-12-06T10:51:33+07:00
- Feature: `booking-simulator` — SPEC v3.0.1 `APPROVED & LOCKED`, PLAN v3.0.0 `APPROVED`, TASKS v3.0.0 `APPROVED`
- Execution Record: `E-booking-simulator-T032..T036-A1` (`direct`, runtime identity `UNVERIFIED`)
- Trigger: persistence schema + business-data migration trên `BookingSimulatorDB` (REQ-143, SPEC §5.7, PLAN §17.7, AC-091)
- Trạng thái thực thi: **chưa áp dụng**. Không backup thật, không `database update`, không khởi động API trên DB thật. Chỉ có 6 câu `SELECT COUNT`/`SELECT TOP 1` chỉ đọc để đo tác động.

## 1. Migration

- Id: `20261206034011_BookingInformation` (file `src/BookingSimulator.Api/Infra/Persistence/Migrations/20261206034011_BookingInformation.cs`)
- DB thật hiện ở: `20261206021156_RoomStatusV2` (migration cuối trong `__EFMigrationsHistory`); `BookingInformation` là migration duy nhất đang pending.
- Chỉ `AddColumn` trên bảng `Bookings`; không đổi/xóa cột, bảng, index, không đụng `Rooms`, `BookingEvents`, `RoomMoveHistories`.

### 13 cột mới trên `Bookings`

| Cột | Kiểu | Null | Giá trị booking cũ |
| :--- | :--- | :--- | :--- |
| `GuestPhone` | nvarchar(20) | có | NULL |
| `GuestEmail` | nvarchar(254) | có | NULL |
| `GuestIdNumber` | nvarchar(30) | có | NULL |
| `BookingChannel` | nvarchar(20) | có | NULL |
| `OtaReference` | nvarchar(50) | có | NULL |
| `AdultCount` | int | không (default 0) | **= GuestCount** (backfill) |
| `ChildCount` | int | không (default 0) | 0 |
| `ExpectedArrivalTime` | time | có | NULL |
| `ExpectedDepartureTime` | time | có | NULL |
| `NightlyRate` | decimal(18,2) | có | NULL |
| `ExpectedTotal` | decimal(18,2) | có | NULL |
| `DepositAmount` | decimal(18,2) | có | NULL |
| `ActualCheckInAt` | datetime2 | có | NULL |

Backfill duy nhất: `UPDATE [Bookings] SET [AdultCount] = [GuestCount], [ChildCount] = 0;`. Không bịa điện thoại, giấy tờ, giá hay tổng tiền cho booking cũ (REQ-135).

## 2. Tác động lên dữ liệu hiện có (đọc, không ghi)

| Bảng | Số dòng hiện tại | Tác động |
| :--- | ---: | :--- |
| `Rooms` | 10 | Không đổi |
| `Bookings` | 5 (CANCELLED 1, CHECKED_OUT 3, IN_HOUSE 1) | +13 cột; 5 dòng được backfill `AdultCount`/`ChildCount`; `GuestName`, `GuestCount`, `Note`, trạng thái, ngày giữ nguyên |
| `BookingEvents` | 32 | Không đổi; payload outbound vẫn `schemaVersion` `1.1` |
| `RoomMoveHistories` | 7 | Không đổi |

Booking `IN_HOUSE` hiện có (1 dòng) sẽ chưa có giấy tờ/điện thoại; theo REQ-136 chỉ cần bổ sung khi nhận phòng mới, còn trả phòng/chuyển phòng/hủy vẫn chạy bình thường (đã có test hồi quy T036).

## 3. Bằng chứng diễn tập (DB cô lập)

- Test `tests/BookingSimulator.Api.Tests/Persistence/BookingInformationMigrationTests.cs` (T033), DB `BookingSimulatorDB_Test_<guid>` tự tạo và tự xóa, dữ liệu khách giả.
- Chuỗi: migrate tới `RoomStatusV2` → chèn dữ liệu cũ → `BACKUP ... COPY_ONLY, CHECKSUM` + `RESTORE VERIFYONLY ... WITH CHECKSUM` → migrate lên `BookingInformation` → số dòng 2/1/1/1 trước = sau, backfill đúng, 11 cột còn lại NULL, model mới đọc được booking cũ → `RESTORE ... WITH MOVE` sang DB tạm thứ hai: dữ liệu như trước, migration trở lại pending, không còn cột `GuestPhone`/`AdultCount`.
- Chi tiết: `plans/reports/evidence-261206-1105-booking-info-rehearsal.md`.
- Full suite sau T036: `dotnet test BookingSimulator.slnx -c Debug --nologo` = 255 PASS / 0 FAIL / 2 SKIP (AC `[IN]` BLOCKED, không tính PASS).

## 4. Kế hoạch thực thi (chỉ chạy ở T042 sau khi Human APPROVED và T041 xong)

1. **Điều kiện dừng API:** xác nhận không có tiến trình API nào giữ `BookingSimulatorDB` hoặc build (`netstat -ano` cổng 5220/5230 trống; chỉ dừng tiến trình do Agent khởi động, không đụng Vite của Human). Lưu ý `Program.cs` chạy `MigrateAsync` khi khởi động nên **không** khởi động API trước khi backup.
2. **Backup:** `BACKUP DATABASE [BookingSimulatorDB] TO DISK = N'<InstanceDefaultBackupPath>\BookingSimulatorDB_pre-BookingInformation_<yyMMdd-HHmm>.bak' WITH COPY_ONLY, CHECKSUM, INIT`; sau đó `RESTORE VERIFYONLY FROM DISK = ... WITH CHECKSUM` phải thành công; ghi kích thước và đường dẫn vào evidence. File `.bak` không commit.
3. **Snapshot trước:** đếm dòng 4 bảng (như mục 2) để so sánh sau.
4. **Áp dụng:** `dotnet tool run dotnet-ef database update 20261206034011_BookingInformation --project src/BookingSimulator.Api` (tại `D:\FULearning\Booking`).
5. **Kiểm tra sau:** không còn migration pending; số dòng 4 bảng không đổi; 5 booking có `AdultCount = GuestCount`, `ChildCount = 0`; 11 cột còn lại NULL; `GuestName`/`Note` không đổi.
6. **Rollback:** dừng API → `RESTORE DATABASE [BookingSimulatorDB] FROM DISK = <.bak> WITH REPLACE, CHECKSUM` (hoặc restore sang DB tạm để so sánh trước) → xác nhận migration `BookingInformation` lại pending → chạy lại build v trước. Không dùng `Down` làm đường rollback chính.
7. Sau đó mới chạy chín command, screenshot, docs, `/sdd-trace` và post-code review (T042).

## 5. Rủi ro

| # | Rủi ro | Giảm thiểu |
| :--- | :--- | :--- |
| 1 | API đang chạy tự `MigrateAsync` trước backup | Điều kiện dừng API (bước 1); chỉ khởi động API sau khi backup + `VERIFYONLY` xong |
| 2 | Booking cũ thiếu giấy tờ/điện thoại khi nhận phòng | Cho bổ sung lúc nhận phòng (REQ-131); có test hồi quy |
| 3 | Mất dữ liệu khi áp migration | Chỉ `AddColumn` + 1 `UPDATE`; backup COPY_ONLY + CHECKSUM; diễn tập restore thành công trên DB cô lập |
| 4 | Không có build trước đó để rollback ứng dụng (repo chưa có commit) | Rollback DB bằng restore; snapshot source trước T042 nếu Human yêu cầu |
| 5 | AC `[IN]` chưa kiểm chứng với HotelOps thật | BLOCKED, không tính PASS; payload outbound không đổi `1.1` |

## 6. Phạm vi không làm

Không reset `BookingSimulatorDB`, không sửa HotelOps2, không commit/push, không đổi payload outbound, không thêm màn hình hay package.

## AI Agent Recommendation
- Status: PENDING HUMAN REVIEW
- Scope: Áp migration `20261206034011_BookingInformation` (13 cột `Bookings` + backfill `AdultCount`) lên `BookingSimulatorDB` thật ở T042.
- Recommendation: APPROVED để T042 thực hiện đúng kế hoạch mục 4 (backup COPY_ONLY + CHECKSUM + VERIFYONLY, `dotnet tool run dotnet-ef database update`, rollback bằng restore). Trước đó hoàn thành T038..T041 trên DB cô lập.
- Evidence: Migration file; `BookingInformationMigrationTests` PASS và `plans/reports/evidence-261206-1105-booking-info-rehearsal.md`; full suite 255 PASS / 0 FAIL / 2 SKIP; đếm chỉ đọc DB thật (Rooms 10, Bookings 5, BookingEvents 32, RoomMoveHistories 7; migration cuối `RoomStatusV2`).
- Risks and assumptions: Mục 5. Giả định không có tiến trình ngoài Agent đang giữ `BookingSimulatorDB` khi áp; dữ liệu thật có thể đã thay đổi giữa lúc lập báo cáo và T042 nên bước 3/5 đếm lại.
- Alternatives considered: (1) áp ngay sau T033 — không chọn, cần Human gate; (2) để API tự `MigrateAsync` — không chọn vì không có backup trước; (3) dùng `Down` để rollback — không chọn, restore an toàn hơn.
- Required human decision: Ghi `APPROVED`/`REVISE`/`REJECTED` cho việc áp migration thật ở T042 (kèm backup), và xác nhận có cho chạy T042 sau khi T041 hoàn thành.

## Human Final Review
- Status: APPROVED
- Decision: Approve applying migration BookingInformation to BookingSimulatorDB at T042 with COPY_ONLY+CHECKSUM backup, VERIFYONLY, row-count comparison and restore-based rollback
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T11:47:00+07:00
- Follow-up: /add-execute --feature=booking-simulator --task=T042
