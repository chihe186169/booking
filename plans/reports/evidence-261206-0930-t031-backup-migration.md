# Evidence — T031 backup và migration RoomStatusV2 trên `BookingSimulatorDB`

- Thời điểm: 2026-12-06 (Asia/Ho_Chi_Minh). Server `localhost,1433` (SQL Server 2022, Windows auth).
- Human checkpoint: tranc (Project Owner), 2026-12-06 — phê duyệt backup + migration `RoomStatusV2` và chuyển 3 phòng `AVAILABLE` → `DIRTY`; không phê duyệt E2E ghi dữ liệu trên DB thật.

## 1. Tiền điều kiện
- Không có process `dotnet` nào chạy; `sys.dm_exec_sessions` cho `BookingSimulatorDB` = 0 session (ngoài session kiểm tra). Vite dev server của người dùng (cổng 5173) không ghi DB, không bị dừng.

## 2. Backup
- Lệnh: `BACKUP DATABASE [BookingSimulatorDB] TO DISK = N'<path>' WITH COPY_ONLY, CHECKSUM, INIT` → exit 0, 682 pages.
- File: `C:\Program Files\Microsoft SQL Server\MSSQL16.CHI\MSSQL\Backup\BookingSimulatorDB_pre-RoomStatusV2_261206-0930.bak` (5 758 976 bytes).
- Bắt đầu/kết thúc: 2026-12-06 09:30:04 (msdb `backupset`: `is_copy_only = 1`, `has_backup_checksums = 1`).
- `RESTORE VERIFYONLY ... WITH CHECKSUM` → exit 0, "The backup set on file 1 is valid."

## 3. Source/build version trước migration
- Repository chưa có commit Git; bản build v1.0.3 trước T025 **không được lưu giữ** (thư mục `bin` đã được build lại trong T025..T030). Không có cách khôi phục chắc chắn mã nguồn v1.0.3.
- Đã lưu snapshot nguồn + build hiện tại (mã chạy với schema mới) trước khi migrate: `plans/reports/source-snapshot-261206-0930-pre-roomstatusv2.zip` (86 245 224 bytes, SHA-256 `DB80CF769C088CD476A8E5A47FDFE0FD2E93C598D91583D624574F27F9B81F13`; loại trừ `node_modules`, `dist`, `obj`, `.git`, `plans`). **Không commit file zip này.**
- Rollback dữ liệu: `RESTORE DATABASE [BookingSimulatorDB] FROM DISK = N'<file .bak trên>' WITH REPLACE` khi API đã dừng (quy trình đã diễn tập ở T025). Sau restore, **không khởi động API hiện tại** (startup `MigrateAsync` sẽ migrate lại); chạy ứng dụng trên dữ liệu cũ cần mã v1.0.3, vốn không còn.

## 4. Migration
- Lệnh: `dotnet tool run dotnet-ef database update 20261206021156_RoomStatusV2 --project src/BookingSimulator.Api --connection <BookingSimulatorDB>` (thay cho startup `MigrateAsync` để chỉ áp migration, không seed, không khởi động API).
- `migrations list` trước: chỉ `20261206021156_RoomStatusV2 (Pending)`. Kết quả: "Applying migration '20261206021156_RoomStatusV2'. Done." exit 0 (09:30:19 → 09:30:23).

## 5. So sánh trước/sau (diff của snapshot)
Chỉ các dòng sau thay đổi:
- `__EFMigrationsHistory` thêm `20261206021156_RoomStatusV2`.
- `AVAILABLE 3 → 0`, `DIRTY 4 → 7`; `OCCUPIED 1`, `OUT_OF_SERVICE 1`, `READY 1` giữ nguyên; tổng 10 phòng.
- Phòng `101`, `203`, `302`: `AVAILABLE` → `DIRTY`; `IsBlocked`, `TurnoverNo`, `CurrentBookingId`, `LastStatusSource` không đổi. Phòng 203 **không** bị ghi thành `MAINTENANCE`.
- `RoomMoveHistories` thêm 3 cột nullable `Reason`, `SourceRoomCondition`, `SourceStatusAfter`; số dòng giữ 2.
- `Bookings` (4), `BookingEvents` (16), `InboundReceipts` (0), `IntegrationSettings` (1): số dòng và `CHECKSUM_AGG(BINARY_CHECKSUM(*))` giống hệt trước migration. Chế độ vẫn `STANDALONE`.

## 6. Snapshot trước migration
```text
-- migrations
MigrationId
-----------
20261205171526_InitialCreate
20261205182000_AlignBookingEventsForInbound
-- room status counts
Status|N
------|-
AVAILABLE|3
DIRTY|4
OCCUPIED|1
OUT_OF_SERVICE|1
READY|1
-- total rooms
 
-
10
-- rooms
RoomCode|Status|IsBlocked|TurnoverNo|CurrentBookingId|LastStatusSource
--------|------|---------|----------|----------------|----------------
101|AVAILABLE|0|1|NULL|SEED
102|DIRTY|0|3|NULL|SIMULATOR
103|DIRTY|0|1|NULL|SEED
104|READY|1|1|NULL|SEED
201|OCCUPIED|0|2|11|SIMULATOR
202|DIRTY|0|1|NULL|SEED
203|AVAILABLE|0|1|NULL|SEED
204|OUT_OF_SERVICE|0|1|NULL|SEED
301|DIRTY|0|2|NULL|SIMULATOR
302|AVAILABLE|0|1|NULL|SEED
-- table counts / checksums
 | | 
-|-|-
Bookings|4|1159980364
BookingEvents|16|1424558286
InboundReceipts|0|NULL
RoomMoveHistories|2|NULL
IntegrationSettings|1|1485146194
-- booking status
Status| 
------|-
CANCELLED|1
CHECKED_OUT|2
IN_HOUSE|1
-- RoomMoveHistories columns
name
----
RoomMoveHistoryId
BookingId
FromRoomId
ToRoomId
MovedAt
-- mode
Mode
----
STANDALONE

```

## 7. Snapshot sau migration
```text
-- migrations
MigrationId
-----------
20261205171526_InitialCreate
20261205182000_AlignBookingEventsForInbound
20261206021156_RoomStatusV2
-- room status counts
Status|N
------|-
DIRTY|7
OCCUPIED|1
OUT_OF_SERVICE|1
READY|1
-- total rooms
 
-
10
-- rooms
RoomCode|Status|IsBlocked|TurnoverNo|CurrentBookingId|LastStatusSource
--------|------|---------|----------|----------------|----------------
101|DIRTY|0|1|NULL|SEED
102|DIRTY|0|3|NULL|SIMULATOR
103|DIRTY|0|1|NULL|SEED
104|READY|1|1|NULL|SEED
201|OCCUPIED|0|2|11|SIMULATOR
202|DIRTY|0|1|NULL|SEED
203|DIRTY|0|1|NULL|SEED
204|OUT_OF_SERVICE|0|1|NULL|SEED
301|DIRTY|0|2|NULL|SIMULATOR
302|DIRTY|0|1|NULL|SEED
-- table counts / checksums
 | | 
-|-|-
Bookings|4|1159980364
BookingEvents|16|1424558286
InboundReceipts|0|NULL
RoomMoveHistories|2|NULL
IntegrationSettings|1|1485146194
-- booking status
Status| 
------|-
CANCELLED|1
CHECKED_OUT|2
IN_HOUSE|1
-- RoomMoveHistories columns
name
----
RoomMoveHistoryId
BookingId
FromRoomId
ToRoomId
MovedAt
Reason
SourceRoomCondition
SourceStatusAfter
-- mode
Mode
----
STANDALONE

```
