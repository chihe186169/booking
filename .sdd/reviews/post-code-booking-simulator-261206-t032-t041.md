# Post-code review — booking-simulator T032–T041 (thông tin booking, SPEC 3.0.1)

- Ngày: 2026-12-06
- Feature: `booking-simulator` — SPEC v3.0.1 `APPROVED & LOCKED`, PLAN v3.0.0 `APPROVED`, TASKS v3.0.0 `APPROVED`
- Execution Record: `E-booking-simulator-T032..T036-A1` (`direct`, runtime identity `UNVERIFIED`); T038..T041 chạy theo cùng checkpoint Human (tranc — Project Owner)
- Trigger: thay đổi source behavior, test, API/public contract, persistence schema (migration `BookingInformation`, **chưa áp lên `BookingSimulatorDB`**) và dữ liệu cá nhân
- Phạm vi loại trừ: T037 (có báo cáo gate riêng), T042 (chưa thực hiện), T001–T031 (đã APPROVED)

## Change Impact Record (scope exception)
- Changed intent/assumption: ba thay đổi nằm ngoài danh sách file của task, được Project Owner chấp thuận (2026-12-06):
  1. `web/src/components/Modal.tsx` — thêm `size: 'xl'` cho popup Reservation/Walk-in (T039).
  2. `web/src/pages/BookingsPage.tsx` — thêm `relative` cho khung `overflow-x-auto` (sửa tràn ngang 390px, T040/T041).
  3. `web/src/pages/IntegrationDataPage.tsx` — cùng sửa như trên.
- Feature Lock boundary: không đổi; không thêm chức năng, màn hình hay package.
- Material state-change: không có (chỉ class CSS và kích thước modal).
- Downstream invalidated: không có SPEC/PLAN/contract bị ảnh hưởng.
- Trace/test/sync: E2E 390px/1440px PASS sau khi sửa (evidence `plans/reports/evidence-261206-1120-t038-t041-frontend-e2e.md`).
- Review follow-up: ghi nhận trong Human Final Review bên dưới.

## Changed boundary theo task
| Task | File chính |
| :--- | :--- |
| T032 | `BookingChannel`, `IRoomRateProvider`/`RoomRateProvider`, `BookingInputValidator`, `ErrorCodes` (`GUEST_ID_REQUIRED`, `ROOM_RATE_NOT_CONFIGURED`) |
| T033 | `Booking.cs` (13 cột), `BookingConfiguration`, migration `20261206034011_BookingInformation`, `BookingInformationMigrationTests` |
| T034 | `CreateReservationHandler`, `WalkInHandler`, `CheckInHandler`, `BookingQuery`, contracts, `BookingsController`; chạm `Fakes/TestWorld.cs`, `SqlServerIsolatedDbTests` |
| T035 | `RoomAvailabilityQuery`, `GET /api/rooms/catalog`, `GET /api/rooms/availability` |
| T036 | `BookingInformationRegressionTests` (11 test) |
| T038 | `lib/booking-validation.ts`, `lib/api-client.ts`, `lib/labels.ts` (+ test) |
| T039 | `BookingFormModal.tsx`, `GuestIdDialog.tsx` (+ test), `Modal.tsx` (ngoại lệ) |
| T040 | `lib/check-in-flow.ts`, `use-check-in.tsx`, `RoomBoardPage.tsx`, `BookingDetailDrawer.tsx`, `BookingsPage.tsx`/`IntegrationDataPage.tsx` (ngoại lệ) |
| T041 | `web/e2e/support/e2e-helpers.ts`, `web/e2e/booking-information.spec.ts`, `web/e2e/room-turnover-loop.spec.ts` |

## Tổng hợp kết quả (không chạy lại: source backend không đổi sau lần chạy cuối; frontend/E2E chạy sau sửa cuối)
| Hạng mục | Kết quả |
| :--- | :--- |
| Backend `dotnet test BookingSimulator.slnx -c Debug --nologo` (sau T036) | **255 PASS / 0 FAIL / 2 SKIP** |
| Backend build | 0 warning / 0 error |
| Frontend Vitest | **8 file / 58 test PASS**, 0 FAIL |
| Frontend typecheck / build | exit 0 / exit 0 |
| Lint | **0 error / 14 warning** (cùng loại `react(only-export-components)` và `use-resource.ts` đã chấp nhận; baseline T031 là 8, tăng do helper export từ file component mới) |
| E2E Playwright (API 5230, DB cô lập) | **8/8 PASS**, 0 FAIL, 0 SKIP |
| SKIP | 2 = AC `[IN]` (HotelOps thật) |
| BLOCKED | 1 hạng mục: AC `[IN]` — **không tính PASS** |
| Outbound | `schemaVersion` `1.1` giữ nguyên (test T036) |

## Traceability REQ-117..REQ-143
Kiểm bằng grep `@ears …SPEC.md#REQ-XXX` trong `src/` và `web/src/`, bổ sung grep test.
- **Có `@ears` trong source:** REQ-117..129, 131..133, 136, 139–143 (139, 141, 142, 143 ở frontend; 135 và 138 chỉ được tham chiếu trong `BookingInformationRegressionTests.cs`).
- **Không có chú thích `@ears` (khoảng trống trace, hành vi đã cài và có test):**
  - REQ-130 (walk-in thiếu giấy tờ → `GUEST_ID_REQUIRED`): `WalkInHandler`/`BookingGuestInfo`; test `ReservationAndWalkInTests`, `BookingInformationWalkInTests`.
  - REQ-134 (phòng sai chi nhánh/loại, không tin trạng thái client): `CreateReservationHandler`/`WalkInHandler`, `RoomAvailabilityQuery`; test `RoomAvailabilityQueryTests`, `BookingInformationReservationTests`.
  - REQ-137 (không đưa dữ liệu cá nhân/tài chính vào payload, giữ `1.1`): `OutboundEventFactory`; test `BookingInformationRegressionTests`.
  - REQ-135, 138, 143 chỉ có tham chiếu trong test hoặc migration, không có `@ears` ở method nghiệp vụ tương ứng.
- Đề xuất: thêm chú thích `@ears` (chỉ comment, không đổi hành vi) trong T042 khi chạy `/sdd-trace`. Tôi **không sửa** vì không có lỗi hành vi và bạn yêu cầu không sửa code nếu không có lỗi thật.
- REQ-112 (từ T031) không thuộc phạm vi báo cáo này.

## Lint / audit / trace / sync
- `/sdd-lint` SPEC 3.0.0: PASS (`.sdd/reviews/lint-booking-simulator-spec-3.0.0.md`); SPEC 3.0.1 là patch HD-06 đã được duyệt.
- Không chạy `/sdd-audit` toàn project (ngoài phạm vi theo yêu cầu). `/sdd-trace` đầy đủ để ở T042.
- Sync-back: TASKS.md Progress Log T032..T041 đã cập nhật; `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` cập nhật ở T042.

## Residual risk
1. Khoảng trống `@ears` nêu trên.
2. Lint warning tăng từ 8 lên 14 (cùng loại đã chấp nhận ở T031).
3. E2E chưa chạy trên `BookingSimulatorDB` thật (đúng ràng buộc; chỉ ở T042 sau Gate).
4. AC `[IN]` BLOCKED.
5. Rate STD/SUP/DLX là giá mô phỏng, cấu hình qua `RoomRates`.

## AI Recommendation — PENDING HUMAN REVIEW
- **Scope:** T032–T036 backend, T038–T041 frontend/E2E trên DB cô lập, kèm ba scope exception đã được Human chấp thuận.
- **Recommendation:** APPROVED. Implementation khớp SPEC 3.0.1; test pass trên evidence hiện có; không có thay đổi trên `BookingSimulatorDB`.
- **Evidence:** Các mục trên; `plans/reports/evidence-261206-1105-booking-info-rehearsal.md`, `plans/reports/evidence-261206-1120-t038-t041-frontend-e2e.md`.
- **Risks and assumptions:** Mục Residual risk.
- **Alternatives considered:** Thêm `@ears` ngay bây giờ — không làm vì ngoài yêu cầu "không sửa code khi không có lỗi"; chạy lại toàn bộ test — không làm vì evidence còn hiệu lực.
- **Required human decision:** APPROVED / REVISE / REJECTED cho delivery T032–T036 và T038–T041, gồm ba scope exception.

## Human Final Review

- Status: APPROVED
- Decision: Approve T032-T036 and T038-T041; accept scope exceptions Modal.tsx, BookingsPage.tsx, IntegrationDataPage.tsx; accept 14 lint warnings; @ears gaps for REQ-130/134/135/137/138/143 to be closed at T042 trace; AC [IN] remains BLOCKED
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T11:45:21+07:00
- Follow-up: /sdd-review Migration Gate T037, then /add-execute --feature=booking-simulator --task=T042
