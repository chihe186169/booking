# Evidence T056 — áp migration `MultiDimensionalRoomStatus` lên `BookingSimulatorDB` và nghiệm thu

Ngày: 2026-12-06. Human Migration Gate đã APPROVED (tranc, Project Owner): `.sdd/reviews/migration-gate-booking-simulator-261206-1530.md`.

## 1. Điều kiện an toàn trước khi áp

| Kiểm tra | Kết quả |
| :--- | :--- |
| Cơ sở dữ liệu đích | `BookingSimulatorDB` (instance `localhost,1433`) |
| Phiên bản schema | v3: 4 migration (`InitialCreate` … `BookingInformation`), cột `Rooms.Occupancy` chưa tồn tại |
| Phiên đang giữ DB | 0 phiên người dùng khác |
| Tiến trình API/Vite | Không; cổng 5220, 5230, 5173, 4173 trống |
| Baseline v3 | `verify-manifest.ps1` → `checked=370 mismatches=0` |

## 2. Sao lưu mới ngay trước khi áp

| Mục | Giá trị |
| :--- | :--- |
| Lệnh | `BACKUP DATABASE [BookingSimulatorDB] ... WITH COPY_ONLY, CHECKSUM, INIT` |
| File | `C:\Program Files\Microsoft SQL Server\MSSQL16.CHI\MSSQL\Backup\BookingSimulatorDB-pre-v4-t056-261206-1746.bak` |
| Kích thước | 5,689,344 byte (682 trang) |
| SHA-256 | `8172004373B5345AAB62F6C5CF71E03DD3C8D21245A9249ECBD97DAF27C47F3E` |
| `RESTORE VERIFYONLY ... WITH CHECKSUM` | "The backup set on file 1 is valid." |

Bản sao lưu diễn tập cũ `BookingSimulatorDB-pre-v4-20261206.bak` vẫn giữ nguyên. File `.bak` nằm ngoài Git.

## 3. Snapshot trước và sau (số dòng và `CHECKSUM_AGG` trên cột v3)

| Bảng | Số dòng trước | Số dòng sau | Checksum trước | Checksum sau |
| :--- | ---: | ---: | ---: | ---: |
| Rooms | 10 | 10 | 1745055065 | 1745055065 |
| Bookings | 6 | 6 | 1016226937 | 1016226937 |
| BookingEvents | 37 | 37 | -741486752 | -741486752 |
| RoomMoveHistories | 8 | 8 | 1627006348 | 1627006348 |
| IntegrationSettings | 1 | 1 | -1215228894 | -1215228894 |
| InboundReceipts | 0 | 0 | — | — |

Trước khi áp, phân bố `Rooms.Status`: CLEANING 1, INSPECTION 1, MAINTENANCE 4, OCCUPIED 1, OUT_OF_SERVICE 1, READY 2.

## 4. Áp migration

Lệnh (đường đã diễn tập): `dotnet tool run dotnet-ef database update 20261206073156_MultiDimensionalRoomStatus --project src/BookingSimulator.Api` tại `D:\FULearning\Booking`. Kết quả: `Applying migration ... Done.`, exit 0.

## 5. Kiểm tra sau khi áp

- `__EFMigrationsHistory`: 5 dòng, dòng cuối `20261206073156_MultiDimensionalRoomStatus`.
- Backfill đúng bảng ánh xạ SPEC §5.8:

| Status cũ | Occupancy | Cleaning | Maintenance | IsBlocked | IsOutOfService | HasOpenIssue | Số phòng |
| :--- | :--- | :--- | :--- | :---: | :---: | :---: | ---: |
| CLEANING | VACANT | CLEANING | NONE | 0 | 0 | 0 | 1 |
| INSPECTION | VACANT | INSPECTION | NONE | 0 | 0 | 0 | 1 |
| MAINTENANCE | VACANT | DIRTY | IN_PROGRESS | 0 | 0 | 0 | 4 |
| OCCUPIED | OCCUPIED | NULL | NONE | 0 | 0 | 0 | 1 |
| OUT_OF_SERVICE | VACANT | DIRTY | NONE | 0 | 1 | 0 | 1 |
| READY | VACANT | CLEAN | NONE | 0 | 0 | 0 | 1 |
| READY (đang khóa) | VACANT | CLEAN | NONE | 1 | 0 | 0 | 1 |

  Số liệu lấy bằng `GROUP BY` chỉ đọc trên DB thật sau migration. Cột `Status` cũ giữ nguyên giá trị.
- Bảng mới `GuestSupportRequests` (0 dòng), `RoomHistoryEvents` (0 dòng); 6 index mới có đủ; `BookingEvents.Status` và `EventType` rộng 60 byte (= `nvarchar(30)`).
- `DBCC CHECKDB (BookingSimulatorDB) WITH NO_INFOMSGS`: không lỗi, exit 0.
- Checksum 5 bảng v3: không đổi (mục 3).

## 6. Chín command của PLAN §1 (sau khi áp)

| # | Lệnh | Kết quả |
| :--- | :--- | :--- |
| 1 | `dotnet restore BookingSimulator.slnx` | exit 0 |
| 2 | `dotnet build BookingSimulator.slnx -c Debug --nologo` | exit 0, 0 warning, 0 error |
| 3 | `dotnet test BookingSimulator.slnx -c Debug --nologo` | exit 0: 318 PASS, 0 FAIL, 2 SKIP (`Real_hotelops_*`, BLOCKED) |
| 4 | `npm install` (web) | exit 0, 0 vulnerabilities |
| 5 | `npm run typecheck` | exit 0 |
| 6 | `npm run lint` | exit 0: 0 error, 12 warning (`react-refresh/only-export-components` trong `BookingFormModal.tsx`) |
| 7 | `npm run test` | exit 0: 87 PASS (12 file) |
| 8 | `npm run build` | exit 0 |
| 9 | `npm run test:e2e` | exit 0: 8 PASS, 0 skip |

An toàn dữ liệu của lệnh 3 và 9: xUnit dùng DB `BookingSimulatorDB_Test_<guid>` tự tạo/xóa; Playwright chạy với API cổng 5230 trên `BookingSimulatorDB_Test_e2e_t056` (đã xóa sau khi chạy) và `E2E_ISOLATED_DB` đặt đúng tiền tố test (lần chạy đầu thiếu biến này nên 7 test bị bỏ qua, đã chạy lại và không tính). Sau cả hai, snapshot DB thật không đổi.

## 7. Khởi động v4 trên DB thật (chỉ đọc)

`npm run dev` → API `http://localhost:5220`, Vite `http://127.0.0.1:5173` (proxy `/api` OK). `GET /api/rooms` trả 10 phòng với bốn chiều đúng bảng backfill; `GET /api/bookings` trả 6 booking. Không tạo booking, không đổi dữ liệu: snapshot sau khi khởi động API trùng snapshot trước; `GuestSupportRequests` và `RoomHistoryEvents` vẫn 0 dòng.

## 8. Rollback (nếu cần)

1. Dừng API và Vite.
2. `RESTORE DATABASE [BookingSimulatorDB] FROM DISK = N'<đường dẫn .bak ở mục 2>' WITH REPLACE, CHECKSUM`.
3. Xác nhận `__EFMigrationsHistory` còn 4 dòng và `MultiDimensionalRoomStatus` pending lại.
4. Dựng lại mã nguồn v3 từ `D:\FULearning\Booking-v3-baseline\` theo `RESTORE.md` (`MANIFEST.sha256` SHA-256 `A32E9F48826D4EE8806242BDA13AE82B4DA3B4F24998913CDD20196F2CFA88DA`).

Không dùng `Down`. Script idempotent thay thế đường EF: `plans/reports/migration-v4-idempotent-261206.sql` (chạy bằng `sqlcmd -b`; bằng chứng diễn tập thủ công).
