# Post-code Review — booking-simulator v4.0.0 (T043..T056, 2026-12-06)

Spec 4.0.1 (APPROVED & LOCKED) · Plan 4.0.1 · Tasks 4.0.0 · Status: PENDING HUMAN REVIEW

## Scope

Changed boundary của v4 (T044..T056; T043 là baseline ngoài repo):
- Backend: Domain bốn chiều trạng thái phòng (Occupancy, Cleaning, Maintenance, cờ IsBlocked/IsOutOfService/HasOpenIssue; `RoomStatus` chỉ là projection đọc), Room Move 5 nhánh, Guest Support 6 trạng thái, `RoomHistoryEvents`, outbound schema 1.2 (inbound nhận 1.0/1.1/1.2), controller và DTO.
- Persistence: migration `20261206073156_MultiDimensionalRoomStatus` (backfill bọc `EXEC`), bảng `GuestSupportRequests`, `RoomHistoryEvents`, cột mới ở `Rooms`, nới `BookingEvents.Status`/`EventType`.
- Frontend: Room Board, Room Detail, Room Move, mô phỏng, Booking Detail (tab Thông tin/Hỗ trợ/Lịch sử), Integration chi tiết; E2E Playwright viết lại.
- T056 trên `BookingSimulatorDB`: backup `COPY_ONLY, CHECKSUM`, `RESTORE VERIFYONLY`, áp migration, đối chiếu số dòng và checksum, `DBCC CHECKDB`.
- Tài liệu: `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` (Mục 0 mới cho v4; Mục 1–11 còn mô tả v3 và có banner chỉ về Mục 0), `TASKS.md`, `.sdd/README.md`.
- Không đổi trong T056: mã nguồn, SPEC, PLAN. Không đụng HotelOps2, không gửi sự kiện tới HotelOps thật, không commit/push.

## Recommendation

Chấp thuận nghiệm thu v4 với các rủi ro còn lại ở dưới. Migration thật không làm lệch dữ liệu: số dòng và checksum cột v3 giống hệt trước khi áp; backfill khớp SPEC §5.8; `DBCC CHECKDB` sạch; chín command đều exit 0 (không có test FAIL).

## Evidence

### Migration thật
Chi tiết ở `plans/reports/evidence-261206-t056-migration-and-verification.md`. Tóm tắt:
- Backup: `C:\Program Files\Microsoft SQL Server\MSSQL16.CHI\MSSQL\Backup\BookingSimulatorDB-pre-v4-t056-261206-1746.bak`, 5,689,344 byte, SHA-256 `8172004373B5345AAB62F6C5CF71E03DD3C8D21245A9249ECBD97DAF27C47F3E`, `VERIFYONLY` hợp lệ.
- `__EFMigrationsHistory`: 4 → 5 dòng. Số dòng Rooms/Bookings/BookingEvents/RoomMoveHistories/IntegrationSettings/InboundReceipts: 10/6/37/8/1/0 trước và sau; checksum cột v3 không đổi.
- Backfill: 4 phòng MAINTENANCE → Cleaning DIRTY + Maintenance IN_PROGRESS; OUT_OF_SERVICE → IsOutOfService = 1; READY khóa giữ IsBlocked = 1; mọi giá trị `Status` cũ giữ nguyên.
- Baseline v3: `D:\FULearning\Booking-v3-baseline\` (`verify-manifest.ps1` → `checked=370 mismatches=0`).

### Chín command (PLAN §1)
| # | Lệnh | Kết quả |
| :--- | :--- | :--- |
| 1 | `dotnet restore` | exit 0 |
| 2 | `dotnet build` | exit 0 |
| 3 | `dotnet test` | exit 0 — 318 PASS / 0 FAIL / 2 SKIP |
| 4 | `npm install` | exit 0, 0 vulnerabilities |
| 5 | `npm run typecheck` | exit 0 |
| 6 | `npm run lint` | exit 0 — 0 error / 12 warning |
| 7 | `npm run test` | exit 0 — 87 PASS |
| 8 | `npm run build` | exit 0 |
| 9 | `npm run test:e2e` | exit 0 — 8/8 PASS (DB cô lập) |

### Tổng kết kiểm thử
PASS 413 (318 xUnit + 87 Vitest + 8 Playwright) · FAIL 0 · SKIP 2 (`Real_hotelops_*`) · BLOCKED: AC `[IN]` cần HotelOps thật.

### Trace / lint / sync
- Trace: `.sdd/reviews/trace-booking-simulator-261206-t056.md` — 50/109 REQ có tham chiếu literal trong mã; 59/109 chỉ theo nhóm, không tuyên bố COVERED. TRACE-T1 (test không chứa literal REQ/AC).
- Lint: 0 error / 12 warning (`react-refresh/only-export-components`).
- Sync: `/sdd-sync` chưa chạy; contract không đổi trong T056.

### Khởi động
`npm run dev`: API `http://localhost:5220`, frontend `http://localhost:5173`; chỉ đọc, không tạo booking, `GuestSupportRequests` và `RoomHistoryEvents` vẫn 0 dòng.

## Risks and assumptions

- 59/109 REQ chưa truy vết literal (TRACE-T1); không có kiểm chứng riêng từng REQ này trong báo cáo.
- `InboundReceipts` có 0 dòng nên việc bảo toàn bản ghi inbound không được chứng minh bằng dữ liệu.
- Script idempotent chỉ có bằng chứng diễn tập thủ công; đường áp thật dùng `dotnet-ef`.
- AC `[IN]` và hai test `Real_hotelops_*` BLOCKED; outbound 1.2 chưa được HotelOps thật xác nhận.
- Booking đã trả phòng ở Standalone vẫn hiện nút chuyển bước Guest Support; yêu cầu hỗ trợ còn mở sau check-out/chuyển phòng được chấp nhận theo thiết kế (không tự hủy).
- Repository chưa có commit nên rollback mã dựa vào baseline v3 và backup DB.
- 12 lint warning; Mục 1–11 của tài liệu nghiệp vụ còn mô tả v3.
- Rollback: dừng API; `RESTORE DATABASE [BookingSimulatorDB] FROM DISK = <.bak> WITH REPLACE, CHECKSUM`; dựng v3 từ baseline theo `RESTORE.md`. Không dùng `Down`.

## Alternatives considered

- Refactor tên test để chứa literal REQ/AC: loại, ngoài phạm vi T056.
- Chạy smoke test bằng cách tạo booking trên DB thật: loại theo chỉ đạo của Human.
- Viết lại Mục 1–11 tài liệu cho v4: loại, chỉ thêm Mục 0 và banner.

## Required human decision

Human reviewer quyết định APPROVED / REVISE / REJECTED cho v4, kèm disposition cho: TRACE-T1 (59 REQ chưa truy vết literal), 12 lint warning, giới hạn `InboundReceipts`, AC `[IN]` BLOCKED, tài liệu Mục 1–11 còn v3, việc chưa có commit.

## Human Final Review

- Status: PENDING
- Decision: PENDING
- Reviewer: PENDING
- Reviewed at: PENDING
- Follow-up: PENDING
