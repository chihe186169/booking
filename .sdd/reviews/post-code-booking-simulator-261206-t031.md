# Post-code review — booking-simulator T025–T031 (RoomStatus V2, Room Move 4 nhánh, Maintenance)

- Ngày: 2026-12-06
- Feature: `booking-simulator` — SPEC v2.0.0 `APPROVED & LOCKED`, PLAN v2.0.0 `APPROVED`, TASKS v2.0.0 `APPROVED`
- Execution Record: `E-booking-simulator-T025..T030-A1`, `E-booking-simulator-T031-A1` (`direct`, runtime identity `UNVERIFIED`)
- Human decision áp dụng: checkpoint T031 (tranc — Project Owner, 2026-12-06T09:28+07:00)
- Trigger: thay đổi source behavior, test, public/integration contract (schema 1.1), persistence schema (migration `RoomStatusV2`) và business state (`BookingSimulatorDB`)

## Changed boundary

| Lớp | File |
| :--- | :--- |
| Domain | `Domain/Entities/Room.cs` (bỏ `ReleaseAvailable`, thêm `ReleaseAfterMove`, `ReleaseReservation` nhả giữ cả khi khóa, `ApplySimulatedStatus` nhả giữ khi rời RESERVED), `Domain/Entities/RoomMoveHistory.cs` (SourceRoomCondition, SourceStatusAfter, Reason), `Domain/Enums/RoomStatus.cs` (8 trạng thái), `Domain/Enums/SourceRoomCondition.cs` (mới) |
| UseCase | `RoomMoveHandler.cs`, `CreateReservationHandler.cs`, `CheckInHandler.cs`, `WalkInHandler.cs`, `RoomBoardQuery.cs` (counts, actions), `SimulateRoomStatusHandler.cs`, `ApplyInboundRoomStatusHandler.cs`, `OutboundEventFactory.cs` (schema 1.1) |
| Interface | Contract room-move (`sourceRoomCondition`, `unusedConfirmed`, `reason`; response `sourceStatusAfter`), `SimulationController` (`maintenanceResolved`), inbound schema `^1\.[01]$` |
| Infra | Migration `20261206021156_RoomStatusV2`, `SeedData.cs` (101/103/202/302 DIRTY, 203 MAINTENANCE), EF configuration RoomMoveHistories |
| Frontend | `lib/api-client.ts`, `lib/labels.ts` (`todayIso` Asia/Ho_Chi_Minh), `pages/RoomBoardPage.tsx`, `components/BookingFormModal.tsx`, `components/SettingsPanel.tsx`, `components/BookingDetailDrawer.tsx`, `pages/IntegrationDataPage.tsx` |
| Test | Backend: `Persistence/RoomStatusMigrationTests.cs`, `RoomMoveBranchTests`, `MaintenanceGuardTests`, `Simulation/MaintenanceSimulationTests.cs`, test counts Room Board. Frontend: `labels.test.ts`, `BookingFormModal.test.ts`, `BookingDetailDrawer.test.ts`, `IntegrationDataPage.test.ts`. E2E: `web/e2e/room-turnover-loop.spec.ts` bước 6 |
| Docs / evidence | `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`, `plans/reports/evidence-261206-0930-t031-backup-migration.md`, `plans/reports/evidence-261206-0931-nine-commands.txt`, `plans/reports/screenshots-261206-t031/`, `.sdd/features/booking-simulator/TASKS.md` |
| Business state | `BookingSimulatorDB`: migration `RoomStatusV2` đã áp; 3 phòng AVAILABLE (101, 203, 302) → DIRTY |

## REQ coverage (REQ-098..REQ-116)

| REQ | `@ears` trong source | Test |
| :--- | :--- | :--- |
| REQ-098 | `RoomStatus.cs`, `RoomBoardQuery.cs`, `RoomBoardPage.tsx` | Test counts Room Board; screenshot 00, 08 |
| REQ-099 | `BookingFormModal.tsx` | `BookingFormModal.test.ts` |
| REQ-100..REQ-104 | `RoomMoveHandler.cs`, `BookingDetailDrawer.tsx`, `SourceRoomCondition.cs` | `RoomMoveBranchTests`, `BookingDetailDrawer.test.ts`; UI 4 nhánh (screenshot 01–04) |
| REQ-105 | `RoomMoveHandler.cs`, `OutboundEventFactory.cs` | `RoomMoveBranchTests` (payload 1.1) |
| REQ-106 | `BookingDetailDrawer.tsx` | `BookingDetailDrawer.test.ts`; E2E bước 6 |
| REQ-107 | `ApplyInboundRoomStatusHandler.cs` | Inbound MAINTENANCE trong `MaintenanceSimulationTests` |
| REQ-108..REQ-111 | `SimulateRoomStatusHandler.cs`, `Room.cs`, `IntegrationDataPage.tsx` | `MaintenanceSimulationTests`, `IntegrationDataPage.test.ts`; screenshot 05 + SQL nhả giữ |
| REQ-112 | `SettingsPanel.tsx` | Kiểm tra thủ công/screenshot 09 (STANDALONE); **không có unit test riêng** cho trạng thái INTEGRATED |
| REQ-113 | `labels.ts` | `labels.test.ts` |
| REQ-114 | `CreateReservationHandler.cs`, `CheckInHandler.cs`, `WalkInHandler.cs`, `RoomBoardQuery.cs`, `SimulateRoomStatusHandler.cs` | `MaintenanceGuardTests` |
| REQ-115 | `SimulateRoomStatusHandler.cs`, `IntegrationDataPage.tsx` | `MaintenanceSimulationTests`; screenshot 06–07 |
| REQ-116 | `20261206021156_RoomStatusV2.cs`, `SeedData.cs` | `RoomStatusMigrationTests` (DB cô lập); migration thật trên `BookingSimulatorDB` |

Mọi REQ-098..REQ-116 có `@ears` trong source (grep). Test tham chiếu trực tiếp ID: REQ-100, 105, 107, 108, 111, 114, 115; các REQ khác được phủ bởi test theo hành vi (tên test), không theo ID.

## Exact approved commands và kết quả (T031, 2026-12-06 09:31)

| # | Command | Kết quả |
| :-: | :--- | :--- |
| 1 | `dotnet restore BookingSimulator.slnx` | exit 0 |
| 2 | `dotnet build BookingSimulator.slnx -c Debug --nologo` | exit 0, 0 warning / 0 error |
| 3 | `dotnet test BookingSimulator.slnx -c Debug --nologo` | exit 0, **152 PASS / 0 FAIL / 2 SKIP** (2 SKIP = AC `[IN]` BLOCKED, không tính PASS); không còn DB `BookingSimulatorDB_Test_*` |
| 4 | `npm install` | exit 0, 0 vulnerability, lockfile không đổi |
| 5 | `npm run typecheck` | exit 0 |
| 6 | `npm run lint` | exit 0, 0 error / 8 warning (đã được Human chấp nhận) |
| 7 | `npm run test` | exit 0, 5 file / 27 test PASS |
| 8 | `npm run build` | exit 0 |
| 9 | `npm run test:e2e` | exit 0, **2/2 PASS**, chạy trên API 5230 → DB cô lập `BookingSimulatorDB_Test_e2e5996ab5d972f` (đã xóa); không fallback `BookingSimulatorDB` |

Evidence: `plans/reports/evidence-261206-0931-nine-commands.txt`.

## Migration evidence (`BookingSimulatorDB`)

- Backup `BookingSimulatorDB_pre-RoomStatusV2_261206-0930.bak` (thư mục Backup mặc định của instance), COPY_ONLY + CHECKSUM, `RESTORE VERIFYONLY` hợp lệ.
- Áp bằng `dotnet tool run dotnet-ef database update` (09:30:19 → 09:30:23).
- Trước → sau: AVAILABLE 3 → 0; DIRTY 4 → 7; OCCUPIED 1, OUT_OF_SERVICE 1, READY 1 không đổi; tổng 10 phòng. Bookings 4, BookingEvents 16, RoomMoveHistories 2 không đổi; `CurrentBookingId`, `IsBlocked`, `TurnoverNo` không đổi. Phòng 203 là DIRTY (không bị ghi đè thành MAINTENANCE).
- Snapshot `BookingSimulatorDB` sau E2E và screenshot trùng snapshot ngay sau migration → không có ghi dữ liệu ngoài migration.
- Chi tiết: `plans/reports/evidence-261206-0930-t031-backup-migration.md`.

## Lint / audit / trace / sync

- `/sdd-lint` SPEC 2.0.0: PASS (`.sdd/reviews/lint-booking-simulator-spec-2.0.0.md`).
- Trace: grep `@ears` REQ-098..REQ-116 đầy đủ (bảng trên). Không chạy `/sdd-audit` toàn bộ (ngoài phạm vi — không full audit).
- Sync-back: TASKS.md (Progress Log T031, Known Issues, Execution Record) và `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` đã cập nhật. Không đổi SPEC/PLAN.

## AI Recommendation — PENDING HUMAN REVIEW

- **Scope:** T025–T031: RoomStatus V2 (8 trạng thái, bỏ AVAILABLE), Room Move 4 nhánh, guard/simulation MAINTENANCE, outbound schema 1.1, inbound 1.0/1.1 + MAINTENANCE, UI fix I-12/I-24/I-25/I-26/I-28, migration thật trên `BookingSimulatorDB`.
- **Recommendation:** Chấp nhận delivery T025–T031. Implementation khớp SPEC v2.0.0; chín command pass; migration thật đã có backup kiểm chứng và không đổi dữ liệu booking.
- **Evidence:** Các mục trên; screenshot `plans/reports/screenshots-261206-t031/` (README ghi trung thực các sự cố script và hai lượt PASS).
- **Risks and assumptions:**
  - Không có build ứng dụng v1.0.3 để rollback (repo chưa commit); dựa vào zip snapshot source+build (không commit). Rollback DB: dừng API → restore `.bak` → không chạy API hiện tại trên DB đã restore.
  - Migration áp bằng `dotnet-ef` thay vì lúc khởi động API như kế hoạch (kết quả tương đương).
  - REQ-112 (reset bị vô hiệu ở INTEGRATED) chưa có test tự động cho trạng thái INTEGRATED.
  - 8 lint warning đã chấp nhận; thông báo SKIP E2E ghi cứng cổng 5220; I-27 (CHECK_IN không có xác nhận) còn mở.
  - AC `[IN]` với HotelOps thật: **BLOCKED**.
- **Alternatives considered:** Refactor để bỏ 6 warning `only-export-components` — không làm theo quyết định Human #2. Chạy E2E trên `BookingSimulatorDB` — không làm theo quyết định Human #6.
- **Required human decision:** APPROVED / REVISE / REJECTED cho delivery T025–T031 (gồm migration đã áp trên `BookingSimulatorDB`); quyết định trước Git `READY`/commit.

## Human Final Review

- Status: APPROVED
- Decision: Approve implementation T025-T031 and RoomStatusV2 migration based on reported verification evidence. Accept documented Known Issues. REQ-112 pending manual verification. Real HotelOps integration AC [IN] remains BLOCKED. Preserve rollback artifacts.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T09:46:35+07:00
- Follow-up: Manual acceptance testing and normal application use
