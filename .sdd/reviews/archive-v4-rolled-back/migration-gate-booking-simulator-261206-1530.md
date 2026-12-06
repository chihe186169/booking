# Human Migration Gate — booking-simulator T055 (migration `MultiDimensionalRoomStatus`)

- Ngày lập: 2026-12-06T15:30:00+07:00
- Feature: `booking-simulator` — SPEC v4.0.1 `APPROVED & LOCKED`, PLAN v4.0.1 `APPROVED`, TASKS v4.0.0 `APPROVED`
- Execution Record: T043..T054 (`direct`, runtime identity `UNVERIFIED`)
- Trigger: persistence schema + business-data migration trên `BookingSimulatorDB` (REQ-241..REQ-248, SPEC §5.10, PLAN §18.7)
- Trạng thái thực thi: **chưa áp dụng lên `BookingSimulatorDB`**. Trên DB thật chỉ có: một lệnh `BACKUP ... COPY_ONLY` (không đổi dữ liệu, không đổi chuỗi backup) và các câu `SELECT` chỉ đọc. Mọi diễn tập chạy trên bản restore của backup đó. T056 chưa bắt đầu.

## 1. Kết quả kiểm thử (sau T054)

| Lệnh | Kết quả |
| :--- | :--- |
| `dotnet test BookingSimulator.slnx --nologo` | 318 PASS / 0 FAIL / 2 SKIP (hai test cần HotelOps thật: AC `[IN]` **BLOCKED**, không tính PASS) |
| `dotnet test --filter FullyQualifiedName~MultiDimensional` | 1 PASS (`MultiDimensionalRoomStatusMigrationTests`, DB cô lập tự tạo/xóa) |
| `npx tsc -b` (web) | 0 lỗi |
| `npx oxlint` (web) | 0 error |
| `npx vitest run` (web) | 12 file, 87 test PASS |
| `npx playwright test` (web, API cổng 5230, DB cô lập) | 8 PASS, 0 skip |
| Ảnh chụp 1440/390 | 16 ảnh trong `plans/reports/screenshots-t054/`, không cuộn ngang |

Evidence từng task: `plans/reports/evidence-261206-1455-t044-domain.md`, `…t045-persistence.md`, `…t046-room-lifecycle.md`, `…t047-room-move.md`, `…t048-guest-support.md`, `…t049-integration.md`, `…t050-interface.md`, `evidence-261206-1530-t051-frontend-base.md`, `evidence-261206-1700-t052-room-board-detail-move-simulation.md`, `evidence-261206-1740-t053-booking-detail-support-integration.md`, `evidence-261206-1520-t054-e2e-browser-verification.md`.

## 2. Tóm tắt post-code review (T044..T054)

- Mỗi task đã có review riêng trong evidence; không còn finding mở.
- Clean Architecture giữ nguyên: Interface gọi UseCase, UseCase phụ thuộc port, Infra triển khai port, Domain không phụ thuộc adapter.
- UI: Booking Detail và Room Detail là trang riêng; chỉ còn hộp thoại căn giữa (đã xóa drawer); không còn chuỗi "Phòng bẩn"; giữ 3 mục sidebar; không có trang Support toàn cục; catalog hỗ trợ lấy từ backend.
- Standalone mô phỏng mọi bước hỗ trợ và trạng thái phòng; Integrated chỉ cho tạo và hủy yêu cầu hỗ trợ. Tạo yêu cầu hỗ trợ không đổi trạng thái phòng.
- **Finding phát hiện khi lập gate (đã sửa):** script idempotent sinh từ migration lỗi `Invalid column name 'IsOutOfService'/'HasOpenIssue'`, vì `ADD COLUMN` và `UPDATE` backfill nằm cùng một batch nên SQL Server biên dịch `UPDATE` trước khi cột tồn tại (`dotnet ef database update` không bị vì tách batch). Đã bọc câu `UPDATE` bằng `EXEC(N'…')` trong `src/BookingSimulator.Api/Infra/Persistence/Migrations/20261206073156_MultiDimensionalRoomStatus.cs`. Không đổi model/snapshot. Migration chưa từng được áp lên DB thật nên không có tác động ngược. Sau sửa: xUnit 318 PASS và cả hai đường áp dụng (mục 5) cho kết quả giống hệt.
- Ghi nhận không chặn: ở Standalone, booking đã trả phòng vẫn hiện nút chuyển bước cho yêu cầu hỗ trợ còn mở (mô phỏng phản hồi HotelOps); backend là nguồn quyết định cuối.
- Hạn chế: test tự động chỉ phủ đường EF; đường script idempotent được diễn tập thủ công (mục 5), chưa có test xUnit riêng.

## 3. Migration và tác động schema

- Id: `20261206073156_MultiDimensionalRoomStatus`. DB thật hiện ở `20261206034011_BookingInformation` (4 migration trong `__EFMigrationsHistory`); đây là migration duy nhất đang pending.
- `Rooms` thêm: `Occupancy` (mặc định `VACANT`), `Cleaning`, `CleaningUpdatedAt`, `Maintenance` (mặc định `NONE`), `MaintenanceUpdatedAt`, `IsOutOfService`, `HasOpenIssue`.
- `RoomMoveHistories` thêm: `SourceCleaningAfter`, `SourceMaintenanceAfter`, `SourceTurnoverNo` (nullable).
- `InboundReceipts` thêm: `RequestCode`, `ResultByDimension`, `SchemaVersion` (nullable).
- `Bookings`: AdultCount/ChildCount chuyển nullable cho dữ liệu cũ (giá trị v3 giữ nguyên).
- `BookingEvents.Status` và `EventType`: nới `nvarchar(20)` → `nvarchar(30)` (chỉ mở rộng, không mất dữ liệu).
- Bảng mới: `GuestSupportRequests`, `RoomHistoryEvents` (rỗng sau migration; không có khóa ngoại theo thiết kế, migration không có `AddForeignKey`). Thêm 6 index.
- Không xóa cột/bảng nào có dữ liệu v3.

### Backfill (SPEC §5.8) từ `Rooms.Status` cũ

| `Status` cũ | `Occupancy` | `Cleaning` | `Maintenance` | `IsOutOfService` |
| :--- | :--- | :--- | :--- | :--- |
| OCCUPIED | OCCUPIED | NULL | NONE | 0 |
| RESERVED | RESERVED | CLEAN | NONE | 0 |
| READY | VACANT | CLEAN | NONE | 0 |
| DIRTY / CLEANING / INSPECTION | VACANT | cùng tên | NONE | 0 |
| MAINTENANCE | VACANT | DIRTY | IN_PROGRESS | 0 |
| OUT_OF_SERVICE | VACANT | DIRTY | NONE | 1 |

`HasOpenIssue` = 0. Không đặt `*UpdatedAt`, không tạo lịch sử; giữ nguyên `Status`, `IsBlocked`, `TurnoverNo`, `CurrentBookingId`. `MAINTENANCE` không tự thành `CLEAN`; nghĩa vụ dọn vẫn được bảo toàn (AS-21).

## 4. Tác động lên dữ liệu hiện có (đọc, không ghi)

| Bảng | Số dòng hiện tại | Tác động |
| :--- | ---: | :--- |
| `Rooms` | 10 | +7 cột, 10 dòng được backfill; cột v3 không đổi |
| `Bookings` | 6 | Không đổi giá trị |
| `BookingEvents` | 37 | Không đổi (chỉ nới độ rộng cột) |
| `RoomMoveHistories` | 8 | Không đổi; 3 cột mới NULL |
| `IntegrationSettings` | 1 | Không đổi |
| `InboundReceipts` | 0 | Không đổi |

## 5. Diễn tập trên bản restore của backup thật (DB cô lập)

Đã xóa toàn bộ DB diễn tập sau khi lấy kết quả; chỉ còn `BookingSimulatorDB` và file backup.

1. **Backup (chỉ đọc DB thật):** `BACKUP DATABASE [BookingSimulatorDB] ... WITH COPY_ONLY, CHECKSUM, INIT` → `C:\Program Files\Microsoft SQL Server\MSSQL16.CHI\MSSQL\Backup\BookingSimulatorDB-pre-v4-20261206.bak` (5.689.344 byte, 682 trang). `RESTORE VERIFYONLY ... WITH CHECKSUM`: "The backup set on file 1 is valid". File `.bak` không commit.
2. **Restore:** sang `BookingSimulatorDB_Rehearsal_20261206` (`WITH MOVE`). Snapshot bản restore **trùng khớp tuyệt đối** với DB thật (đếm dòng và `CHECKSUM_AGG` mọi cột v3 của 5 bảng).
3. **Đường EF:** `dotnet tool run dotnet-ef database update --project src/BookingSimulator.Api --connection <DB diễn tập>` → "Applying migration '20261206073156_MultiDimensionalRoomStatus'. Done."
4. **Đường script:** chạy `plans/reports/migration-v4-idempotent-261206.sql` trên bản restore thứ hai: exit 0; **chạy lại lần hai: exit 0, không đổi gì** (idempotent). Kết quả 9 cột chiều trạng thái của 10 phòng **giống hệt** đường EF (diff = 0).
5. **Bảo toàn dữ liệu (cả hai đường):** số dòng 10/6/37/8/1 và checksum cột v3 trước = sau:

   | Bảng | Dòng | `CHECKSUM_AGG` trước = sau |
   | :--- | ---: | ---: |
   | Rooms | 10 | 1745055065 |
   | Bookings | 6 | 1016226937 |
   | BookingEvents | 37 | -741486752 |
   | RoomMoveHistories | 8 | 1627006348 |
   | IntegrationSettings | 1 | -1215228894 |

   Sau migration: `__EFMigrationsHistory` = 5 dòng; `DBCC CHECKDB` sạch; 0 phòng lệch `Occupancy` so với `Status` cũ; 0 phòng `OCCUPIED` thiếu booking; 0 `CurrentBookingId` sai phòng; `GuestSupportRequests` và `RoomHistoryEvents` rỗng.
   Kết quả phòng sau backfill: 101/102/201/301 (`MAINTENANCE`) → `Maintenance=IN_PROGRESS`, `Cleaning=DIRTY`; 103 → `INSPECTION`; 202 → `CLEANING`; 104/203 → `CLEAN` (104 vẫn `IsBlocked=1`); 204 → `IsOutOfService`; 302 `OCCUPIED` → `Cleaning=NULL`.
6. **Rollback rehearsal:** `RESTORE DATABASE ... WITH REPLACE` bản diễn tập từ cùng `.bak` → `__EFMigrationsHistory` về 4 dòng, cột `Occupancy` không còn, snapshot trùng DB thật.

## 6. Tính toàn vẹn baseline v3

- Đường dẫn: `D:\FULearning\Booking-v3-baseline\` (có `MANIFEST.sha256`, `RESTORE.md`, `verify-manifest.ps1`).
- `verify-manifest.ps1` chạy lại lúc 2026-12-06 sau T054: **`checked=370 mismatches=0`**.
- SHA-256 của `MANIFEST.sha256`: `A32E9F48826D4EE8806242BDA13AE82B4DA3B4F24998913CDD20196F2CFA88DA`.

## 7. Script idempotent

- Tệp: `plans/reports/migration-v4-idempotent-261206.sql` (623 dòng, sinh bằng `dotnet tool run dotnet-ef migrations script --idempotent --project src/BookingSimulator.Api --output plans/reports/migration-v4-idempotent-261206.sql`). Bọc từng migration bằng `IF NOT EXISTS (... __EFMigrationsHistory ...)`; chỉ phần `20261206073156_MultiDimensionalRoomStatus` thực sự chạy trên DB thật.
- Đã chứng minh chạy hai lần liên tiếp an toàn (mục 5.4).

## 8. Kế hoạch thực thi (chỉ ở T056, sau khi Human APPROVED)

1. **Dừng API:** xác nhận cổng 5220/5230 trống (hiện đã trống; Vite 5173 của repo cũng đã dừng). `Program.cs` chạy `MigrateAsync` khi khởi động nên **không** khởi động API trên DB thật trước khi backup xong.
2. **Backup mới ngay trước khi áp:** `BACKUP DATABASE [BookingSimulatorDB] TO DISK = N'<InstanceDefaultBackupPath>\BookingSimulatorDB-pre-v4-<yyMMdd-HHmm>.bak' WITH COPY_ONLY, CHECKSUM, INIT` rồi `RESTORE VERIFYONLY ... WITH CHECKSUM`. (Backup 20261206 ở trên chỉ là đầu vào diễn tập; dữ liệu có thể đổi nên lấy backup mới.)
3. **Snapshot trước:** đếm dòng và `CHECKSUM_AGG` cột v3 (như mục 5.2).
4. **Áp dụng:** `dotnet tool run dotnet-ef database update 20261206073156_MultiDimensionalRoomStatus --project src/BookingSimulator.Api` (tại `D:\FULearning\Booking`); đường dự phòng: chạy `plans/reports/migration-v4-idempotent-261206.sql` bằng `sqlcmd -b`.
5. **Kiểm tra sau:** không còn migration pending; số dòng và checksum cột v3 không đổi; bảng chiều trạng thái đúng mục 3; chín command của Architecture Profile; cập nhật `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; `/sdd-trace` REQ-144..REQ-252; post-code review; Human Final Review.
6. **Rollback:** dừng API → `RESTORE DATABASE [BookingSimulatorDB] FROM DISK = <.bak> WITH REPLACE, CHECKSUM` (hoặc restore sang DB tạm để so sánh trước) → xác nhận migration lại pending → build v3 từ baseline theo `D:\FULearning\Booking-v3-baseline\RESTORE.md`. Không dùng `Down` làm đường rollback chính (`Down` thu hẹp `BookingEvents.Status/EventType` về 20 ký tự, có thể lỗi nếu đã có giá trị dài hơn).

## 9. Rủi ro

| # | Rủi ro | Giảm thiểu |
| :--- | :--- | :--- |
| 1 | API đang chạy tự `MigrateAsync` trước backup | Điều kiện dừng API; chỉ khởi động API sau backup + `VERIFYONLY` + áp migration |
| 2 | Dữ liệu thật đổi giữa lúc lập gate và T056 | Backup mới + snapshot lại ở T056; so sánh trước/sau |
| 3 | Phòng `MAINTENANCE`/`OUT_OF_SERVICE` cũ bị hiểu sai chiều | Bảng backfill mục 3 đã diễn tập trên bản sao dữ liệu thật; không tự đặt `CLEAN`, không bịa lịch sử |
| 4 | Script idempotent chưa có test tự động | Đã diễn tập hai lần liên tiếp và đối chiếu với đường EF (diff = 0); T056 dùng đường EF làm chính |
| 5 | Chưa có commit để rollback ứng dụng | Rollback DB bằng restore; build v3 từ baseline đã xác minh (370 file, 0 lệch) |
| 6 | AC `[IN]` chưa kiểm chứng với HotelOps thật | BLOCKED, không tính PASS |

## 10. Phạm vi không làm

Không reset `BookingSimulatorDB`, không sửa HotelOps, không commit/push, không bắt đầu T056, không áp migration lên DB thật trước khi Human APPROVED.

## AI Agent Recommendation
- Status: PENDING HUMAN REVIEW
- Scope: Áp migration `20261206073156_MultiDimensionalRoomStatus` (7 cột `Rooms`, 3 cột `RoomMoveHistories`, 3 cột `InboundReceipts`, 2 bảng mới, nới 2 cột `BookingEvents`, backfill 4 chiều trạng thái) lên `BookingSimulatorDB` thật ở T056.
- Recommendation: APPROVED để T056 thực hiện đúng kế hoạch mục 8 (backup mới COPY_ONLY + CHECKSUM + VERIFYONLY, `dotnet tool run dotnet-ef database update`, rollback bằng restore).
- Evidence: mục 1 (318 xUnit, 87 Vitest, 8 Playwright, tsc/oxlint sạch), mục 5 (diễn tập trên bản restore backup thật: dữ liệu v3 bảo toàn, hai đường áp dụng giống hệt, script idempotent chạy hai lần, rollback bằng restore), mục 6 (`checked=370 mismatches=0`), script `plans/reports/migration-v4-idempotent-261206.sql`.
- Risks and assumptions: mục 9. Giả định không có tiến trình ngoài Agent giữ `BookingSimulatorDB` khi áp.
- Alternatives considered: (1) để API tự `MigrateAsync` — không chọn vì không có backup trước; (2) dùng `Down` để rollback — không chọn, restore an toàn hơn; (3) áp bằng script thay vì EF — giữ làm đường dự phòng, EF là đường chính vì đã có test tự động.
- Required human decision: Ghi `APPROVED`/`REVISE`/`REJECTED` cho việc áp migration thật ở T056 (kèm backup mới) và cho phép bắt đầu T056.

## Human Final Review
- Status: APPROVED
- Decision: Approve applying migration MultiDimensionalRoomStatus to BookingSimulatorDB at T056 with a fresh COPY_ONLY+CHECKSUM backup, VERIFYONLY, row-count and checksum comparison, and restore-based rollback
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T18:00:00+07:00
- Follow-up: /add-execute --feature=booking-simulator --task=T056
