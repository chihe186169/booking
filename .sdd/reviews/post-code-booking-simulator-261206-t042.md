# Post-code Review — booking-simulator T042 (2026-12-06)

Spec 3.0.1 (APPROVED & LOCKED) · Plan 3.0.0 · Tasks 3.0.0 · Status: PENDING HUMAN REVIEW

## Scope

Changed boundary của T042 (không đổi logic nghiệp vụ, không đổi SPEC/PLAN):
- Comment `@ears` bổ sung: REQ-130, 134, 135, 137, 138, 143 (`BookingGuestInfo.cs`, `WalkInHandler.cs`, `CreateReservationHandler.cs`, `RoomMoveHandler.cs`, `CancelBookingHandler.cs`, `CheckOutHandler.cs`, `OutboundEventFactory.cs`, `BookingQuery.cs`, migration `BookingInformation`, `BookingsPage.tsx`); sửa tham chiếu sai trong `BookingDetailDrawer.tsx` (`#REQ-143` → `#REQ-138`).
- `web/playwright.config.ts`: thêm `workers: 1` (các spec dùng chung một DB E2E cô lập, tránh tranh phòng).
- Áp migration `20261206034011_BookingInformation` lên `BookingSimulatorDB` sau backup đã verify (Human Migration Gate T037 APPROVED 2026-12-06T11:47:00+07:00).
- `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` đồng bộ SPEC 3.0.1; `TASKS.md` (Execution Record, Progress Log, Known Issues, Change Impact Record).

## Recommendation

Chấp thuận nghiệm thu T042 với các Known Issues đã ghi (không có blocker ngoài AC `[IN]` BLOCKED vốn đã được chấp nhận). Không phát hiện sai lệch dữ liệu sau migration.

## Evidence

### REQ-117..143
27/27 COVERED, 0 orphan (`.sdd/reviews/trace-booking-simulator-261206-t042.md`). TRACE-T1: test không chứa literal `REQ-XXX`/`AC-xxx` nên auto-trace theo literal id chưa đạt; không refactor trong T042.

### Chín verification command
| # | Kết quả |
| :--- | :--- |
| 1–9 | EXIT = 0 cho cả chín (lệnh 9/E2E đạt sau khi thêm `workers: 1`; lệnh 1–8 không chạy lại vì chỉ đổi cấu hình E2E) |

Chi tiết: `plans/reports/evidence-261206-1205-nine-commands.txt`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Backend (xUnit) | 255 PASS / 0 FAIL / 2 SKIP (`Real_hotelops_*`, SKIP không tính PASS) |
| Frontend (Vitest) | 58 PASS / 0 FAIL (8 file) |
| E2E (Playwright, DB cô lập) | 8/8 PASS |
| Lint | 0 error / 14 warning (đã chấp nhận) |
| AC `[IN]` (AC-022, 023, 030–033) | BLOCKED — không tính PASS |
| Trace | 27/27 COVERED, 0 orphan |

### Migration thật
`plans/reports/evidence-261206-1153-t042-backup-migration.md`: backup COPY_ONLY+CHECKSUM, RESTORE VERIFYONLY hợp lệ, SHA-256 `11FD24E1…98B4`; số dòng 10/5/32/7/0 không đổi; Bookings 12 → 25 cột; AdultCount = GuestCount và ChildCount = 0 với 5/5 booking cũ; 11 cột mới còn lại NULL (không dữ liệu giả); giá trị nghiệp vụ cũ giống hệt baseline. API chưa từng chạy trên DB thật. Backup và source snapshot nằm ngoài Git.

### Screenshot
`plans/reports/screenshots-261206-t042/` (18 ảnh, 1440px và 390px; 18/18 không cuộn ngang trang, 16/16 ảnh có dialog không tràn).

## Risks and assumptions

- InboundReceipts có 0 dòng ở DB thật và không có dữ liệu mẫu khi diễn tập → việc bảo toàn bản ghi inbound chưa được chứng minh bằng dữ liệu (migration không chạm bảng này).
- AC `[IN]` cần HotelOps thật; 2 test `Real_hotelops_*` SKIP.
- TRACE-T1; 14 lint warning; 3 scope exception; `workers: 1` làm E2E chạy tuần tự (KI-T042-01..07 trong `TASKS.md`).
- Rollback: restore bản `.bak` đã verify + source snapshot, không dùng `Down`.

## Alternatives considered

- Refactor tên test để chứa literal REQ/AC: bị loại (ngoài phạm vi T042).
- Chạy E2E song song với DB riêng mỗi worker: bị loại (đổi hạ tầng test); chọn `workers: 1`.

## Required human decision

Human reviewer quyết định: APPROVED / REVISE / REJECTED cho T042, và disposition cho TRACE-T1, 14 lint warning, giới hạn InboundReceipts, AC `[IN]` BLOCKED.

## Human Final Review

- Status: APPROVED
- Decision: Approve T042 and final acceptance of Booking Information Enhancement v3; accept TRACE-T1, InboundReceipts rehearsal limitation, 14 lint warnings, three scope exceptions and Playwright workers: 1; accept migration and 9/9 verification commands; AC [IN] remains BLOCKED; close T032-T042
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T12:46:00+07:00
- Follow-up: Finalize T001-T042 completion records, update feature registry and trace report, preserve backup and evidence, provide startup instructions, and close the v3 enhancement phase without further code changes, tests, migrations, commits or pushes.
