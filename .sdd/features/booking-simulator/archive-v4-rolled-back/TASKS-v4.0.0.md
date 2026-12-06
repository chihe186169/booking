# TASKS — Booking Simulator

| Trường | Giá trị |
| :--- | :--- |
| Feature | `booking-simulator` |
| Version | `4.0.0` |
| Status | `APPROVED` |
| Nguồn | `PLAN.md` v4.0.1 `APPROVED` (delta §18, 2026-12-06T15:10:00+07:00); `SPEC.md` v4.0.1 `APPROVED & LOCKED` (traceability: SPEC 4.0.1 REQ-144..252 → PLAN §18 → T043..T056). T001..T042 giữ DONE từ v3.0.0 (`history/TASKS-v3.0.0.md`) |
| Architecture Profile | `.sdd/architecture-profile.md` v1.2.0 `APPROVED` |
| Ownership / Execution | `solo` / `direct` |

Quy ước chung cho mọi task: `@ears` trỏ về `.sdd/features/booking-simulator/SPEC.md#REQ-XXX`; command chạy tại `D:\FULearning\Booking` (backend) hoặc `D:\FULearning\Booking\web` (frontend); không tạo bảng/component Housekeeping; không chạm HotelOps2.

---

## Nhóm 1 — Foundation và database

### T001 — Domain model và error catalogue
- Intent reference: `REQ-001`, `REQ-008`, `REQ-024`, `REQ-031`, `REQ-054` (khung thực thể); SPEC §5, §6.2
- Input and expected outcome: project backend trống → có entity/enum và `DomainRuleException` map đủ 17 mã lỗi, build pass
- Layer and file boundary: `src/BookingSimulator.Api/Domain/` (Entities, Enums, DomainRuleException), `src/BookingSimulator.Api/Shared/Errors/ErrorCodes.cs`
- Owner and dependencies: Agent (direct); blockedBy: none
- Estimated effort: 3–4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`
- Scope category: persistence schema groundwork (chưa có bảng vật lý)
- Human checkpoint: required (post-code review)
- Shared contract and sync-back: không đổi contract; `/sdd-trace` đối chiếu §5/§6.2
- High-risk review route: N/A
- Post-code review: required — thay đổi state vocabulary
- Execution readiness: single-owned; direct; độc quyền `Domain/`, `Shared/Errors/`

### T002 — Persistence, migration InitialCreate, seed data
- Intent reference: `REQ-009`, `REQ-056`, `REQ-081`; PLAN §4
- Input and expected outcome: 6 bảng `Rooms`, `Bookings`, `BookingEvents`, `RoomMoveHistories`, `IntegrationSettings`, `InboundReceipts`; migration chạy được trên `BookingSimulatorDB`; seed phòng mẫu
- Layer and file boundary: `src/BookingSimulator.Api/Infra/Persistence/` (DbContext, Configurations, Repositories, SeedData, Migrations)
- Owner and dependencies: Agent (direct); blockedBy: T001
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet ef database update` nếu SQL Server sẵn sàng (nếu không, ghi BLOCKED)
- Scope category: persistence schema
- Human checkpoint: required (post-code review + migration review)
- Shared contract and sync-back: không có FK chéo database
- High-risk review route: N/A
- Post-code review: required — migration mới
- Execution readiness: single-owned; direct

### T003 — API host: DI, middleware lỗi, request-id, Swagger, API key filter
- Intent reference: `REQ-063`, ENG-02; PLAN §3.3
- Input and expected outcome: lỗi trả `{error_code, message, request_id, timestamp}`; `request_id` propagate; Swagger bật; filter `X-Api-Key` dùng được; cấu hình đọc từ `appsettings`/user-secrets, không hardcode
- Layer and file boundary: `src/BookingSimulator.Api/Program.cs`, `Interface/Middleware/`, `Interface/Security/`, `Infra/Integration/IntegrationOptions.cs`
- Owner and dependencies: Agent (direct); blockedBy: T002
- Estimated effort: 3h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`
- Scope category: permission/security + runtime configuration
- Human checkpoint: required
- Shared contract and sync-back: `/sdd-trace` cho ENG-02
- High-risk review route: N/A
- Post-code review: required — security config
- Execution readiness: single-owned; direct

### T004 — Room Board query và RoomsController
- Intent reference: `REQ-001`..`REQ-007`
- Input and expected outcome: `GET /api/rooms` trả phòng + trạng thái + booking hiện tại/sắp tới + cờ hành động; lọc theo từ khóa/chi nhánh/tầng/loại/trạng thái
- Layer and file boundary: `UseCase/Rooms/RoomBoardQuery.cs`, `Interface/Controllers/RoomsController.cs`, `Interface/Contracts/Room*.cs`
- Owner and dependencies: Agent (direct); blockedBy: T003
- Estimated effort: 3h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: none (read-only)
- Human checkpoint: N/A
- Shared contract and sync-back: không
- High-risk review route: N/A
- Post-code review: N/A (read-only) — vẫn chạy test
- Execution readiness: single-owned; direct

## Nhóm 2 — Booking Management

### T005 — Tạo reservation và truy vấn booking
- Intent reference: `REQ-008`..`REQ-014`, `REQ-044`..`REQ-047`; `@ears .../SPEC.md#REQ-009`
- Input and expected outcome: `POST /api/bookings` chặn date range sai, vượt sức chứa, overlap; reservation tương lai không đổi trạng thái phòng; `GET /api/bookings`, `GET /api/bookings/{code}`
- Layer and file boundary: `UseCase/Bookings/CreateReservationHandler.cs`, `BookingQuery.cs`, `Interface/Controllers/BookingsController.cs`, `Interface/Contracts/Booking*.cs`
- Owner and dependencies: Agent (direct); blockedBy: T004
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business-data mutation
- Human checkpoint: required
- Shared contract and sync-back: tạo `BookingEvent` `RESERVATION` (giao T010)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T006 — Check-in và Walk-in
- Intent reference: `REQ-015`..`REQ-023`
- Input and expected outcome: check-in chỉ khi phòng `READY`, không block, có reservation hợp lệ; walk-in tạo booking + nhận phòng trong một transaction; lặp lại idempotent
- Layer and file boundary: `UseCase/Bookings/CheckInHandler.cs`, `WalkInHandler.cs`; endpoint trong `BookingsController`
- Owner and dependencies: Agent (direct); blockedBy: T005
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business-data mutation
- Human checkpoint: required
- Shared contract and sync-back: `BOOKING_OVERLAP`, `ROOM_NOT_READY`, `ROOM_BLOCKED`
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T007 — Check-out
- Intent reference: `REQ-024`..`REQ-030`
- Input and expected outcome: `IN_HOUSE` → `CHECKED_OUT`, phòng `DIRTY`, `turnoverNo +1` đúng một lần, tạo `CHECK_OUT`
- Layer and file boundary: `UseCase/Bookings/CheckOutHandler.cs`; endpoint trong `BookingsController`
- Owner and dependencies: Agent (direct); blockedBy: T006
- Estimated effort: 3h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business-data mutation
- Human checkpoint: required
- Shared contract and sync-back: payload `CHECK_OUT` (T010)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T008 — Room move
- Intent reference: `REQ-031`..`REQ-039`
- Input and expected outcome: kiểm tra phòng đích `READY`/không block/đủ sức chứa/không overlap; phòng nguồn `DIRTY` + turnover; ghi `RoomMoveHistory`; tạo `ROOM_MOVE` có source/target
- Layer and file boundary: `UseCase/Bookings/RoomMoveHandler.cs`; endpoint trong `BookingsController`
- Owner and dependencies: Agent (direct); blockedBy: T007
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business-data mutation
- Human checkpoint: required
- Shared contract and sync-back: `ROOM_MOVE` — nguồn sự thật cho Housekeeping phía HotelOps
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T009 — Cancellation
- Intent reference: `REQ-040`..`REQ-043`
- Input and expected outcome: `RESERVED` → `CANCELLED`; không chuyển phòng sang `DIRTY`; giải phóng khoảng thời gian; tạo `CANCELLATION`
- Layer and file boundary: `UseCase/Bookings/CancelBookingHandler.cs`; endpoint trong `BookingsController`
- Owner and dependencies: Agent (direct); blockedBy: T008
- Estimated effort: 2–3h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business-data mutation
- Human checkpoint: required
- Shared contract and sync-back: `CANCELLATION`
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

## Nhóm 3 — Tích hợp hai chiều

### T010 — Pipeline gửi sự kiện ra HotelOps
- Intent reference: `REQ-048`..`REQ-053`, `REQ-062`, `REQ-064`, `REQ-072`; SPEC §10.2
- Input and expected outcome: payload đúng schema §10.2, `Authorization: ApiKey`, `Idempotency-Key = eventId`; 202/200-duplicate → `ACKNOWLEDGED`; lỗi → `FAILED` + `lastError`; Standalone không gọi ra; không field Housekeeping
- Layer and file boundary: `UseCase/Integration/OutboundEventFactory.cs`, `DeliverOutboundEventHandler.cs`, `Infra/Integration/HotelOpsApiClient.cs`, ports tương ứng
- Owner and dependencies: Agent (direct); blockedBy: T009
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: external/irreversible side effect
- Human checkpoint: required
- Shared contract and sync-back: Integration Contract §10 (PROPOSED); `/sdd-sync` cập nhật SPEC §10 nếu contract đổi
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: sequential-handoff (một owner contract)

### T011 — Dữ liệu tích hợp và gửi lại thủ công
- Intent reference: `REQ-065`, `REQ-075`..`REQ-078`
- Input and expected outcome: `GET /api/integration/events` (lọc theo hướng/trạng thái), `GET .../{eventId}`, `POST .../{eventId}/retry` chỉ với `FAILED` và giữ nguyên `eventId`
- Layer and file boundary: `UseCase/Integration/IntegrationDataQuery.cs`, `RetryOutboundEventHandler.cs`, `Interface/Controllers/IntegrationController.cs`
- Owner and dependencies: Agent (direct); blockedBy: T010
- Estimated effort: 3h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: external side effect
- Human checkpoint: required
- Shared contract and sync-back: giữ `Idempotency-Key` không đổi
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T012 — Nhận trạng thái phòng từ HotelOps
- Intent reference: `REQ-054`..`REQ-061`, `REQ-066`..`REQ-068`; SPEC §10.3
- Input and expected outcome: `POST /api/integration/room-status` xác thực `X-Api-Key`; trùng `eventId` → không áp dụng lại; `turnoverNo` cũ hơn → `STALE_TURNOVER`; `READY` chỉ khi đủ 4 điều kiện, ngược lại `READY_CONDITION_NOT_MET`; cập nhật `lastStatusSource = HOTELOPS`
- Layer and file boundary: `UseCase/Integration/ApplyInboundRoomStatusHandler.cs`, endpoint trong `IntegrationController`
- Owner and dependencies: Agent (direct); blockedBy: T011
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business-data mutation + external contract
- Human checkpoint: required
- Shared contract and sync-back: `/sdd-sync` nếu HotelOps thay đổi payload
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: sequential-handoff

## Nhóm 4 — Simulation và Reset

### T013 — Chế độ, mô phỏng READY, reset
- Intent reference: `REQ-069`..`REQ-074`, `REQ-079`..`REQ-085`
- Input and expected outcome: đọc/đổi `STANDALONE`/`INTEGRATED`; Integrated từ chối mô phỏng; mô phỏng ghi nhãn `SIMULATED`; reset yêu cầu xác nhận, giữ phòng `LastStatusSource = HOTELOPS`, nạp lại seed
- Layer and file boundary: `UseCase/Simulation/`, `Interface/Controllers/SimulationController.cs`
- Owner and dependencies: Agent (direct); blockedBy: T012
- Estimated effort: 3–4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: destructive persistence mutation + runtime configuration
- Human checkpoint: required
- Shared contract and sync-back: không
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

## Nhóm 5 — Frontend

### T014 — Nền tảng frontend
- Intent reference: PLAN §3.6
- Input and expected outcome: Tailwind + React Router; layout tiếng Việt, điều hướng ba màn hình; axios client map `error_code`; `SettingsPanel` khung
- Layer and file boundary: `web/src/main.tsx`, `App.tsx`, `lib/api-client.ts`, `components/`, `index.css`
- Owner and dependencies: Agent (direct); blockedBy: T013
- Estimated effort: 3h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `npm run typecheck`; `npm run lint`; `npm run build`
- Scope category: runtime configuration (base URL)
- Human checkpoint: required
- Shared contract and sync-back: không
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T015 — Màn hình Room Board
- Intent reference: `REQ-001`..`REQ-007`
- Input and expected outcome: bảng phòng có tìm kiếm/lọc, badge trạng thái, badge nguồn `SIMULATED`/`HOTELOPS`, hành động nhanh đúng ngữ cảnh
- Layer and file boundary: `web/src/pages/RoomBoardPage.tsx`, `web/src/components/`
- Owner and dependencies: Agent (direct); blockedBy: T014
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `npm run test`; `npm run build`
- Scope category: none
- Human checkpoint: required (UI)
- Shared contract and sync-back: không
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T016 — Màn hình Bookings
- Intent reference: `REQ-008`..`REQ-047`
- Input and expected outcome: form reservation/walk-in, danh sách + tìm kiếm, chi tiết + lịch sử, check-in/out, move, cancel; lỗi hiển thị theo `error_code`
- Layer and file boundary: `web/src/pages/BookingsPage.tsx`, `web/src/components/`
- Owner and dependencies: Agent (direct); blockedBy: T015
- Estimated effort: 4–5h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `npm run test`; `npm run build`
- Scope category: none (client)
- Human checkpoint: required (UI)
- Shared contract and sync-back: không
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T017 — Màn hình Integration Data, Settings và Reset
- Intent reference: `REQ-065`, `REQ-069`..`REQ-085`
- Input and expected outcome: danh sách bản ghi + payload JSON, xuất JSON, retry `FAILED`, nút mô phỏng khi Standalone, modal chế độ + reset có xác nhận
- Layer and file boundary: `web/src/pages/IntegrationDataPage.tsx`, `web/src/components/SettingsPanel.tsx`, `ConfirmDialog.tsx`
- Owner and dependencies: Agent (direct); blockedBy: T016
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `npm run test`; `npm run lint`; `npm run build`
- Scope category: none (client); reset gọi API destructive
- Human checkpoint: required (UI + destructive action)
- Shared contract and sync-back: không
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

## Nhóm 6 — Kiểm thử và xác minh cuối

### T018 — Test backend cho phòng và booking
- Intent reference: AC `[SA]` của `REQ-001`..`REQ-047`
- Input and expected outcome: xUnit cover availability, reservation, walk-in, check-in, check-out, move, cancel, overlap, sai trạng thái; repository giả viết tay
- Layer and file boundary: `tests/BookingSimulator.Api.Tests/` (Rooms, Bookings)
- Owner and dependencies: Agent (direct); blockedBy: T017
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: none
- Human checkpoint: required
- Shared contract and sync-back: `/sdd-trace` đối chiếu AC
- High-risk review route: N/A
- Post-code review: required — thay đổi test
- Execution readiness: single-owned; direct

### T019 — Test backend cho tích hợp và simulation
- Intent reference: AC `[SA]` của `REQ-048`..`REQ-085`; AC `[IN]` ghi BLOCKED
- Input and expected outcome: cover tạo payload, delivery `FAILED`, retry, idempotency, stale turnover, điều kiện `READY`, chế độ, reset; test `[IN]` đánh dấu BLOCKED
- Layer and file boundary: `tests/BookingSimulator.Api.Tests/` (Integration, Simulation)
- Owner and dependencies: Agent (direct); blockedBy: T018
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: none
- Human checkpoint: required
- Shared contract and sync-back: `/sdd-trace`
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

### T020 — E2E đóng vòng và xác minh cuối
- Intent reference: AC `[SA]` toàn feature; PLAN §8
- Input and expected outcome: Playwright chạy READY → check-in → OCCUPIED → check-out → DIRTY → mô phỏng READY → check-in lần hai; chạy đủ chín exact command; ghi rõ BLOCKED do thiếu SQL Server/HotelOps nếu có
- Layer and file boundary: `web/e2e/`
- Owner and dependencies: Agent (direct); blockedBy: T019
- Estimated effort: 3–4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: cả chín command ở PLAN §1
- Scope category: none
- Human checkpoint: required (delivery review)
- Shared contract and sync-back: `/sdd-trace` toàn bộ `REQ-XXX`
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct

---

## Nhóm 7 — Bug fix sau review (SPEC 1.0.3) — không làm lại T001..T020

Quy tắc: viết test tái hiện trước khi sửa; chỉ sửa F-01..F-12 đã xác minh; chạy test liên quan sau mỗi sửa.

### T021 — Reservation, check-in, cancel theo holder (F-01, F-02, F-03, F-11)
- Intent reference: `REQ-013`, `REQ-015`, `REQ-016`, `REQ-022`, `REQ-042`, `REQ-043`, `REQ-086`..`REQ-092`; AC-005, AC-006, AC-014, AC-039..AC-046
- Input and expected outcome: reservation hôm nay chỉ giữ phòng `READY` đủ điều kiện (ghi holder); check-in từ `READY` hoặc `RESERVED` của chính booking, kiểm tra ngày nghiệp vụ; cancel chỉ giải phóng đúng holder; test hồi quy cho mỗi lỗi
- Layer and file boundary: `Domain/Entities/Room.cs`, `UseCase/Bookings/CreateReservationHandler.cs`, `CheckInHandler.cs`, `CancelBookingHandler.cs`, `Shared/Errors/ErrorCodes.cs`, `Interface/Middleware/ErrorHandlingMiddleware.cs`, `tests/BookingSimulator.Api.Tests/Bookings/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: none
- Estimated effort: 3–4h
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business state transition, error contract
- Shared contract and sync-back: 5 mã lỗi mới theo SPEC §6.2

### T022 — Inbound guard, schema validation, reset guard, retry (F-04..F-09)
- Intent reference: `REQ-055`, `REQ-093`..`REQ-097`, `REQ-085`, NFR-017; AC-047..AC-053
- Input and expected outcome: inbound không ghi đè `OCCUPIED` (blocked ghi trong bản ghi `REJECTED`), xử lý `RESERVED`, `STALE_EVENT` theo UTC (bằng nhau → thứ tự đến; rework hợp lệ), đồng bộ `isBlocked`, `schemaVersion = "1.0"`, enum số bị từ chối; reset Integrated → `RESET_NOT_ALLOWED`; retry ≤ 3 cho deadlock/serialization/concurrency, hết lượt `409 CONCURRENCY_CONFLICT`. Concurrency + reset test chạy trên database test cô lập `BookingSimulatorDB_Test_<guid>` tự tạo và xóa, không chạm dữ liệu người dùng/HotelOps
- Layer and file boundary: `UseCase/Integration/ApplyInboundRoomStatusHandler.cs`, `Interface/Contracts/IntegrationContracts.cs`, `Program.cs`, `UseCase/Simulation/ResetSimulationHandler.cs`, `Infra/Persistence/UnitOfWork.cs`, `tests/BookingSimulator.Api.Tests/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T021
- Estimated effort: 3–4h
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: integration state rule, concurrency, destructive reset guard
- Shared contract and sync-back: SPEC §10.3 phản hồi inbound

### T023 — Frontend CHECK_IN cho phòng RESERVED và lint (F-10)
- Intent reference: `REQ-001`..`REQ-007`, `REQ-015`
- Input and expected outcome: Room Board/Booking Detail hiện `CHECK_IN` cho reservation đến hạn đang giữ phòng; xử lý 2 lint warning `use-resource.ts` nếu không đổi hành vi
- Layer and file boundary: `UseCase/Rooms/RoomBoardQuery.cs`, `web/src/components/BookingDetailDrawer.tsx`, `web/src/lib/use-resource.ts`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T021
- Estimated effort: 1–2h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test`
- Scope category: UI action rule
- Shared contract and sync-back: không đổi shape API

### T024 — E2E viết lại, xác minh cuối, traceability (F-12)
- Intent reference: AC `[SA]` toàn feature
- Input and expected outcome: E2E READY → walk-in → OCCUPIED → check-out → DIRTY (turnover+1) → mô phỏng READY (SIMULATED) → reservation hôm nay → RESERVED → check-in → OCCUPIED, không nhận sớm; ảnh chụp ba màn hình; chín exact command; `@ears` + traceability + Progress Log; báo cáo Human Final Review
- Layer and file boundary: `web/e2e/room-turnover-loop.spec.ts`, `.sdd/features/booking-simulator/TASKS.md`, `plans/reports/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T022, T023
- Estimated effort: 2–3h
- Profile binding and exact verification command: cả chín command ở PLAN §1 (`dotnet run --launch-profile http` chỉ là lệnh hỗ trợ E2E)
- Scope category: none
- Shared contract and sync-back: `/sdd-trace --feature=booking-simulator`

## Nhóm 8 — SPEC 2.0.0 (tám trạng thái, Room Move bốn nhánh, schema 1.1) — không làm lại T001..T024

Quy tắc: viết test trước khi sửa; chỉ đổi file trong boundary của task; `@ears` cho method mới/sửa. **Không chạy app, `dotnet run`, `dotnet ef database update` hay E2E trên `BookingSimulatorDB` trước T031** (startup `MigrateAsync` sẽ áp migration). Test SQL Server chỉ dùng `BookingSimulatorDB_Test_<guid>` tự tạo và xóa. Không gửi dữ liệu mô phỏng tới HotelOps thật; không chạm HotelOps2.

### T025 — Domain tám trạng thái, migration `RoomStatusV2`, seed, diễn tập database cô lập
- Intent reference: `REQ-098`, `REQ-100`, `REQ-114`, `REQ-116`, `REQ-038`, SPEC §5.1, §5.4; AC-054, AC-055
- Input and expected outcome: `RoomStatus` đúng tám giá trị (bỏ `AVAILABLE`, thêm `MAINTENANCE`); enum mới `SourceRoomCondition`; `Room`: bỏ `ReleaseAvailable`, thêm `ReleaseAfterMove(status, now)`, `ReleaseReservation` nhả holder kể cả khi block và chỉ về `READY` khi `IsHeldBy`, `ApplySimulatedStatus` RESERVED→MAINTENANCE bỏ holder; `RoomMoveHistory` thêm `SourceRoomCondition?`, `SourceStatusAfter?`, `Reason?` (nvarchar 500); seed `101`, `302` `DIRTY`, `203` `MAINTENANCE`, phòng mới mặc định `DIRTY`; migration sinh bằng `dotnet tool run dotnet-ef migrations add RoomStatusV2 --project src/BookingSimulator.Api` (Q7, lệnh sinh code) rồi thêm tay `UPDATE Rooms SET RoomStatus = 'DIRTY' WHERE RoomStatus = 'AVAILABLE'` trước khi thêm cột, `Down` chỉ bỏ ba cột. Diễn tập: (1) test xUnit trên DB cô lập migrate tới `AlignBookingEventsForInbound`, chèn phòng `AVAILABLE`/`READY`/`OCCUPIED`, migrate tới `RoomStatusV2`, assert `AVAILABLE`→`DIRTY`, không thêm `READY`, trạng thái khác giữ nguyên; (2) `sqlcmd` trên DB cô lập: `BACKUP ... WITH COPY_ONLY` → migrate → `RESTORE ... WITH MOVE` sang tên mới → kiểm tra dữ liệu như trước migration → xóa cả hai DB (Q8). Không chạm `BookingSimulatorDB`
- Layer and file boundary: `Domain/Enums/RoomStatus.cs`, `Domain/Enums/SourceRoomCondition.cs` (mới), `Domain/Entities/Room.cs`, `Domain/Entities/RoomMoveHistory.cs`, `Infra/Persistence/Configurations/RoomMoveHistoryConfiguration.cs`, `Infra/Persistence/SeedData.cs`, `Infra/Persistence/Migrations/<timestamp>_RoomStatusV2*.cs` + model snapshot, `tests/BookingSimulator.Api.Tests/Persistence/RoomStatusMigrationTests.cs` (mới), `plans/reports/` (evidence diễn tập restore); chỉnh tối thiểu chỗ gọi `ReleaseAvailable`/`AVAILABLE` để build xanh
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: none
- Estimated effort: 3–4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: persistence schema, business-data migration, business state transition
- Shared contract and sync-back: schema `Rooms`/`RoomMoveHistories`; evidence diễn tập ghi `plans/reports/`

### T026 — Room Move bốn nhánh và outbound schema `1.1`
- Intent reference: `REQ-031`..`REQ-038`, `REQ-100`..`REQ-105`; AC-011..AC-013, AC-016, AC-059..AC-065
- Input and expected outcome: `RoomMoveRequest` có `SourceRoomCondition` (bắt buộc), `UnusedConfirmed`, `Reason` (≤ 500); thiếu/sai → `400 VALIDATION_ERROR`, dữ liệu không đổi; `UNUSED_CONFIRMED` cần `unusedConfirmed = true`, `MAINTENANCE_REQUIRED` cần lý do. Phòng nguồn: `UNUSED_CONFIRMED` → `READY` (Standalone, không block) hoặc `INSPECTION` (Integrated hoặc bị block); `INSPECTION_REQUIRED` → `INSPECTION`; `USED` → `DIRTY`; `MAINTENANCE_REQUIRED` → `MAINTENANCE`. Mọi nhánh: phòng đích `OCCUPIED`, turnover nguồn +1, turnover đích không đổi, đúng một event `ROOM_MOVE`, lịch sử ghi ba field mới; đích `MAINTENANCE` → `ROOM_NOT_READY` với message "đang bảo trì"; idempotent không tăng turnover lần hai. `OutboundEventFactory.SchemaVersion = "1.1"`, payload `ROOM_MOVE` thêm `sourceRoomCondition`, `reason`, `roomStatus` = trạng thái nguồn sau chuyển; Standalone không gọi HotelOps
- Layer and file boundary: `UseCase/Bookings/RoomMoveHandler.cs`, `UseCase/Integration/OutboundEventFactory.cs`, `Interface/Contracts/BookingContracts.cs`, `BookingsController.cs` (chỉ map request), `UseCase/Bookings/BookingQuery.cs` (chỉ lịch sử move), `tests/BookingSimulator.Api.Tests/Bookings/RoomMoveBranchTests.cs` (mới), test hiện có bị ảnh hưởng bởi request mới
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T025
- Estimated effort: 3–4h
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business state transition, API contract, external contract (schema `1.1`)
- Shared contract and sync-back: SPEC §10.2 schema `1.1`; HotelOps chưa chấp thuận → AC `[IN]` BLOCKED, `/sdd-sync` khi có phản hồi

### T027 — Guard `MAINTENANCE`, Cancellation I-12, Room Board tám trạng thái
- Intent reference: `REQ-016`, `REQ-022`, `REQ-033`, `REQ-042`, `REQ-089`, `REQ-092`, `REQ-098`, `REQ-099`, `REQ-114`, SPEC §6.3; AC-054, AC-056, AC-067, AC-072
- Input and expected outcome: reservation vào phòng `MAINTENANCE` → `ROOM_BLOCKED`; check-in, walk-in → `ROOM_NOT_READY`; `message` nêu phòng đang bảo trì; cancel nhả holder (kể cả phòng bị block), phòng `RESERVED` của holder → `READY` giữ block và turnover, không ghi đè `MAINTENANCE`/`DIRTY`; Room Board đếm tám trạng thái, tách "phòng trống" và "sẵn sàng đón khách", `availableActions` không mở hành động cho `MAINTENANCE`
- Layer and file boundary: `UseCase/Bookings/CreateReservationHandler.cs`, `CheckInHandler.cs`, `WalkInHandler.cs`, `CancelBookingHandler.cs`, `UseCase/Rooms/RoomBoardQuery.cs`, `Interface/Contracts/RoomBoardContracts.cs` (chỉ số đếm), `tests/BookingSimulator.Api.Tests/Bookings/`, `tests/BookingSimulator.Api.Tests/Rooms/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T025
- Estimated effort: 2–3h
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business state transition, error contract, API response shape (Room Board counts)
- Shared contract and sync-back: SPEC §6.3 message; response Room Board thêm số đếm

### T028 — Mô phỏng theo bảng §5.5 và inbound `MAINTENANCE` / schema `1.0`–`1.1`
- Intent reference: `REQ-070`, `REQ-094`, `REQ-096`, `REQ-107`..`REQ-111`, `REQ-115`; AC-057, AC-058, AC-066, AC-071
- Input and expected outcome: `SimulateRoomStatusHandler` áp đúng bảng §5.5 (ngoài bảng → `VALIDATION_ERROR`; `OCCUPIED`, `OUT_OF_SERVICE` không chuyển được; `READY` cần không block; `MAINTENANCE` → `READY` cần `maintenanceResolved = true`; `RESERVED` → `MAINTENANCE` bỏ holder, booking vẫn `RESERVED`), nguồn `SIMULATED`, chỉ Standalone, không gửi HotelOps; request mô phỏng thêm `maintenanceResolved` tùy chọn (Q9). Inbound: `schemaVersion` khớp `^1\.[01]$`, nhận `MAINTENANCE` (không áp cho `OCCUPIED`; trên `RESERVED` gỡ hold), `AVAILABLE` bị từ chối
- Layer and file boundary: `UseCase/Simulation/SimulateRoomStatusHandler.cs`, request mô phỏng trong `SimulationController`, `UseCase/Integration/ApplyInboundRoomStatusHandler.cs`, `Interface/Contracts/IntegrationContracts.cs`, `tests/BookingSimulator.Api.Tests/Simulation/`, `tests/BookingSimulator.Api.Tests/Integration/InboundRoomStatusTests.cs`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T025
- Estimated effort: 2–3h
- Profile binding and exact verification command: `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business state transition, integration state rule, external contract (inbound)
- Shared contract and sync-back: SPEC §10.3 (`1.0`/`1.1`, `MAINTENANCE`)

### T029 — Frontend: tám trạng thái, `todayIso` VN, form reservation, Settings reset (I-24, I-25, I-26)
- Intent reference: `REQ-098`, `REQ-099`, `REQ-112`, `REQ-113`; AC-054, AC-068 (phần reservation), AC-069, AC-070, AC-072
- Input and expected outcome: `api-client.ts` union tám trạng thái + `SourceRoomCondition` + request move; `labels.ts` `MAINTENANCE` "Đang bảo trì", bỏ `AVAILABLE`, `todayIso()` theo `Asia/Ho_Chi_Minh` bằng `Intl.DateTimeFormat`; Room Board lọc/đếm tám trạng thái, hai số tách biệt; form reservation chỉ liệt kê phòng không block thuộc sáu trạng thái cho phép (REQ-099); Settings: nút reset disabled kèm lý do khi `INTEGRATED`; Vitest cho `todayIso` (UTC 17:30Z → ngày VN) và bộ lọc phòng reservation
- Layer and file boundary: `web/src/lib/api-client.ts`, `web/src/lib/labels.ts`, `web/src/pages/RoomBoardPage.tsx`, `web/src/components/BookingFormModal.tsx`, `web/src/components/SettingsPanel.tsx`, file Vitest mới cạnh module được test
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T026, T027, T028
- Estimated effort: 2–3h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build`
- Scope category: UI action rule
- Shared contract and sync-back: dùng shape API của T026–T028, không đổi thêm

### T030 — Frontend: form chuyển phòng bốn nhánh, panel mô phỏng, E2E (I-28)
- Intent reference: `REQ-100`..`REQ-106`, `REQ-108`, `REQ-115`; AC-059..AC-064, AC-068 (phần chuyển phòng), AC-071
- Input and expected outcome: `BookingDetailDrawer` form chuyển phòng: bốn lựa chọn, mặc định `INSPECTION_REQUIRED`, checkbox xác nhận cho `UNUSED_CONFIRMED`, ô lý do bắt buộc cho `MAINTENANCE_REQUIRED`, xem trước trạng thái nguồn/đích theo chế độ, danh sách đích chỉ phòng `READY` không block đủ sức chứa; `IntegrationDataPage` panel mô phỏng chọn đích theo bảng §5.5, ô `maintenanceResolved` khi `MAINTENANCE` → `READY`; Vitest cho hàm xem trước nhánh; cập nhật `web/e2e/room-turnover-loop.spec.ts` thêm bước chuyển phòng có `sourceRoomCondition` (chỉ viết; **chạy ở T031** sau backup và migration)
- Layer and file boundary: `web/src/components/BookingDetailDrawer.tsx`, `web/src/pages/IntegrationDataPage.tsx`, file Vitest mới, `web/e2e/room-turnover-loop.spec.ts`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T029
- Estimated effort: 3–4h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build`
- Scope category: UI action rule
- Shared contract and sync-back: không đổi shape API

### T031 — Backup, áp dụng `BookingSimulatorDB`, chín command, screenshot, tài liệu, traceability
- Intent reference: SPEC §5.4 bước 3–5; AC `[SA]` toàn feature; PLAN §16.7, §16.8
- Input and expected outcome: (1) backup `BookingSimulatorDB` bằng `sqlcmd` `BACKUP DATABASE ... WITH COPY_ONLY`, ghi đường dẫn file vào evidence; (2) đếm phòng theo trạng thái trước; (3) áp dụng migration qua startup `MigrateAsync` (`dotnet run --launch-profile http`, lệnh hỗ trợ); (4) đếm sau: `AVAILABLE` = 0, số `AVAILABLE` cũ chuyển hết sang `DIRTY`, không tăng `READY`, phòng `203` không bị ghi đè bằng seed; (5) chín exact command, evidence `plans/reports/evidence-<timestamp>-nine-commands.txt`; (6) screenshot thật Room Board, form chuyển phòng, Integration Data, Settings; (7) cập nhật `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; (8) `@ears` + Progress Log + `/sdd-trace`; (9) post-code report `.sdd/reviews/post-code-booking-simulator-<timestamp>.md`. Rollback nếu sai: restore backup bước 1 và chạy bản build v1.0.3. Dừng API/preview sau khi chạy
- Layer and file boundary: `BookingSimulatorDB` (sau backup), `plans/reports/`, `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`, `.sdd/features/booking-simulator/TASKS.md`, `.sdd/reviews/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (business-data migration trên database thật; Human Final Review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T030
- Estimated effort: 2–3h
- Profile binding and exact verification command: cả chín command ở PLAN §1 (`dotnet run --launch-profile http` và `sqlcmd` chỉ là lệnh hỗ trợ/vận hành)
- Scope category: business-data migration, business-data mutation (E2E)
- Shared contract and sync-back: `/sdd-trace --feature=booking-simulator`; AC `[IN]` BLOCKED

---

## Nhóm 9 — SPEC 3.0.1 (Booking Information: Reservation, Walk-in, giấy tờ khi nhận phòng) — không làm lại T001..T031

Quy tắc: viết test trước khi sửa; chỉ đổi file trong boundary của task; `@ears` cho method mới/sửa. **API đang chạy cổng 5220 (nối `BookingSimulatorDB`) phải dừng trước T032** (khóa file build, và startup `MigrateAsync` sẽ áp migration). Không chạy app, `dotnet run`, `dotnet-ef database update` hay E2E trên `BookingSimulatorDB` trước khi Human Migration Gate (T037) được duyệt; chỉ tiến trình do Agent khởi động mới được dừng, không dừng Vite do người dùng chạy. Test SQL Server chỉ dùng `BookingSimulatorDB_Test_<guid>` tự tạo và xóa. Chỉ dùng dữ liệu khách giả trong test và screenshot. Không ghi giấy tờ, điện thoại, email đầy đủ vào log, evidence hay screenshot. Không gửi dữ liệu tới HotelOps thật; không chạm HotelOps2; không commit, không push.

### T032 — Domain, validator dùng chung, đơn giá cấu hình, mã lỗi
- Intent reference: `REQ-117`..`REQ-128`, `REQ-131`, `REQ-132`, `NFR-018`, `NFR-019`; SPEC §5.2, §5.6, §6.2; AC-073..AC-079
- Input and expected outcome: `Booking` có 13 thuộc tính mới (`RecordGuestId`, `RecordGuestPhone` chỉ ghi khi còn trống; `CheckIn(now)` ghi `ActualCheckInAt`; `GuestCount = Adult + Child`); enum `BookingChannel` (7 giá trị); `BookingGuestInfo` + `BookingInputValidator` (trim, tên 1..120, điện thoại 7..15 chữ số ≤ 20 ký tự giữ số 0 đầu, email ≤ 254, giấy tờ 6..30 ký tự chữ-số, ghi chú ≤ 500, OTA ≤ 50 và chỉ cho `BOOKING_COM`/`AGODA`, giờ `HH:mm`, cọc 0..tổng, `guestCount` nếu gửi phải bằng tổng) ném `VALIDATION_ERROR` chỉ nêu tên trường, không echo giá trị; `IRoomRateProvider` + `RoomRateOptions` đọc `RoomRates` (STD 500000, SUP 750000, DLX 1000000, `decimal`), thiếu → `ROOM_RATE_NOT_CONFIGURED`; `ErrorCodes` thêm `GUEST_ID_REQUIRED` (400), `ROOM_RATE_NOT_CONFIGURED` (422) và map trong `ErrorHandlingMiddleware`. Test đơn vị cho validator, rate provider, `Booking`
- Layer and file boundary: `Domain/Enums/BookingChannel.cs` (mới), `Domain/Entities/Booking.cs`, `UseCase/Bookings/BookingGuestInfo.cs` (mới), `UseCase/Ports/IRoomRateProvider.cs` (mới), `Infra/Configuration/RoomRateOptions.cs` (mới), `Program.cs` (đăng ký provider và options), `appsettings.json` (section `RoomRates`), `Shared/Errors/ErrorCodes.cs`, `Interface/Middleware/ErrorHandlingMiddleware.cs`, `tests/BookingSimulator.Api.Tests/Bookings/BookingInputValidatorTests.cs` (mới), `tests/.../Fakes/` (tối thiểu)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: none (đầu Nhóm 9; Agent dừng API 5220 `bgm7bv5qx` trước khi build)
- Estimated effort: 3–4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: persistence schema groundwork (entity), public error contract, personal data
- Shared contract and sync-back: mã lỗi mới ghi SPEC §6.2; `appsettings.json` chỉ chứa đơn giá, không bí mật

### T033 — Cấu hình EF, migration `BookingInformation`, diễn tập database cô lập
- Intent reference: `REQ-136`, `REQ-143`, `NFR-018`; SPEC §5.2, §5.7; AC-084, AC-091
- Input and expected outcome: `BookingConfiguration`: `GuestPhone` 20, `GuestEmail` 254, `GuestIdNumber` 30, `OtaReference` 50, `BookingChannel` 20 (chuỗi), `NightlyRate`/`ExpectedTotal`/`DepositAmount` `decimal(18,2)`, hai cột giờ `time`, `AdultCount`/`ChildCount` `int`, `ActualCheckInAt` `datetime2`, `GuestName` giữ 120. Migration `<timestamp>_BookingInformation` sinh bằng `dotnet tool run dotnet-ef migrations add BookingInformation --project src/BookingSimulator.Api` (lệnh sinh code, giống precedent `RoomStatusV2`): thêm 13 cột, backfill `AdultCount = GuestCount`, `ChildCount = 0`, cột khác `NULL`; `Down` chỉ bỏ cột. Diễn tập trên DB cô lập: migrate tới `RoomStatusV2`, chèn booking cũ, `BACKUP ... WITH COPY_ONLY` → migrate → kiểm tra booking/sự kiện/lịch sử chuyển phòng/bản ghi nhận về không đổi, backfill đúng, cột mới `NULL` → `RESTORE ... WITH MOVE` sang tên mới → dữ liệu như trước migration → xóa cả hai DB. Không chạm `BookingSimulatorDB`; không `database update` lên DB thật
- Layer and file boundary: `Infra/Persistence/Configurations/BookingConfiguration.cs`, `Infra/Persistence/Migrations/<timestamp>_BookingInformation*.cs` + model snapshot, `tests/BookingSimulator.Api.Tests/Persistence/BookingInformationMigrationTests.cs` (mới), `plans/reports/` (evidence diễn tập)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T032
- Estimated effort: 3h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: persistence schema, business-data migration (chỉ DB cô lập)
- Shared contract and sync-back: schema `Bookings` +13 cột; evidence diễn tập `plans/reports/evidence-<timestamp>-booking-info-rehearsal.md`

### T034 — Handler Reservation, Walk-in, Check-in (kèm bổ sung giấy tờ/điện thoại), contract và truy vấn chi tiết
- Intent reference: `REQ-008`, `REQ-012`, `REQ-015`, `REQ-020`, `REQ-021`, `REQ-117`..`REQ-132`, `REQ-134`, `REQ-136`, `REQ-138`; AC-073..AC-084
- Input and expected outcome: `CreateReservationHandler`: dùng validator, kiểm tra chi nhánh/loại phòng khớp phòng (`ROOM_NOT_FOUND`/`VALIDATION_ERROR`), tính `nights`, giá từ provider, `expectedTotal`, cọc ≤ tổng, lưu mọi trường, giữ thứ tự kiểm tra cũ và kiểm tra lại mọi điều kiện nghiệp vụ (trạng thái, block, sức chứa, overlap) trong transaction; đơn giá/tổng/`nights` từ client bị bỏ qua. `WalkInHandler`: ngày nhận = `LocalTime.TodayLocal`, giấy tờ bắt buộc (`GUEST_ID_REQUIRED`), `DIRECT_WALK_IN`, không giờ đến, `ActualCheckInAt = now`, một transaction. `CheckInHandler`: nhận `guestIdNumber?` và `guestPhone?`; thứ tự lỗi trạng thái booking → phòng/block → ngày → giấy tờ → điện thoại; lưu giá trị còn thiếu + check-in cùng transaction; không ghi đè, không bắt nhập lại nếu đã có; `IN_HOUSE` lặp lại vẫn idempotent. Contract: `CreateReservationRequest`, `WalkInRequest`, `CheckInRequest { GuestIdNumber?, GuestPhone? }` (body tùy chọn), response chi tiết thêm trường mới với `guestIdMasked` + `hasGuestId`, tuyệt đối không trả số giấy tờ đầy đủ; booking cũ trả `null`, `adultCount = guestCount`; danh sách chỉ thông tin cốt lõi. Log không chứa giá trị giấy tờ/điện thoại/email. Test: AC-073..AC-084 (kể cả check-in lỗi không lưu giấy tờ, khách đã có giấy tờ không bị hỏi lại, bổ sung điện thoại cho booking cũ)
- Layer and file boundary: `UseCase/Bookings/CreateReservationHandler.cs`, `WalkInHandler.cs`, `CheckInHandler.cs`, `BookingQuery.cs`, `Interface/Contracts/BookingContracts.cs`, `Interface/Controllers/BookingsController.cs`, `tests/BookingSimulator.Api.Tests/Bookings/ReservationAndWalkInTests.cs`, `BookingLifecycleTests.cs`, `tests/.../Fakes/` (tối thiểu)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T032, T033
- Estimated effort: 4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: booking state transition, public API contract (breaking có chủ ý), personal data
- Shared contract and sync-back: SPEC §6, §7; frontend T038 đồng bộ contract; ghi trong Progress Log nếu chạm `Fakes/`

### T035 — Truy vấn danh mục và phòng khả dụng
- Intent reference: `REQ-099`, `REQ-133`, `REQ-134`; AC-079, AC-087
- Input and expected outcome: `GET api/rooms/catalog` (chi nhánh, loại phòng, phòng từ bảng `Rooms`, không hard-code) và `GET api/rooms/availability` (chi nhánh, loại, ngày nhận/trả, số khách, `mode` RESERVATION theo REQ-099 | WALK_IN chỉ `READY` không block không giữ; lọc sức chứa và overlap; trả `nightlyRate`, `nights`, `expectedTotal`); đây chỉ là hỗ trợ lọc, backend tạo booking vẫn kiểm tra lại (T034). Test cả hai mode và loại trừ MAINTENANCE/OUT_OF_SERVICE/block/overlap
- Layer and file boundary: `UseCase/Rooms/RoomAvailabilityQuery.cs` (mới), `Interface/Controllers/RoomsController.cs`, `Interface/Contracts/RoomBoardContracts.cs`, `Program.cs` (đăng ký query), `tests/BookingSimulator.Api.Tests/Rooms/RoomAvailabilityQueryTests.cs` (mới)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T034
- Estimated effort: 3h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: public API contract (thêm endpoint đọc), không đổi state
- Shared contract and sync-back: SPEC §7 (truy vấn); frontend T038 dùng contract này

### T036 — Test hồi quy backend: booking cũ, giữ dữ liệu, payload và log
- Intent reference: `REQ-135`, `REQ-136`, `REQ-137`, `REQ-138`, `NFR-018`; AC-084, AC-085, AC-086
- Input and expected outcome: Test chứng minh (không đổi hành vi nguồn trừ khi phát hiện lỗi thật, khi đó dừng báo): booking cũ không dữ liệu giả vẫn Room Move/Check-out/Cancellation và nhận phòng được (bổ sung giấy tờ + điện thoại); Room Move không tính lại đơn giá; Cancellation không xóa dữ liệu, không hoàn cọc; payload 5 loại sự kiện và `payloadJson` không chứa trường mới, `schemaVersion` vẫn `1.1`; response chi tiết không chứa số giấy tờ đầy đủ; log của các handler không chứa giấy tờ/điện thoại/email (dùng logger ghi nhận trong test); lỗi `VALIDATION_ERROR` không echo giá trị; hai request đồng thời cùng phòng/ngày chỉ một thành công. 8 trạng thái phòng và 4 nhánh Room Move không đổi
- Layer and file boundary: `tests/BookingSimulator.Api.Tests/Bookings/BookingInformationRegressionTests.cs` (mới), `tests/.../Integration/OutboundDeliveryTests.cs` (thêm assertion), `tests/.../Fakes/` (tối thiểu); sửa file nguồn chỉ khi test lộ lỗi nằm trong boundary T034 (ghi Progress Log)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T034, T035
- Estimated effort: 3h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: không đổi state; bằng chứng bảo mật dữ liệu cá nhân
- Shared contract and sync-back: evidence trong Progress Log; `/sdd-trace` REQ-117..REQ-143 ở T042

### T037 — Human Migration Gate — báo cáo tác động schema/dữ liệu (dừng, không đổi database thật)
- Intent reference: `REQ-143`; SPEC §5.7; PLAN §17.7; AC-091
- Input and expected outcome: Tạo báo cáo `.sdd/reviews/migration-gate-booking-simulator-<timestamp>.md`: danh sách 13 cột và kiểu, backfill, tác động lên booking hiện có (đếm chỉ đọc bằng `SELECT COUNT` nếu cần, không ghi), kết quả diễn tập T033 trên DB cô lập, kế hoạch backup COPY_ONLY + CHECKSUM + `RESTORE VERIFYONLY`, lệnh áp dụng `dotnet tool run dotnet-ef database update`, rollback bằng restore, điều kiện dừng API trước khi áp. Recommendation `PENDING HUMAN REVIEW`. **Dừng ở đây đến khi Human ghi APPROVED**; không backup, không áp migration, không khởi động API trên DB thật
- Layer and file boundary: `.sdd/reviews/` (báo cáo), `plans/reports/` (tham chiếu evidence)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required — Human Migration Gate (chặn T042)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T033, T036
- Estimated effort: 1h
- Profile binding and exact verification command: `N/A — task chỉ lập báo cáo và dừng ở checkpoint`
- Scope category: business-data migration (chỉ trình duyệt, chưa thực thi)
- Shared contract and sync-back: báo cáo gate; không đổi contract

### T038 — Frontend: validation dùng chung, api-client, nhãn và định dạng
- Intent reference: `REQ-139`..`REQ-142`, `NFR-019`; AC-088..AC-090
- Input and expected outcome: `booking-validation.ts` (hàm thuần cùng quy tắc backend: trim, tên, điện thoại, email, giấy tờ, OTA ↔ kênh, `HH:mm`, cọc, sức chứa, người lớn ≥ 1/trẻ em ≥ 0; dùng chung Reservation, Walk-in, hộp thoại giấy tờ); `api-client.ts` (type `BookingChannel`, request/response mới theo T034/T035, `getRoomCatalog`, `getAvailableRooms`, `checkIn` nhận body tùy chọn `guestIdNumber`, `guestPhone`, nhận diện lỗi `GUEST_ID_REQUIRED`/`ROOM_RATE_NOT_CONFIGURED`); `labels.ts` (nhãn kênh tiếng Việt, `formatVnd` không phần thập phân, nhãn "mô phỏng", `todayIso()` giữ `Asia/Ho_Chi_Minh`). Vitest cho từng quy tắc, mặc định và định dạng VND
- Layer and file boundary: `web/src/lib/booking-validation.ts` (mới), `web/src/lib/booking-validation.test.ts` (mới), `web/src/lib/api-client.ts`, `web/src/lib/labels.ts`, `web/src/lib/labels.test.ts`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T034, T035
- Estimated effort: 3h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test` (tại `D:\FULearning\Booking\web`)
- Scope category: public API contract phía client
- Shared contract and sync-back: đồng bộ với contract backend T034/T035

### T039 — Frontend: popup Reservation/Walk-in dùng chung và `GuestIdDialog`
- Intent reference: `REQ-099`, `REQ-131`, `REQ-139`, `REQ-140`, `REQ-141`, `REQ-142`; AC-088, AC-089
- Input and expected outcome: `BookingFormModal.tsx` thiết kế lại thành một component hai chế độ: năm nhóm (khách, nguồn, phòng và lưu trú, tài chính mô phỏng, ghi chú); chi nhánh → loại phòng → phòng từ API, prefill từ Room Board, lọc lại khi đổi ngày/khách, thông báo khi không có phòng; mã OTA chỉ cho Booking.com/Agoda và xóa khi đổi kênh; số đêm/giá/tổng chỉ đọc từ backend; lỗi dưới từng trường, loading, chặn gửi trùng, giữ dữ liệu khi backend lỗi; Walk-in: CCCD bắt buộc, nguồn cố định "Khách đến trực tiếp", không OTA/giờ đến, ngày nhận hôm nay chỉ đọc, ngày trả mặc định ngày mai, giờ trả 12:00, nút "Nhận phòng ngay"; rộng ~900px, hai cột desktop/một cột mobile, thân cuộn, không cuộn ngang. `GuestIdDialog.tsx` (dùng `Modal.tsx`) chỉ hiện ô còn thiếu (giấy tờ và/hoặc điện thoại), dùng validation chung. Vitest cho logic (mặc định, đổi kênh, trạng thái gửi)
- Layer and file boundary: `web/src/components/BookingFormModal.tsx`, `web/src/components/BookingFormModal.test.ts`, `web/src/components/GuestIdDialog.tsx` (mới), `web/src/components/GuestIdDialog.test.ts` (mới)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T038
- Estimated effort: 4h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test` (tại `D:\FULearning\Booking\web`)
- Scope category: frontend UI, personal data entry
- Shared contract and sync-back: không đổi contract; dùng `Modal.tsx` hiện có, không thêm package

### T040 — Frontend: luồng nhận phòng mọi đường, chi tiết booking, danh sách, Room Board
- Intent reference: `REQ-131`, `REQ-132`, `REQ-136`, `REQ-138`, `REQ-142`; AC-082..AC-084, AC-090
- Input and expected outcome: Mọi nút "Nhận phòng" (Room Board và Bookings, kể cả từ Drawer) dùng chung một luồng: đủ giấy tờ và điện thoại → nhận phòng ngay, không hỏi lại; thiếu (biết trước từ `hasGuestId`/`guestPhone` hoặc backend trả `GUEST_ID_REQUIRED`/`VALIDATION_ERROR` tên `guestPhone`) → mở `GuestIdDialog` rồi gửi cùng request; `BookingDetailDrawer` hiển thị năm nhóm, tài chính gắn "mô phỏng" định dạng VND, giấy tờ đã che, "Chưa có thông tin" cho booking cũ; `BookingsPage` chỉ thông tin cốt lõi; `RoomBoardPage` mở popup Reservation/Walk-in với prefill phòng. Vitest cho helper luồng nhận phòng và hiển thị booking cũ
- Layer and file boundary: `web/src/components/BookingDetailDrawer.tsx`, `web/src/components/BookingDetailDrawer.test.ts`, `web/src/pages/BookingsPage.tsx`, `web/src/pages/RoomBoardPage.tsx`, helper luồng nhận phòng trong `web/src/lib/` (tối thiểu, nếu cần)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T039
- Estimated effort: 4h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test` (tại `D:\FULearning\Booking\web`)
- Scope category: frontend UI, booking state transition qua API
- Shared contract and sync-back: không đổi contract; `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` cập nhật ở T042

### T041 — Vitest tổng và E2E trên database cô lập
- Intent reference: `REQ-117`..`REQ-143` (luồng người dùng); AC-073, AC-080..AC-084, AC-088..AC-090
- Input and expected outcome: Cập nhật E2E hiện có cho contract mới (client cũ thiếu trường bắt buộc sẽ fail — RR-09) và thêm kịch bản dữ liệu giả: tạo Reservation đủ trường, nhận phòng có `GuestIdDialog`, Walk-in thiếu rồi đủ giấy tờ, booking đã có giấy tờ nhận phòng không bị hỏi lại, khách tạo trước v3.0.0 (chèn trực tiếp vào DB cô lập) bổ sung điện thoại + giấy tờ, kiểm tra 1440px và 390px không cuộn ngang. E2E chạy trên API cổng 5230 → DB cô lập `BookingSimulatorDB_Test_*` theo harness T030/T031, tự xóa DB; không fallback `BookingSimulatorDB`; không có API key HotelOps
- Layer and file boundary: `web/e2e/room-turnover-loop.spec.ts`, `web/e2e/booking-information.spec.ts` (mới), `web/e2e/` helper/config hiện có (tối thiểu)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T040
- Estimated effort: 3h
- Profile binding and exact verification command: `npm run test`, `npm run test:e2e` (tại `D:\FULearning\Booking\web`; E2E ghi vào DB cô lập)
- Scope category: business-data mutation chỉ trên database test cô lập
- Shared contract and sync-back: không đổi contract; evidence ghi `plans/reports/`

### T042 — Backup, áp dụng `BookingSimulatorDB`, chín command, screenshot, tài liệu, traceability, post-code review
- Intent reference: SPEC §5.7; AC `[SA]` FR-15; AC-091; PLAN §17.7, §17.8
- Input and expected outcome: **Chỉ bắt đầu sau khi T037 được Human APPROVED và API 5220 đã dừng.** (1) backup `BookingSimulatorDB` `COPY_ONLY` + `CHECKSUM`, `RESTORE VERIFYONLY`, ghi đường dẫn file; (2) đếm trước (booking, sự kiện, lịch sử chuyển phòng, bản ghi nhận về, phòng theo trạng thái); (3) `dotnet tool run dotnet-ef database update`; (4) đếm sau: số lượng không đổi, `AdultCount = GuestCount`, `ChildCount = 0`, cột mới `NULL` cho booking cũ; (5) chín command Architecture Profile, evidence `plans/reports/evidence-<timestamp>-nine-commands.txt` (trong đó `npm run test:e2e` chạy trên DB cô lập); (6) screenshot popup Reservation, Walk-in (1440px và 390px), `GuestIdDialog`, chi tiết booking, booking cũ "Chưa có thông tin" — chỉ dữ liệu khách giả trên DB cô lập, không chụp dữ liệu thật; (7) cập nhật `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; (8) `@ears` + Progress Log + `/sdd-trace` REQ-117..REQ-143; (9) post-code report `.sdd/reviews/post-code-booking-simulator-<timestamp>.md`; sau đó dừng ở Human Final Review. Rollback nếu sai: dừng API → restore backup → không chạy API hiện tại trên DB đã restore. Dừng API/preview Agent đã khởi động; AC `[IN]` vẫn BLOCKED
- Layer and file boundary: `BookingSimulatorDB` (sau backup và gate), `plans/reports/` (evidence, screenshot), `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`, `.sdd/features/booking-simulator/TASKS.md`, `.sdd/reviews/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (Human Migration Gate đã duyệt; Human Final Review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T037 (APPROVED), T041
- Estimated effort: 3h
- Profile binding and exact verification command: cả chín command ở PLAN §1 (`dotnet-ef`, `sqlcmd`, `dotnet run` chỉ là lệnh hỗ trợ/vận hành)
- Scope category: business-data migration trên database thật, business-data mutation (E2E cô lập)
- Shared contract and sync-back: `/sdd-trace --feature=booking-simulator`; AC `[IN]` BLOCKED

## Nhóm 10 — SPEC 4.0.1 (bốn chiều trạng thái, Guest Support, lịch sử, UI/UX) — không làm lại T001..T042

T043 là task đầu tiên và bảo toàn baseline v3 trước mọi sửa code v4. Mọi task backend/frontend/E2E chỉ dùng DB cô lập; chỉ T056 chạm `BookingSimulatorDB`, sau Human Migration Gate T055. Task frontend dùng skill `ak:frontend-design` khi thực thi.

### T043 — Bảo toàn baseline v3 (task đầu tiên, trước mọi sửa code v4)
- Intent reference: PLAN §18.7 bước 0, Q19, R26; SPEC §5.10 (rollback); NFR-024
- Input and expected outcome: Repository chưa có commit. Tạo bản sao nguồn v3 nguyên trạng tại `D:\FULearning\Booking-v3-baseline\` (`src`, `tests`, `web` trừ `node_modules`/`bin`/`obj`/`dist`, `docs`, `.sdd`, `BookingSimulator.slnx`, `dotnet-tools.json`, `package*.json`, `*.csproj`, `appsettings*.json` chỉ giữ placeholder, không chép user secret/API key/chuỗi kết nối có mật khẩu). Sinh `MANIFEST.sha256` (SHA-256 từng tệp) và danh sách migration (mới nhất `20261206034011_BookingInformation`). Từ bản sao: `dotnet restore/build/test` (kỳ vọng 255 backend) và `npm ci` + `typecheck/lint/test` (kỳ vọng 58) trên DB cô lập `BookingSimulatorDB_Test_<guid>`; `dotnet publish` ra `D:\FULearning\Booking-v3-baseline\publish\`; đối chiếu migration v3 với snapshot EF (không ghi `BookingSimulatorDB`). Viết `RESTORE.md` (restore `.bak` rồi chạy build v3, không giả định có Git, không chứa bí mật). **Chạy lại task không ghi đè baseline đã kiểm chứng**: nếu manifest khớp và evidence PASS tồn tại thì chỉ xác minh băm. Không đặt baseline hoặc bản sao lưu vào Git. Evidence ở `plans/reports/baseline-v3-<timestamp>.md`
- Layer and file boundary: `D:\FULearning\Booking-v3-baseline\` (ngoài repo, chỉ tạo mới), `plans/reports/`; không sửa `src/`, `tests/`, `web/`
- Owner and dependencies: Agent (direct); blockedBy: none
- Estimated effort: 2h
- Sizing signal: within-guideline
- Profile binding and exact verification command: trong thư mục baseline: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`; tại `Booking-v3-baseline\web` (sau `npm ci`): `npm run typecheck`; `npm run lint`; `npm run test`; `npm run build`; `dotnet publish` (lệnh hỗ trợ)
- Scope category: preservation (không đổi source repo; chỉ sao chép, băm, kiểm chứng trên DB cô lập)
- Human checkpoint: required — Human xác nhận baseline trước khi T044 bắt đầu (checkpoint bảo toàn)
- High-risk review route: N/A
- Post-code review: required — evidence manifest, test v3, `RESTORE.md`
- Execution readiness: single-owned; direct
- Shared contract and sync-back: không đổi contract; manifest SHA-256 và `RESTORE.md` là input của T055/T056 (rollback)

### T044 — Domain: bốn chiều, projection, readiness, Support và History entity
- Intent reference: `REQ-144..REQ-156`, `REQ-174..REQ-181` (vòng đời), `REQ-194..REQ-197`, `REQ-251`; SPEC §5.1a, §5.9; PLAN §18.1 (Domain)
- Input and expected outcome: `Room` có `OccupancyState`, `CleaningState?`, `MaintenanceState`, `IsOutOfService`, `HasOpenIssue` và phương thức riêng từng chiều (kể cả khi `OCCUPIED`, `PassInspection` → rỗng; không đổi lưu trú/`CurrentBookingId`/`TurnoverNo`); `RoomReadiness` (REQ-147) và `RoomStatusProjection` (REQ-146); entity `GuestSupportRequest` + máy trạng thái 6 trạng thái; `RoomHistoryEvent`; enum/mã lỗi mới (`SUPPORT_NOT_ELIGIBLE`, `CONTRACT_INCOMPATIBLE`, … theo §6); unit test thuần domain (AC-092..AC-099, AC-132, AC-133 phần domain)
- Layer and file boundary: `src/BookingSimulator.Api/Domain/`, `src/BookingSimulator.Api/Shared/Errors/`, `tests/BookingSimulator.Api.Tests/Rooms/`
- Owner and dependencies: Agent (direct); blockedBy: T043
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: domain model, room state vocabulary
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required — thay đổi state vocabulary
- Execution readiness: single-owned; direct
- Shared contract and sync-back: không đổi API; `@ears` cho method mới; `/sdd-trace` REQ-144..156, 251

### T045 — Persistence: EF mapping, migration `MultiDimensionalRoomStatus`, backfill, diễn tập trên DB cô lập
- Intent reference: `REQ-241..REQ-248`, `REQ-203`; SPEC §5.8..§5.10; PLAN §18.3, §18.7 bước 5..7
- Input and expected outcome: Cấu hình EF cho cột mới `Rooms` (bốn chiều, mốc cập nhật), bảng `GuestSupportRequests`, `RoomHistoryEvents`, cột `RoomMoveHistories` (`SourceTurnoverNo`, …), `InboundReceipts` (`SchemaVersion`, `ResultByDimension`, `RequestCode`); `SupportCatalog` trong cấu hình; migration `MultiDimensionalRoomStatus` sinh bằng `dotnet tool run dotnet-ef migrations add` (không sửa migration đã áp), backfill theo §5.8; diễn tập xUnit trên `BookingSimulatorDB_Test_<guid>` (đủ tám trạng thái v3, đối chiếu số dòng, bốn chiều, projection = trạng thái cũ, chạy lại idempotent); script SQL idempotent ở `plans/reports/`. **Không áp migration thật**
- Layer and file boundary: `src/BookingSimulator.Api/Infra/Persistence/` (Configurations, Migrations, SeedData), `src/BookingSimulator.Api/appsettings.json` (chỉ `SupportCatalog`, không bí mật), `tests/BookingSimulator.Api.Tests/Persistence/`, `plans/reports/`
- Owner and dependencies: Agent (direct); blockedBy: T044
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`; `dotnet tool run dotnet-ef migrations script --idempotent` (lệnh hỗ trợ, ghi vào `plans/reports/`)
- Scope category: persistence schema, business-data migration (chỉ diễn tập)
- Human checkpoint: required (post-code review); migration thật chặn tới Human Migration Gate T055
- High-risk review route: N/A
- Post-code review: required — thay đổi persistence schema
- Execution readiness: single-owned; direct
- Shared contract and sync-back: script idempotent và báo cáo diễn tập là input của T055

### T046 — Vòng đời phòng, Room Board, mô phỏng và inbound cho phòng `OCCUPIED` (AS-26)
- Intent reference: `REQ-093`, `REQ-148..REQ-163`, `REQ-217..REQ-226`, `REQ-249`, `REQ-251`; AC-047, AC-057, AC-066, AC-092..AC-099, AC-117..AC-118, AC-129, AC-132, AC-133
- Input and expected outcome: Reservation/WalkIn/CheckIn/CheckOut/Cancel đặt chiều theo REQ-148..REQ-152; `RoomBoardQuery`/`RoomAvailabilityQuery` trả bốn chiều, nhãn thẻ, thống kê theo chiều; `SimulateRoomStatusHandler` theo §5.5a (thêm "Báo cần dọn dẹp", cho phép vệ sinh/bảo trì khi `OCCUPIED`, từ chối `ROOM_STATE_CONFLICT` chỉ khi vi phạm bất biến); `ApplyInboundRoomStatusHandler` nhận `1.0/1.1` theo §10.5.2 cho phòng `OCCUPIED`; test: phòng `OCCUPIED` được dọn/bảo trì mà giữ lưu trú, `CurrentBookingId`, `turnoverNo`, không `READY`, không tự chuyển/trả/hủy, tạo hỗ trợ không đổi vệ sinh/bảo trì; hồi quy v3 cập nhật kỳ vọng thay đổi có chủ ý
- Layer and file boundary: `src/BookingSimulator.Api/UseCase/` (Bookings, Rooms, Simulation, Integration/ApplyInboundRoomStatusHandler), `tests/BookingSimulator.Api.Tests/` (Bookings, Rooms, Simulation, Integration, `Fakes/TestWorld.cs` chỉnh tối thiểu)
- Owner and dependencies: Agent (direct); blockedBy: T045
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: booking/room state transition, business state
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required — thay đổi state transition
- Execution readiness: single-owned; direct
- Shared contract and sync-back: `@ears` REQ-093, 148..152, 251; `/sdd-trace` REQ-148..163, 217..226

### T047 — Room Move năm nhánh và lịch sử với liên kết tường minh (R27)
- Intent reference: `REQ-164..REQ-173`, `REQ-194..REQ-203`, `REQ-201`, `REQ-252`; AC-100..AC-102, AC-113, AC-114, AC-134..AC-138
- Input and expected outcome: `RoomMoveHandler` năm nhánh `sourceRoomCondition` + lý do bắt buộc, không nhánh nào xóa nghĩa vụ mở, ghi `RoomMoveHistory.SourceTurnoverNo` và `RoomHistoryEvent`; `HistoryLinker` ghi liên kết lúc phát sinh (`bookingId`, `roomMoveId`, `supportRequestId`, `turnoverNo`; kế thừa chỉ từ sự kiện mở cùng phòng/chiều/`turnoverNo`; trùng/sai thứ tự không ghi thêm); `HistoryQuery` hợp nhất nguồn, lịch sử booking theo liên kết. Test: Room Move rồi vệ sinh phòng nguồn hoàn thành; Check-out rồi bảo trì hoàn thành; hỗ trợ hoàn thành sau chuyển/trả phòng; hai booking liên tiếp trên một phòng; sự kiện trùng hoặc sai thứ tự; phòng `OCCUPIED` được dọn/bảo trì vẫn giữ lưu trú; không liên kết giả cho dữ liệu cũ
- Layer and file boundary: `src/BookingSimulator.Api/UseCase/Bookings/RoomMoveHandler.cs`, `src/BookingSimulator.Api/UseCase/History/`, `tests/BookingSimulator.Api.Tests/` (Bookings, History)
- Owner and dependencies: Agent (direct); blockedBy: T046
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: booking/room state transition, personal data (note lịch sử)
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required — thay đổi state transition
- Execution readiness: single-owned; direct
- Shared contract and sync-back: `@ears` REQ-164..173, 201, 252; `/sdd-trace` REQ-164..173, 194..203

### T048 — Guest Support: tạo, vòng đời, hủy, mô phỏng, truy vấn
- Intent reference: `REQ-174..REQ-193`, `REQ-250`; AC-103..AC-112, AC-130
- Input and expected outcome: Handler tạo (chỉ booking `IN_HOUSE` ở đúng phòng, `Idempotency-Key` 24 giờ, danh mục từ cấu hình, không quản lý kho), cập nhật trạng thái 6 trạng thái, hủy/từ chối có lý do, `SupportQuery`; mô phỏng tiếp nhận/xử lý/hoàn thành ở Standalone; yêu cầu giữ nguyên khi chuyển/trả phòng, `roomId` bất biến; lịch sử `SUPPORT`; không lưu tên khách; test AC liên quan
- Layer and file boundary: `src/BookingSimulator.Api/UseCase/Support/`, `tests/BookingSimulator.Api.Tests/Support/`
- Owner and dependencies: Agent (direct); blockedBy: T047
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: business state, personal data
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required — business state mới
- Execution readiness: single-owned; direct
- Shared contract and sync-back: `@ears` REQ-174..193; `/sdd-trace` REQ-174..193, 250

### T049 — Tích hợp: schema 1.2 đề xuất, `ContractCompatibility`, `CONTRACT_INCOMPATIBLE`, ordering theo chiều, endpoint inbound hỗ trợ
- Intent reference: `REQ-227..REQ-240`, `REQ-249`; SPEC §10.5, §10.5.5; AC-119..AC-124, AC-128, AC-131
- Input and expected outcome: `OutboundEventFactory` dựng payload 1.2 đầy đủ và giữ mặc định gửi 1.1; `ContractCompatibility` theo ma trận §10.5.5; sự kiện không biểu diễn được → `CONTRACT_INCOMPATIBLE` (lưu đủ payload 1.2, không gửi, không rollback, retry chỉ thủ công cùng `eventId`, Standalone không bao giờ gửi); inbound nhận `1.0/1.1/1.2` với ordering/dedup theo từng chiều; `POST /api/integration/guest-support-status`; `deliveryStatus` `NOT_SENT`; không gửi CCCD/hộ chiếu/điện thoại/email/tài chính khách; test các bất biến §18.6
- Layer and file boundary: `src/BookingSimulator.Api/UseCase/Integration/`, `src/BookingSimulator.Api/Infra/ExternalServices/`, `tests/BookingSimulator.Api.Tests/Integration/`
- Owner and dependencies: Agent (direct); blockedBy: T048
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: shared integration contract (PROPOSED), business state
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required — thay đổi integration contract
- Execution readiness: single-owned; direct
- Shared contract and sync-back: `/sdd-sync` khi HotelOps phản hồi 1.2; AC `[IN]` BLOCKED

### T050 — Interface: controller, DTO, OpenAPI và kiểm thử API + hồi quy backend v3
- Intent reference: `REQ-204..REQ-216` (hợp đồng API), `REQ-158..REQ-163`, `REQ-170..REQ-173`, `NFR-020..NFR-025`; PLAN §18.1 (Interface), §18.6
- Input and expected outcome: `RoomsController` (`GET api/rooms`, `{code}`, `{code}/history`, `{code}/support-requests`), `BookingsController` (`{code}/history`, `support-requests`, `support-requests/{requestCode}/status|cancel`, `room-move` với `sourceRoomCondition` + `reason`), `SimulationController` (`room-status`, Support), `IntegrationController` (`guest-support-status`); DTO/presenter, ánh xạ lỗi, Swagger; không thêm controller khác. Chạy toàn bộ test backend: v3 (255) đã cập nhật kỳ vọng có chủ ý + test v4 PASS; kiểm tra log/payload không chứa dữ liệu nhạy cảm
- Layer and file boundary: `src/BookingSimulator.Api/Interface/`, `tests/BookingSimulator.Api.Tests/` (API/contract test)
- Owner and dependencies: Agent (direct); blockedBy: T049
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`; `dotnet test BookingSimulator.slnx -c Debug --nologo`
- Scope category: public API contract (breaking có chủ ý)
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required — thay đổi public API
- Execution readiness: single-owned; direct
- Shared contract and sync-back: contract API là input của frontend T051..T053; `/sdd-trace` REQ-204..216

### T051 — Frontend nền: kiểu API, nhãn tiếng Việt, router, modal giữa màn hình, `HistoryTimeline` (dùng `ak:frontend-design`)
- Intent reference: `REQ-157..REQ-163`, `REQ-198`, `REQ-204..REQ-216`, `NFR-022..NFR-023`; PLAN §18.2
- Input and expected outcome: `lib/api-client.ts` + kiểu mới, `lib/labels.ts` (nhãn theo §5.1b, ghép nhãn thẻ phòng: phòng `OCCUPIED` + công việc mở, không nhãn dư thừa — REQ-158), router `/bookings/:bookingCode`, `/rooms/:roomCode`, `Modal` (giữa màn hình, đóng bằng phím/bấm nền), `HistoryTimeline` (bộ lọc trong URL query, phân trang, múi giờ `Asia/Ho_Chi_Minh`); không thêm package/sidebar; Vitest cho nhãn và lọc
- Layer and file boundary: `web/src/lib/`, `web/src/components/` (`Modal`, `HistoryTimeline`, `StatusBadge`), `web/src/App.tsx`/router
- Owner and dependencies: Agent (direct); blockedBy: T050
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: tại `web`: `npm run typecheck`; `npm run lint`; `npm run test`; `npm run build`
- Scope category: frontend routing, public API contract consumer
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- Shared contract and sync-back: khớp contract T050; không hard-code danh mục vật tư

### T052 — Frontend: Room Board, Room Detail, Room Move và mô phỏng Standalone (dùng `ak:frontend-design`)
- Intent reference: `REQ-158..REQ-173`, `REQ-204..REQ-210`, `REQ-217..REQ-226`; AC-092..AC-102, AC-115..AC-118, AC-132, AC-133
- Input and expected outcome: `RoomBoardPage` (bộ lọc nhiều chiều trong URL, thống kê theo chiều, thẻ đa nhãn, chỉ báo yêu cầu hỗ trợ), `RoomDetailPage` (bốn chiều, lịch sử, yêu cầu hỗ trợ), `RoomMoveDialog` (một nhóm radio năm lựa chọn, `INSPECTION_REQUIRED` mặc định, lý do bắt buộc), `SimulationDialog` (hành động theo luồng, kể cả vệ sinh/bảo trì cho phòng đang có khách; vô hiệu hóa kèm lý do khi Integrated); Vitest cho từng thành phần
- Layer and file boundary: `web/src/pages/RoomBoardPage.tsx`, `web/src/pages/RoomDetailPage.tsx`, `web/src/components/` (`RoomMoveDialog`, `SimulationDialog`)
- Owner and dependencies: Agent (direct); blockedBy: T051
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: tại `web`: `npm run typecheck`; `npm run lint`; `npm run test`; `npm run build`
- Scope category: frontend UI
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- Shared contract and sync-back: không đổi contract; `/sdd-trace` REQ-204..210

### T053 — Frontend: Booking Detail ba tab, Guest Support, Integration Data (dùng `ak:frontend-design`)
- Intent reference: `REQ-174..REQ-193`, `REQ-198..REQ-203`, `REQ-204..REQ-216`, `REQ-238`; AC-103..AC-116, AC-124
- Input and expected outcome: `BookingDetailPage` (ba tab, lịch sử booking theo liên kết), `SupportRequestDialog`, `SupportRequestList`, `IntegrationEventPage` và mở rộng `IntegrationDataPage` (loại sự kiện mới, `requestCode`, `schemaVersion`, `CONTRACT_INCOMPATIBLE` với lý do tiếng Việt, nút retry thủ công), cập nhật `BookingsPage`; gỡ `BookingDetailDrawer`; không thêm sidebar/trang quản lý
- Layer and file boundary: `web/src/pages/` (`BookingDetailPage`, `IntegrationEventPage`, `BookingsPage`, `IntegrationDataPage`), `web/src/components/` (`SupportRequestDialog`, `SupportRequestList`, xóa `BookingDetailDrawer`)
- Owner and dependencies: Agent (direct); blockedBy: T051
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: tại `web`: `npm run typecheck`; `npm run lint`; `npm run test`; `npm run build`
- Scope category: frontend UI, personal data (hiển thị)
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- Shared contract and sync-back: không đổi contract

### T054 — Vitest tổng, E2E Playwright `workers: 1` trên DB cô lập, screenshot 1440/390
- Intent reference: AC `[SA]` §7.4c; AC-116, AC-125..AC-127; NFR-023, NFR-025
- Input and expected outcome: Chạy Vitest tổng; cập nhật kịch bản E2E (bốn chiều, Room Move năm nhánh, Guest Support, lịch sử booking sau chuyển/trả phòng, phòng đang có khách được dọn dẹp/bảo trì) trên DB cô lập `BookingSimulatorDB_Test_<guid>` với `workers: 1`; screenshot desktop 1440 và mobile 390 (Room Board, Booking Detail, Room Detail, popup Room Move, popup Guest Support, lịch sử, Integration Data) bằng dữ liệu giả, không dữ liệu nhạy cảm trong log/ảnh; không chạy app/E2E trên `BookingSimulatorDB`
- Layer and file boundary: `web/e2e/`, `web/playwright.config.ts`, `plans/reports/` (evidence, screenshot)
- Owner and dependencies: Agent (direct); blockedBy: T050, T052, T053
- Estimated effort: 4h
- Sizing signal: within-guideline
- Profile binding and exact verification command: tại `web`: `npm run typecheck`; `npm run lint`; `npm run test`; `npm run build`; `npm run test:e2e`
- Scope category: business-data mutation chỉ trên DB cô lập
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- Shared contract and sync-back: AC `[IN]` BLOCKED

### T055 — Human Migration Gate — báo cáo tác động và dừng (không đổi database thật)
- Intent reference: `REQ-241..REQ-248`; SPEC §5.10; PLAN §18.7 bước 8
- Input and expected outcome: Tạo `.sdd/reviews/migration-gate-booking-simulator-<timestamp>.md`: schema thay đổi, backfill §5.8, tác động dữ liệu (đếm chỉ đọc nếu Human cho phép), kết quả diễn tập T045 và E2E T054, script idempotent, đường dẫn và băm baseline T043, kế hoạch `BACKUP DATABASE ... COPY_ONLY, CHECKSUM` + `RESTORE VERIFYONLY`, lệnh áp dụng, kế hoạch rollback (restore + build v3 từ baseline). Dừng API cổng 5220 nếu đang chạy. **Dừng chờ Human duyệt**
- Layer and file boundary: `.sdd/reviews/` (báo cáo), `plans/reports/` (tham chiếu evidence)
- Owner and dependencies: Agent (direct); blockedBy: T045, T054
- Estimated effort: 1h
- Sizing signal: within-guideline
- Profile binding and exact verification command: `N/A — task chỉ lập báo cáo và dừng ở checkpoint`
- Scope category: business-data migration (chỉ trình duyệt)
- Human checkpoint: required — Human Migration Gate (chặn T056)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- Shared contract and sync-back: báo cáo gate; không đổi contract

### T056 — Backup, áp migration `BookingSimulatorDB`, chín command, tài liệu, traceability, post-code review, Human Final Review
- Intent reference: `REQ-241..REQ-248`, AC-125..AC-127; PLAN §18.7 bước 9..10, §18.8
- Input and expected outcome: **Chỉ bắt đầu sau khi T055 được Human APPROVED.** (1) backup `COPY_ONLY` + `CHECKSUM`, `RESTORE VERIFYONLY`; (2) đếm trước; (3) `dotnet tool run dotnet-ef database update`; (4) đếm sau, đối chiếu projection = trạng thái cũ; (5) chín command của Architecture Profile; (6) cập nhật `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; (7) `/sdd-trace --feature=booking-simulator` REQ-144..REQ-252; (8) báo cáo post-code `.sdd/reviews/post-code-booking-simulator-<timestamp>.md`; (9) Human Final Review. Rollback theo `RESTORE.md` ở baseline v3
- Layer and file boundary: `BookingSimulatorDB` (sau backup và gate), `plans/reports/`, `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`, `.sdd/features/booking-simulator/TASKS.md`, `.sdd/reviews/`
- Owner and dependencies: Agent (direct); blockedBy: T055 (APPROVED)
- Estimated effort: 3h
- Sizing signal: within-guideline
- Profile binding and exact verification command: cả chín command ở PLAN §1 (`dotnet-ef`, `sqlcmd` là lệnh hỗ trợ)
- Scope category: business-data migration trên database thật
- Human checkpoint: required (Human Migration Gate đã duyệt; Human Final Review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- Shared contract and sync-back: `/sdd-trace`, `/sdd-sync`; AC `[IN]` BLOCKED

---

## Dependencies tóm tắt

```
T001 → T002 → T003 → T004 → T005 → T006 → T007 → T008 → T009
     → T010 → T011 → T012 → T013 → T014 → T015 → T016 → T017
     → T018 → T019 → T020
     → T021 → T022 → T023 → T024   (bug fix SPEC 1.0.3)
     → T025 → {T026, T027, T028} → T029 → T030 → T031   (SPEC 2.0.0)
     → T032 → T033 → T034 → T035 → T036 → T037 [Human Migration Gate]   (SPEC 3.0.1, backend)
     → T034/T035 → T038 → T039 → T040 → T041                              (SPEC 3.0.1, frontend)
     → {T037 APPROVED, T041} → T042 [áp migration thật, chín command, Human Final Review]
     → T043 [baseline v3] → T044 → T045 → T046 → T047 → T048 → T049 → T050   (SPEC 4.0.1, backend, DB cô lập)
     → T050 → T051 → {T052, T053} → T054                                      (SPEC 4.0.1, frontend + E2E, DB cô lập)
     → {T045, T054} → T055 [Human Migration Gate, dừng] → T056 [áp migration thật, chín command, Human Final Review]
```

Nhóm 10: T044..T050 tuần tự (cùng `Fakes/TestWorld.cs`, cùng contract); T052 và T053 không ghi cùng file nhưng chạy tuần tự ở `direct`; Playwright `workers: 1` khi dùng chung DB test. Chỉ T056 chạm `BookingSimulatorDB`.

Backend T032..T036 chạy tuần tự (cùng `Fakes/TestWorld.cs`, cùng contract); frontend T038 chỉ bắt đầu sau contract T034/T035 ổn định. T038..T041 không cần Gate vì chỉ dùng DB cô lập; chỉ T042 chạm `BookingSimulatorDB`.

T026, T027, T028 không ghi cùng file (move/outbound; guard/cancel/board; simulation/inbound) nhưng chạy tuần tự ở chế độ `direct`; test dùng chung `Fakes/TestWorld.cs` chỉ được chỉnh tối thiểu, ghi rõ trong Progress Log.

## Risks

| # | Rủi ro | Mitigation |
| :--- | :--- | :--- |
| 1 | SQL Server chưa sẵn sàng | Tiếp tục code; đánh dấu BLOCKED cho migration/E2E, không đổi provider |
| 2 | Một task kéo dài do phình UI | Giữ đúng ba màn hình; cắt hiệu ứng, không cắt hành động |
| 3 | Contract HotelOps thay đổi giữa chừng | `/sdd-sync` cập nhật SPEC §10 trước khi sửa client |
| 4 | App khởi động trước T031 tự áp migration lên `BookingSimulatorDB` chưa backup | Cấm chạy app/E2E trên DB thật trước T031; T025–T030 chỉ test in-memory và DB cô lập |
| 5 | Migration không đảo ngược dữ liệu (R9) | Diễn tập backup/restore ở T025; backup COPY_ONLY ở T031 trước khi áp dụng |
| 6 | Schema `1.1` chưa được HotelOps chấp thuận (R10) | Không tuyên bố tích hợp; AC `[IN]` BLOCKED |
| 7 | Migration `BookingInformation` thêm cột vào bảng có dữ liệu thật (PLAN R13) | Diễn tập backup/restore ở T033; Human Migration Gate T037; backup COPY_ONLY + CHECKSUM + `RESTORE VERIFYONLY` trước khi áp ở T042 |
| 8 | Giấy tờ/điện thoại/email lọt vào log, payload, response, evidence hoặc screenshot (PLAN R14) | Validator không echo giá trị; test log/payload/response ở T036; chỉ dùng dữ liệu giả; evidence và screenshot không chứa dữ liệu thật |
| 9 | Client/E2E cũ thiếu trường bắt buộc (PLAN R15, SPEC RR-09) | Frontend và E2E cập nhật cùng phiên bản ở T038..T041 |
| 10 | Lệch validation giữa frontend và backend (PLAN R16) | Backend là nguồn quyết định; test từng quy tắc ở T032 và T038 |
| 11 | Availability API cũ/lệch so với trạng thái thật khi tạo booking | API chỉ lọc; T034 kiểm tra lại trong transaction `ExecuteSerializableAsync` |
| 13 | Baseline v3 không dùng được khi rollback (PLAN R26) | T043: sao chép ngoài repo, SHA-256, test v3 trên DB cô lập, `dotnet publish`, `RESTORE.md`; không ghi đè baseline đã kiểm chứng; T044 không bắt đầu thiếu T043 |
| 14 | Liên kết lịch sử sai booking (PLAN R27, SPEC RR-17) | T047: `HistoryLinker` ghi lúc phát sinh, kế thừa chỉ từ sự kiện mở cùng phòng/chiều/`turnoverNo`; AC-134..AC-138 |
| 15 | Cập nhật khi `OCCUPIED` bị hiểu thành làm phòng sẵn sàng (PLAN R28) | T044/T046: method theo chiều không đổi lưu trú; test AC-132, AC-133 |
| 16 | Migration thật phá dữ liệu (PLAN R18..R22) | T045 diễn tập; T055 Human Migration Gate; T056 backup `COPY_ONLY, CHECKSUM` + `RESTORE VERIFYONLY`; rollback bằng restore + baseline v3 |
| 17 | `CONTRACT_INCOMPATIBLE` bị hiểu thành đã gửi (PLAN §18.6) | T049: không `ACKNOWLEDGED` khi chưa gửi, không rollback, retry thủ công cùng `eventId`, Standalone không gửi |
| 12 | Patch SPEC 3.0.1 (HD-06) bổ sung điện thoại khi nhận phòng nằm ngoài bản 3.0.0 đã lock | Ghi rõ HD-06; Human xác nhận khi duyệt TASKS này |

## Change Impact Record

- **TASKS v4.0.0 (2026-12-06)**: thêm Nhóm 10 (T043..T056) thực thi PLAN v4.0.1 §18 cho SPEC v4.0.1 (REQ-144..REQ-252). Changed intent/assumption: baseline v3 được bảo toàn trước mọi sửa code (T043); bốn chiều trạng thái phòng; phòng `OCCUPIED` nhận cập nhật vệ sinh/bảo trì hợp lệ (AS-26 REVISED); lịch sử booking theo liên kết tường minh (R27 REVISED); Room Move năm nhánh; Guest Support; schema 1.2 đề xuất, mặc định 1.1, `CONTRACT_INCOMPATIBLE`; frontend Booking/Room Detail và modal giữa màn hình. Feature Lock: locked scope SPEC §12 v4.0.x, không thêm module quản lý vệ sinh/bảo trì/kho. Material state-change: persistence schema (T045), business-data migration trên DB thật (T056, sau Gate T055), public API contract breaking (T050), shared integration contract PROPOSED (T049), personal data (T047..T049, T053, T054), business-data mutation chỉ trên DB cô lập (T054). Downstream invalidated: code/test theo PLAN §18.1/§18.2, E2E, `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; T001..T042 không bị làm lại. Required trace/test/sync: chín command ở T056; Playwright `workers: 1`; `/sdd-trace` REQ-144..REQ-252; `/sdd-sync` khi HotelOps phản hồi 1.2. Review follow-up: Human Final Review `TASKS.md` v4.0.0, rồi `/add-execute --feature=booking-simulator --task=T043`; checkpoint Human: T043 (baseline), T055 (Migration Gate), T056 (Final Review).

- Changed intent, requirement, architecture, or task assumption: thêm Nhóm 9 (T032..T042) thực thi PLAN v3.0.0 §17 cho SPEC v3.0.1 — thông tin khách, kênh và mã OTA, người lớn/trẻ em, giờ dự kiến, tài chính mô phỏng (đơn giá cấu hình, tổng dự kiến, cọc), giấy tờ bắt buộc cho Walk-in và mọi đường nhận phòng (kèm bổ sung điện thoại còn thiếu cho booking cũ, HD-06), truy vấn phòng khả dụng, popup Reservation/Walk-in dùng chung, chi tiết booking, migration `BookingInformation`. T001..T031 giữ `DONE`, không thực thi lại. Test viết trong từng task; T036 là test hồi quy chéo, không đổi hành vi.
- Feature Lock boundary affected: locked scope SPEC v3.0.x §12; không thêm deferred scope, không màn hình, package, bảng, Login/Logout hay thanh toán; 8 trạng thái phòng, 4 nhánh Room Move, schema `1.1` không đổi.
- Material state-change classification: persistence schema (T033), business-data migration trên database thật (T042, sau Human Migration Gate T037 và backup), booking state transition (T034), public API contract breaking có chủ ý (T034, T035, T038), personal data (T032, T034, T036, T039..T041), business-data mutation chỉ trên DB cô lập (T041).
- Downstream artifacts invalidated: code và test của PLAN §17.1/§17.2; E2E `room-turnover-loop.spec.ts`; `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; evidence T031 không còn đại diện cho bản v3.0.x.
- Required trace, test, and sync actions: exact command theo từng task; chín command ở T042; `/sdd-trace --feature=booking-simulator` cho REQ-117..REQ-143; `/sdd-sync` khi HotelOps phản hồi schema `1.1`.
- Review follow-up: Human Final Review `TASKS.md` v3.0.0, rồi `/add-execute --feature=booking-simulator --task=T032`; Human Migration Gate ở T037; post-code review sau T042.
- Cập nhật sau T042 (2026-12-06): đã thực hiện `/sdd-trace` REQ-117..143 (27/27 COVERED, 0 orphan; TRACE-T1 ghi nhận), chín command EXIT 0, migration thật đã áp sau backup, `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` đồng bộ SPEC 3.0.1. Chỉ đổi thêm comment `@ears` và `web/playwright.config.ts` (`workers: 1`); không đổi SPEC, PLAN, logic nghiệp vụ hay contract. `/sdd-sync`: chưa cần (schema outbound `1.1` không đổi; HotelOps thật chưa phản hồi). Review còn lại: Human Final Review `.sdd/reviews/post-code-booking-simulator-261206-t042.md`.

## AI Agent Recommendation

- **Status:** PENDING HUMAN REVIEW
- **Scope:** `TASKS.md` v4.0.0 — thêm Nhóm 10 (T043..T056), cập nhật header, dependency, risk. T001..T042 và Execution Record/Progress Log cũ giữ nguyên.
- **Recommendation:** Phê duyệt và cấp Follow-up `/add-execute --feature=booking-simulator --task=T043` (task đầu bảo toàn baseline v3), sau đó theo dependency tới T054; T055 là Human Migration Gate; T056 chỉ sau khi T055 APPROVED.
- **Evidence:** SPEC v4.0.1 `APPROVED & LOCKED`; PLAN v4.0.1 `APPROVED`; ranh giới file lấy từ PLAN §18.1/§18.2; exact command lấy từ Architecture Profile v1.2.0; baseline v3 tại `D:\FULearning\Booking-v3-baseline\` do Human duyệt (Q19).
- **Risks and assumptions:** (a) repository chưa có commit nên rollback dựa vào baseline T043 + backup DB; (b) không chạy app/E2E trên `BookingSimulatorDB` trước T056; (c) timestamp migration do `dotnet-ef` sinh; (d) AC `[IN]` BLOCKED; (e) outbound 1.1 làm sự kiện v4 không biểu diễn được ghi `CONTRACT_INCOMPATIBLE` tới khi HotelOps xác nhận 1.2; (f) `Fakes/TestWorld.cs` dùng chung nên backend chạy tuần tự.
- **Alternatives considered:** (1) gộp T044+T045 — không chọn, vượt sizing ~4h; (2) áp migration ngay sau T045 — không chọn, cần Human Migration Gate sau evidence backend + frontend + E2E; (3) E2E trên DB thật — không chọn, vi phạm ràng buộc; (4) frontend song song backend — không chọn, cần contract T050 ổn định.
- **Required human decision:** Phê duyệt `TASKS.md` v4.0.0 (T043..T056) và ghi nhận T043, T055, T056 là checkpoint Human.

## Human Final Review

- Status: APPROVED
- Decision: Phê duyệt TASKS v4.0.0 (T043..T056) sau lint 0 error/0 warning (`.sdd/reviews/lint-booking-simulator-tasks-4.0.0.md`); T043 bảo toàn baseline v3 trước mọi sửa code; backend/frontend/E2E chỉ trên DB cô lập; checkpoint Human T043, T055 (Migration Gate), T056 (Final Review); T044..T054 chạy liên tục sau khi T043 được duyệt; không làm lại T001..T042.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T16:00:00+07:00
- Follow-up: /add-execute --feature=booking-simulator --task=T043
- Lịch sử: v3.0.0 APPROVED bởi tranc (Project Owner) lúc 2026-12-06T10:36:13+07:00 (follow-up `/add-execute --feature=booking-simulator --task=T032`); bản duyệt đó không áp dụng cho v4.0.0. v2.0.0 APPROVED bởi tranc (Project Owner); bản duyệt đó không áp dụng cho v3.0.0.

## Current Handoff State

### Handoff v4.0.0 (2026-12-06)
- TASKS v4.0.0 `APPROVED` (tranc, 2026-12-06T16:00:00+07:00). Đang thực thi T043; dừng ở checkpoint T043, sau đó T044..T054 liên tục, dừng ở T055.
- Sau khi Human duyệt: `/add-execute --feature=booking-simulator --task=T043` (baseline v3), rồi tuần tự theo dependency; dừng ở T055 (Human Migration Gate).
- T001..T042 DONE theo v3.0.0 (bản sao `history/TASKS-v3.0.0.md`); các Execution Record bên dưới là lịch sử v3.

### Execution Record — E-booking-simulator-T032..T036-A1
- Execution mode: `direct` (canonical `Project Ownership: solo`, `Agent Execution: direct`)
- Runtime identity/enforcement: `UNVERIFIED` — không có host-controlled claim
- Selection: `T032..T036`, thứ tự T032 → T033 → T034 → T035 → T036; sau đó T037 (báo cáo gate, dừng) và T038..T041 song song theo dependency trên DB cô lập
- Classification: sequential-handoff
- Immutable inputs: SPEC v3.0.1 `APPROVED & LOCKED`, PLAN v3.0.0 `APPROVED`, TASKS v3.0.0 `APPROVED` (2026-12-06T10:36:13+07:00), profile v1.2.0
- Checkpoint: Human (tranc — Project Owner) cho phép chạy liên tục T032..T036 và T038..T041 trên DB test cô lập; T037 và T042 là Human checkpoint; cấm reset/áp migration thật, cấm HotelOps2, cấm commit/push
- Task grants: T032..T036 `DISPATCHED/UNCONSUMED` tại preflight, consume lần lượt trước mỗi task action; consumer `session-direct-261206-1040`. API 5220 đã dừng (cổng trống); Vite của người dùng không bị đụng
- Integration state: T032..T036 đã thực thi (255 PASS / 0 FAIL / 2 SKIP), chờ Human post-code review; T037 báo cáo Human Migration Gate đang chờ Human; T038..T041 đã thực thi trên DB cô lập (chờ post-code review). `BookingSimulatorDB` chưa bị migrate/sửa; không chạy API; không commit/push
- Retry count: 0
- Residual blocker: AC `[IN]` BLOCKED (HotelOps thật chưa có)
- Scope exception (Human-approved, tranc — Project Owner, 2026-12-06): `Modal.tsx` (size `xl`), `BookingsPage.tsx` và `IntegrationDataPage.tsx` (class `relative` sửa tràn ngang 390px) nằm ngoài boundary T039/T040; không đổi contract, không thêm chức năng. Review: `.sdd/reviews/post-code-booking-simulator-261206-t032-t041.md`

### Execution Record — E-booking-simulator-T042-A1
- Execution mode: `direct` (canonical `Project Ownership: solo`, `Agent Execution: direct`); runtime identity/enforcement `UNVERIFIED`
- Selection: `T042`; classification `single-owned`
- Immutable inputs: SPEC v3.0.1 `APPROVED & LOCKED`, PLAN v3.0.0 `APPROVED`, TASKS v3.0.0 `APPROVED`; post-code T032..T041 `APPROVED` (2026-12-06T11:45:21+07:00); Migration Gate T037 `APPROVED` (2026-12-06T11:47:00+07:00)
- Checkpoint: Human (tranc — Project Owner) cho phép T042 liên tục tới Human Final Review, thêm comment `@ears` REQ-130/134/135/137/138/143 (không đổi logic), áp migration `BookingInformation` sau backup đã kiểm chứng
- Task grant: T042 attempt 1 `DISPATCHED` → `CONSUMED` trước action; consumer `session-direct-261206-1150`
- Preflight (2026-12-06 ~11:50): cổng 5220/5230/4173 trống; không còn tiến trình dotnet; 0 session trên `BookingSimulatorDB`; không còn DB `BookingSimulatorDB_Test_*`; Vite của Human (5173, PID 22940) giữ nguyên
- Integration state: T042 đã thực thi A–E, chờ Human Final Review. **A** trace REQ-117..143: 27/27 có `@ears`, 0 orphan (`.sdd/reviews/trace-booking-simulator-261206-t042.md`; TRACE-T1 ghi nhận, không refactor test). **B** backup COPY_ONLY + CHECKSUM + VERIFYONLY hợp lệ, source snapshot ngoài repo, migration `BookingInformation` áp một lần, dữ liệu cũ bảo toàn (`plans/reports/evidence-261206-1153-t042-backup-migration.md`). **C** chín command EXIT 1–9 = 0 (command 9 đạt sau khi đặt `workers: 1` trong `web/playwright.config.ts`; không đổi test/assertion): backend 255 PASS / 0 FAIL / 2 SKIP, Vitest 58 PASS, E2E 8/8 PASS, lint 0 error / 14 warning (`plans/reports/evidence-261206-1205-nine-commands.txt`). **D** 18 screenshot 1440px/390px (`plans/reports/screenshots-261206-t042/`). **E** `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` cập nhật theo SPEC 3.0.1; báo cáo post-code `.sdd/reviews/post-code-booking-simulator-261206-t042.md`. Không chạy API trên `BookingSimulatorDB`; không commit/push; backup và snapshot nằm ngoài Git
- Retry count: 0
- Residual blocker: AC `[IN]` BLOCKED (HotelOps thật chưa có); 2 test `Real_hotelops_*` SKIP

### Execution Record — E-booking-simulator-T031-A1
- Execution mode: `direct` (canonical `Project Ownership: solo`, `Agent Execution: direct`)
- Runtime identity/enforcement: `UNVERIFIED` — không có host-controlled claim
- Selection: `T031` (gate migration bắt buộc sau T025..T030)
- Checkpoint (Human, tranc — Project Owner, 2026-12-06T09:28+07:00): chấp nhận kết quả T025–T030; chấp nhận 6 lint warning `only-export-components` + 2 warning cũ làm Known Issue, không refactor; phê duyệt T031, backup + migration `RoomStatusV2` trên `BookingSimulatorDB`, chuyển 3 phòng `AVAILABLE` → `DIRTY`; **không** phê duyệt E2E ghi dữ liệu trên `BookingSimulatorDB` — integration test/E2E chỉ dùng DB test cô lập, không reset/ghi dữ liệu thật, không gửi event mô phỏng sang HotelOps thật; dừng tại Human Final Review
- Task grant: T031 `DISPATCHED` → `CONSUMED` trước task action; consumer `session-direct-261206-0928`
- Integration state: T031 đã thực thi (A backup + migration `BookingSimulatorDB`, B chín command + E2E trên DB cô lập, C screenshot/docs/post-code report); post-code review `.sdd/reviews/post-code-booking-simulator-261206-t031.md` **APPROVED** (tranc — Project Owner, 2026-12-06T09:46:35+07:00); delivery T025..T031 hoàn tất. Follow-up: Manual acceptance testing and normal application use. Không commit/push
- Retry count: 0
- Residual blocker: AC `[IN]` BLOCKED (HotelOps thật chưa có)

### Execution Record — E-booking-simulator-T025..T030-A1
- Execution mode: `direct` (canonical `Project Ownership: solo`, `Agent Execution: direct`)
- Runtime identity/enforcement: `UNVERIFIED` — không có host-controlled claim
- Selection: `--task=T025..T030`, thứ tự T025 → T026 → T027 → T028 → T029 → T030
- Classification: sequential-handoff (T026..T028 phụ thuộc T025; T029/T030 phụ thuộc backend)
- Immutable inputs: SPEC v2.0.0 `APPROVED & LOCKED`, PLAN v2.0.0 `APPROVED`, TASKS v2.0.0 `APPROVED` (2026-12-06T09:06:48+07:00), profile v1.2.0
- Checkpoint: Human decision của TASKS v2.0.0 cho phép chạy liên tục T025..T030 chỉ trên database test cô lập; gate migration bắt buộc trước T031
- Task grants: T025..T030 cấp `DISPATCHED/UNCONSUMED` tại preflight, consume lần lượt trước mỗi task action; consumer `session-direct-261206-0907`. Trạng thái hiện tại: T025, T026, T027, T028, T029, T030 đều `CONSUMED` (task action đã chạy xong); T031 không có grant trong record này
- Integration state: T025..T030 đã thực thi, chờ Human post-code review; dừng tại gate migration bắt buộc trước T031. Chỉ dùng DB test cô lập `BookingSimulatorDB_Test_<guid>` (đã xóa sau test); `BookingSimulatorDB` không bị migrate/sửa; không chạy app, `dotnet run` hay E2E; không commit/push
- Retry count: 0
- Residual blocker: AC `[IN]` BLOCKED (HotelOps thật chưa có)

### Execution Record — E-booking-simulator-all-A1
- Execution mode: `direct` (resolved từ canonical `Project Ownership: solo`, `Agent Execution: direct`)
- Runtime identity/enforcement: `UNVERIFIED` — không có host-controlled claim
- Selection: `--all`, snapshot T001..T020 theo thứ tự khai báo
- Classification: sequential-handoff toàn chuỗi; T009→T010→T011→T012 là chuỗi shared/integration
- Immutable inputs: SPEC v1.0.2, PLAN v1.0.0, profile v1.2.0, TASKS v1.0.0
- Task grants: T001..T020 cấp `DISPATCHED/UNCONSUMED` tại preflight, consume lần lượt trước mỗi task action
- Integration state: T001..T020 đã thực thi; chờ Human post-code/delivery review. Agent không commit/push.
- Retry count: 0
- Residual blocker: HotelOps endpoint chưa tồn tại (AC `[IN]` sẽ BLOCKED); SQL Server cục bộ `MSSQL$CHI` khả dụng

### Progress Log

| Task | State | Evidence |
| :--- | :--- | :--- |
| T001 | DONE | Domain: 6 entity, 8 enum, `DomainRuleException`, 17 error code; xóa `WeatherForecast*`; `dotnet build BookingSimulator.slnx -c Debug --nologo` exit 0, 0 warning/0 error |
| T002 | DONE | `BookingSimulatorDbContext` + 6 configuration, 6 repository, `UnitOfWork`, `SeedData`, design-time factory; migration `20261205171526_InitialCreate`; build exit 0; `dotnet-ef database update` áp dụng thành công vào `BookingSimulatorDB` (localhost,1433) |
| T003 | DONE | `Program.cs` DI đầy đủ, `RequestIdMiddleware`, `ErrorHandlingMiddleware` theo ENG-02, API-key filter đọc config/env (AS-03), OpenAPI, migrate + seed có guard; build exit 0, 0 warning/0 error |
| T004 | DONE | `RoomBoardQuery`, `RoomBoardContracts`, `RoomsController` (`GET /api/rooms`), `LocalTime` (`Asia/Ho_Chi_Minh`); build exit 0, 0 warning/0 error |
| T005 | DONE | `CreateReservationHandler` (Serializable, AS-02, `RESERVATION` event), `BookingQuery`, `BookingContracts`, `BookingsController` (`POST /api/bookings`, `GET /api/bookings`, `GET /api/bookings/{code}`), `InvalidModelStateResponseFactory` trả `VALIDATION_ERROR`; build exit 0, 0 warning/0 error |
| T006 | DONE | `BookingCodeGenerator` (tách khỏi `CreateReservationHandler`), `CheckInHandler` (idempotent, thời điểm nhận phòng = `CreatedAt` của event `CHECK_IN`), `WalkInHandler` (`WALK_IN`, một transaction), `POST /api/bookings/{code}/check-in`, `POST /api/bookings/walk-in`, DI; build 0 warning/0 error; smoke thật trên SQL Server: check-in/idempotent/ROOM_NOT_READY/ROOM_BLOCKED/BOOKING_NOT_FOUND/INVALID_DATE_RANGE/GUEST_COUNT_EXCEEDS_CAPACITY/VALIDATION_ERROR đúng; `dotnet test` exit OK nhưng "No test is available" (suite thuộc T018) → NOT RUN, không phải PASS. Câu hỏi Human: reservation trong ngày làm phòng `RESERVED`, mà REQ-016 yêu cầu `READY` khi check-in → cần simulation/HotelOps đưa phòng về `READY` trước; giữ nguyên SPEC. Next: T007 |
| T007 | DONE | `CheckOutHandler` (idempotent, `ReleaseDirty` tăng turnover 1 lần, event `CHECK_OUT` mang turnover sau tăng), `BookingActionResult`/`BookingLookup` dùng chung, `POST /api/bookings/{code}/check-out`; build 0/0; smoke SQL Server: 301 → `DIRTY` t2, lặp lại idempotent cùng eventId, booking `CANCELLED` → `BOOKING_STATUS_INVALID`; `dotnet test` NOT RUN (suite rỗng, T018). Next: T008 |
| T008 | DONE | `RoomMoveHandler` (capacity/blocked/READY/overlap, nguồn `DIRTY`+turnover, đích `OCCUPIED`, `RoomMoveHistory`, event `ROOM_MOVE` từ phòng nguồn kèm mã nguồn/đích), `POST /api/bookings/{code}/room-move`; smoke: 102→201 OK (102 `DIRTY` t2, 201 `OCCUPIED`), lặp lại idempotent, →103 `ROOM_NOT_READY`, →104 `ROOM_BLOCKED`, body rỗng `VALIDATION_ERROR`, detail có `roomMoves` + `ROOM_MOVE`. Ghi chú: `RoomMoveHistory` không có cột turnover (REQ-038) → turnover phòng nguồn nằm trong payload event, không đổi schema. `dotnet test` NOT RUN. Next: T009 |
| T009 | DONE | `CancelBookingHandler` (chỉ `RESERVED`, phòng về `READY` khi đang giữ `RESERVED` theo AS-02, không `DIRTY`), thêm `Room.ReleaseReservation`, `POST /api/bookings/{code}/cancel`; smoke: BK-2026-9257D6 → `CANCELLED`, 201 `READY`, hủy lại → `BOOKING_STATUS_INVALID`. `dotnet test` NOT RUN. Next: T010 |
| T010 | DONE | `IHotelOpsClient` + `HotelOpsApiClient` (REST §10.2, `Authorization: ApiKey`, `Idempotency-Key`, timeout 10s, key đọc qua `ApiKeyRef` từ cấu hình), `DeliverOutboundEventHandler` (gửi sau commit; chỉ 202 hoặc 200 `duplicate` → `ACKNOWLEDGED`; Standalone không gọi ra), controller trả `outboundStatus`/`outboundError`; migration `AlignBookingEventsForInbound` (BookingId nullable, RoomCode/TurnoverNo/OccurredAt/Source). Smoke thật: Standalone → `PENDING`, Integrated thiếu key → `FAILED` kèm lỗi thật. `ACKNOWLEDGED` với HotelOps thật: BLOCKED `[IN]`. `dotnet test` NOT RUN (chưa có test). Human review: timeout 10s là assumption; cột `Source` ngoài PLAN §4 (cần cho REQ-070/074). Next: T011 |
| T011 | DONE | `IntegrationDataQuery` (lọc direction/status, tối đa 200, chi tiết payload JSON + phân loại field REQ-051), `RetryOutboundEventHandler` (chỉ `FAILED`, cùng `eventId`), `IntegrationController` `GET /api/integration/events`, `GET /events/{id}`, `POST /events/{id}/retry`. Smoke: list/detail OK, retry `FAILED` Integrated → FAILED attempts tăng, retry `PENDING` → 409 `DELIVERY_STATE_INVALID`, retry ở Standalone → 409. Human review: eventId không tồn tại dùng `VALIDATION_ERROR` (SPEC §6 không có `EVENT_NOT_FOUND`); retry ở Standalone bị từ chối (diễn giải REQ-069). Next: T012 |
| T012 | DONE | `ApplyInboundRoomStatusHandler` + `POST /api/integration/room-status` (`X-Api-Key` từ cấu hình/env, Data Annotations). Mọi lần nhận ghi bản ghi inbound nguồn `HOTELOPS` (`RECEIVED`/`REJECTED`, lỗi trong `LastError`); trùng `eventId` không áp lại. Smoke thật (key sinh tạm cho process, không lưu): 401 thiếu/sai key, 200 applied, 200 duplicate, 409 `STALE_TURNOVER`, 404 `ROOM_NOT_FOUND`, 422 `READY_CONDITION_NOT_MET` (inspection FAILED / chưa clean), 400 thiếu field / roomStatus ngoài §10.3; phòng 103 → `READY`/`HOTELOPS`/t3. Gọi từ HotelOps thật: BLOCKED `[IN]`. Human review: endpoint nhận ở cả hai chế độ; turnover lưu = max(nhận, cục bộ) theo AS-01; không đổi `IsBlocked` từ payload. Next: T013 |
| T013 | DONE | `SimulationModeService` (`GET/PUT /api/simulation/mode`, chỉ đổi mode + URL, trả `apiKeyConfigured` không trả khóa), `SimulateRoomStatusHandler` (`POST /api/simulation/room-status`, chỉ Standalone, CLEANING/INSPECTION/READY cho phòng DIRTY/CLEANING/INSPECTION, ghi `SIMULATED`), `ResetSimulationHandler` + port `ISimulationResetStore` + `Infra/Persistence/SimulationResetStore.cs` (`GET /api/simulation/reset` xem phạm vi, `POST` cần `confirm=true`), `Room.ResetFrom`/`DetachBooking`. Smoke thật: Integrated mô phỏng → 409; mô phỏng 201 CLEANING→INSPECTION→READY nguồn `SIMULATED`; reset không confirm → 400 `RESET_CONFIRMATION_REQUIRED`; reset confirm xóa bookings/events/moves/receipts, giữ 103 `READY`/`HOTELOPS`/t3, phòng khác về seed. Human review: thêm adapter infra + port ngoài boundary task (cần cho xóa DB); reset giữ nguyên IntegrationSetting. `dotnet test` NOT RUN. Next: T014 |
| T014 | DONE | App shell: `vite.config.ts` (Tailwind plugin, proxy `/api` → `BOOKING_SIMULATOR_API_URL` hoặc `http://localhost:5220`, không thêm CORS backend), `index.html` (`lang=vi`), `index.css` (token `@theme`), `App.tsx` (React Router 3 màn + `*` → `/`), `lib/` (`api-client`, `use-resource`, `use-debounced`, `app-context`, `labels`, `styles`, `command-result`), `components/` (`AppLayout`, `Button`, `StatusBadge`, `Feedback`, `Modal`, `ConfirmDialog`, `ToastViewport`); xóa asset demo scaffold. Verification: `npm run typecheck` exit 0; `npm run lint` 0 error/2 warning (`use-resource.ts` set-state-in-effect, deps spread); `npm run test` 1/1 PASS; `npm run build` exit 0. Human review: proxy thay CORS, file `lib/*` ngoài boundary liệt kê. Next: T015 |
| T015 | DONE | `pages/RoomBoardPage.tsx`: tìm mã phòng (debounce), lọc chi nhánh/tầng/loại/trạng thái kết hợp, tile có dải màu trạng thái, readiness tách biệt (REQ-007), khóa, turnover, nguồn trạng thái, booking hiện tại/sắp tới, hành động nhanh chỉ từ `availableActions`, trả phòng/hủy qua ConfirmDialog, toast nêu trạng thái gửi HotelOps; empty state nêu bộ lọc. Render-check với API thật + SQL Server (375/768/1440): 0 error; cảnh báo touch-target do headless pointer fine (control có `pointer-coarse:h-11`). Next: T016 |
| T016 | DONE | `pages/BookingsPage.tsx` (tìm/lọc trạng thái/phòng, bảng cuộn ngang trên mobile, form/drawer điều khiển bằng URL `new`/`room`/`booking`/`action=move`), `components/BookingFormModal.tsx` (reservation + walk-in, validate client, lỗi server theo `error_code`), `components/BookingDetailDrawer.tsx` (thao tác chỉ theo trạng thái, chuyển phòng chỉ phòng READY/không khóa/đủ sức chứa, lịch sử event + room move theo thời gian). Hai component ngoài boundary T016 → Human review. Render-check 0 error. Thao tác end-to-end qua UI chưa chạy tự động (Playwright thuộc T020). Next: T017 |
| T017 | DONE | `pages/IntegrationDataPage.tsx`: lọc hướng/trạng thái, bảng phòng/sự kiện/turnover/thời điểm/hướng/trạng thái/lỗi + nhãn nguồn, gửi lại khi `canRetry`, drawer payload JSON + phân loại trường + tải JSON, xuất danh sách JSON, panel mô phỏng (nhãn SIMULATED) chỉ khi `STANDALONE`, `INTEGRATED` hiện ghi chú; `SettingsPanel.tsx` (mode/URL, trạng thái API key không hiển thị khóa, reset với xem phạm vi + gõ `RESET`). Retry `ACKNOWLEDGED` với HotelOps thật: BLOCKED `[IN]`. Human checkpoint bắt buộc: UI review + thao tác reset phá hủy dữ liệu. Server dev đã dừng. Next: T018 |
| T018 | DONE | `tests/BookingSimulator.Api.Tests/`: `Fakes/InMemoryPorts.cs` (port viết tay, overlap giống adapter EF, `ScriptedHotelOpsClient` ghi rõ không phải bằng chứng tích hợp), `Fakes/TestWorld.cs` (usecase thật, giờ cố định 2026-06-15 10:00 VN), `Rooms/RoomBoardQueryTests.cs`, `Bookings/ReservationAndWalkInTests.cs`, `Bookings/BookingLifecycleTests.cs` (reservation, walk-in, check-in, check-out, move, cancel, idempotency, overlap, query). `dotnet test BookingSimulator.slnx -c Debug --nologo` exit 0, 39/39 PASS. **Spec gap cần Human quyết định (`/sdd-update --artifact=spec`)**: AS-02/REQ-013 đưa phòng `RESERVED` khi reservation đến hạn hôm nay, nhưng REQ-016 yêu cầu phòng `READY` để check-in → reservation trong ngày không bao giờ check-in được và Room Board không hiện `CHECK_IN`; test ghim đúng hành vi SPEC hiện tại, không vá code. Next: T019 |
| T019 | DONE | `Integration/OutboundDeliveryTests.cs` (Standalone không gọi ra, Integrated gửi đúng payload/eventId, `FAILED` không rollback nghiệp vụ, retry cùng eventId tới `ACKNOWLEDGED`, retry bị từ chối khi không `FAILED`/Standalone, Integration Data lọc hai hướng), `Integration/InboundRoomStatusTests.cs` (áp dụng nguồn `HOTELOPS`, turnover lấy max, trùng eventId không áp lại, `STALE_TURNOVER`, 5 trường hợp `READY_CONDITION_NOT_MET`, eventId bị từ chối gửi lại được, `ROOM_NOT_FOUND`, từ chối `OCCUPIED`/`RESERVED`, `READY` mở check-in khách sau), `Simulation/SimulationTests.cs` (chu trình DIRTY→CLEANING→INSPECTION→READY→check-in lần hai nhãn `SIMULATED`, từ chối ở Integrated, ràng buộc trạng thái/blocked, đổi mode/URL giữ `ApiKeyRef`, reset cần `confirm=true`); `TestWorld` thêm handler tích hợp. `dotnet test BookingSimulator.slnx -c Debug --nologo` exit 0: 72 PASS, 0 FAIL, 2 SKIP. Hai test SKIP là AC `[IN]` **BLOCKED** (HotelOps thật chưa tồn tại) — không tính là PASS. Xóa dữ liệu reset thật chỉ có smoke SQL Server ở T013, không có unit test adapter. Next: T020 |
| T020 | DONE — chờ Human delivery review | `web/e2e/room-turnover-loop.spec.ts`: qua UI trên API + SQL Server `BookingSimulatorDB` thật: phòng READY → walk-in (nhận phòng) → OCCUPIED → trả phòng → DIRTY (turnover +1) → mô phỏng CLEANING/INSPECTION/READY (nhãn SIMULATED) → đặt phòng ngày mai → nhận phòng từ drawer → OCCUPIED. Test không reset DB, chỉ tạo booking mới (lần chạy này: phòng 102, BK-2026-983A3C còn `IN_HOUSE`); đặt chế độ STANDALONE rồi trả về giá trị ban đầu (đã kiểm tra: STANDALONE). Nếu API không chạy thì test SKIP với lý do BLOCKED, không PASS. Lần nhận phòng thứ hai dùng reservation ngày mai + nhận sớm vì Spec gap ở T018. **Final Verification (cả chín exact command, đều đã chạy):** `dotnet restore BookingSimulator.slnx` exit 0; `dotnet build BookingSimulator.slnx -c Debug --nologo` exit 0, 0 warning/0 error; `dotnet test BookingSimulator.slnx -c Debug --nologo` exit 0, 72 PASS/0 FAIL/2 SKIP (`[IN]` BLOCKED); `npm install` exit 0, 0 vulnerabilities; `npm run typecheck` exit 0; `npm run lint` exit 0, 0 error/2 warning (`use-resource.ts`, đã biết từ T014); `npm run test` 1/1 PASS; `npm run build` exit 0; `npm run test:e2e` exit 0, 2/2 PASS (API chạy nền bằng `dotnet run --launch-profile http` trên cổng 5220, đã dừng sau khi chạy). AC `[IN]` (HotelOps thật gửi/nhận): **BLOCKED**, chưa kiểm chứng. |
| T021 | DONE — chờ Human post-code review | F-01/02/03/11: `Room.Reserve` ghi holder (`CurrentBookingId`), `CanBeHeld`, `IsHeldBy`, `ReleaseReservation(bookingId)` chỉ khi đúng holder + không block; `CreateReservationHandler` chỉ giữ phòng khi checkIn = hôm nay (Asia/Ho_Chi_Minh) và phòng READY/không block/chưa giữ, từ chối ngày quá khứ; `CheckInHandler` nhận từ READY chưa giữ hoặc RESERVED của chính booking, `CHECK_IN_DATE_INVALID` khi ngoài [checkIn, checkOut), overlap; `CancelBookingHandler` giải phóng theo holder. Test cũ ghim hành vi lỗi (đặt ngày mai + nhận sớm) đã sửa theo SPEC 1.0.3; thêm test giữ phòng cùng ngày, holder khác, ngày sớm/muộn, ranh giới ngày VN, hủy trên phòng chưa READY/không phải holder/bị block, walk-in vào phòng holder khác. Next: T022 |
| T022 | DONE — chờ Human post-code review | F-04..09: inbound từ chối phòng `OCCUPIED` bằng `ROOM_STATE_CONFLICT` (không đổi status/holder/turnover/IsBlocked, cảnh báo `blocked`/`hasOpenIssue` ghi trong bản ghi REJECTED); RESERVED đang giữ + READY giữ nguyên hold, trạng thái chưa sẵn sàng/blocked thì áp dụng và gỡ hold (booking vẫn RESERVED); `STALE_EVENT` khi occurredAt (UTC) sớm hơn hẳn event RECEIVED cùng phòng + turnover, bằng nhau xử lý theo thứ tự đến, rework vẫn hợp lệ; đồng bộ `IsBlocked`; `schemaVersion` chỉ `"1.0"`; enum dạng số bị từ chối; reset bị chặn ở INTEGRATED (`RESET_NOT_ALLOWED`); `UnitOfWork` retry ≤ 3 (1205/3960/`DbUpdateConcurrencyException`, transaction + ChangeTracker mới mỗi lần, không retry trong commit) rồi `CONCURRENCY_CONFLICT`. Test SQL Server cô lập `Persistence/SqlServerIsolatedDbTests.cs` (DB `BookingSimulatorDB_Test_<guid>` tự tạo/xóa, đã xác nhận không còn sót): 6 reservation song song → đúng 1 booking/1 outbound; 6 check-out song song → turnover +1 đúng một lần, 1 event CHECK_OUT; 6 inbound trùng eventId song song → 1 event/1 receipt; reset giữ phòng HOTELOPS, phòng khác về seed; reset INTEGRATED bị từ chối, dữ liệu giữ nguyên — 5/5 PASS. Smoke API thật: số enum → 400, schemaVersion 2.0 → 400, thiếu key → 401 (key tạm qua env, [redacted]). Next: T023 |
| T023 | DONE — chờ Human post-code review | F-10: `RoomBoardQuery` đưa `CHECK_IN` khi reservation sớm nhất đến hạn (checkIn ≤ hôm nay < checkOut), phòng không block và READY chưa giữ hoặc RESERVED giữ cho chính booking; `BookingDetailDrawer` chỉ hiện "Nhận phòng" khi đến hạn. Thêm test board (RESERVED holder có CHECK_IN; phòng giữ bị block không có CHECK_IN). 2 lint warning `use-resource.ts` **không sửa**: không có cách loại bỏ mà chắc chắn giữ nguyên hành vi tải dữ liệu → Known Issue (lint exit 0, 0 error). Next: T024 |
| T024 | DONE — chờ Human Final Review | F-12: `web/e2e/room-turnover-loop.spec.ts` viết lại: READY → walk-in → OCCUPIED → trả phòng → DIRTY (turnover +1) → mô phỏng CLEANING/INSPECTION/READY (SIMULATED) → đặt phòng **hôm nay** → RESERVED (có CHECK_IN) → nhận phòng từ Room Board → OCCUPIED; không còn nhận phòng sớm. Backup `BookingSimulatorDB` (COPY_ONLY) trước khi chạy E2E. **Chín exact command (evidence `plans/reports/evidence-261206-0208-nine-commands.txt`):** restore exit 0; build exit 0, 0 warning; test exit 0, 104 PASS/0 FAIL/2 SKIP (`[IN]` BLOCKED); npm install exit 0; typecheck exit 0; lint exit 0 (0 error, 2 warning đã biết); test 1/1 PASS; build exit 0; test:e2e exit 0, 2/2 PASS trên API + SQL Server thật. Screenshot 3 màn: `plans/reports/screenshots-261206-0208/`. API/preview đã dừng. AC `[IN]`: BLOCKED. |
| T025 | DONE — post-code APPROVED | Migration `20261206021156_RoomStatusV2` (8 trạng thái, AVAILABLE → DIRTY, phòng mới DIRTY, giữ `IsBlocked`/turnover); `Persistence/RoomStatusMigrationTests.cs` chạy trên `BookingSimulatorDB_Test_<guid>` (migrate tới `AlignBookingEventsForInbound`, chèn AVAILABLE/READY/OCCUPIED, migrate lên mới nhất, kiểm tra ánh xạ, DB tự xóa). Diễn tập backup COPY_ONLY+CHECKSUM → VERIFYONLY → migrate → RESTORE WITH MOVE chứng minh rollback → cleanup: `plans/reports/evidence-261206-room-status-v2-migration-rehearsal.md`. `BookingSimulatorDB` không bị chạm. |
| T026 | DONE — post-code APPROVED | `RoomMoveHandler` 4 nhánh tình trạng phòng nguồn (INSPECTION_REQUIRED → INSPECTION, UNUSED_CONFIRMED → READY chỉ khi STANDALONE + không block, ngược lại INSPECTION, USED → DIRTY, MAINTENANCE_REQUIRED → MAINTENANCE + lý do bắt buộc); đích OCCUPIED, turnover nguồn +1, đích không đổi, đúng một event `ROOM_MOVE`; `OutboundEventFactory` schema `1.1`; contract room-move mở rộng. Test `RoomMoveBranchTests`. |
| T027 | DONE — post-code APPROVED | Guard MAINTENANCE: reservation → `ROOM_BLOCKED`, check-in/walk-in → `ROOM_NOT_READY`, không làm đích chuyển phòng; RESERVED → MAINTENANCE gỡ hold, booking vẫn RESERVED; OCCUPIED được bảo vệ; `RoomBoardQuery` trả `counts` (byStatus 8 trạng thái, vacantRooms, readyForGuest) trên toàn bộ phòng. Test `MaintenanceGuardTests` + test counts Room Board. Dùng lại error code sẵn có (HD-03.1). |
| T028 | DONE — post-code APPROVED | `SimulateRoomStatusHandler` bảng chuyển §5.5 + `maintenanceResolved` (MAINTENANCE → READY cần xác nhận và phòng không block), `SimulationController` field `MaintenanceResolved`; inbound chấp nhận `MAINTENANCE` (gỡ hold, đồng bộ block, OCCUPIED → `ROOM_STATE_CONFLICT`), schemaVersion `^1\.[01]$`. Test `Simulation/MaintenanceSimulationTests.cs`. `dotnet test BookingSimulator.slnx -c Debug --nologo` exit 0: **152 PASS / 0 FAIL / 2 SKIP** (2 SKIP là AC `[IN]` BLOCKED, không tính PASS). |
| T029 | DONE — post-code APPROVED | `web/src/lib/api-client.ts` (8 trạng thái, bỏ AVAILABLE, `SourceRoomCondition`, `RoomBoardCounts`, `RoomMoveInput`, `simulateRoomStatus(..., maintenanceResolved)`), `labels.ts` (MAINTENANCE, nhãn tình trạng nguồn, `todayIso` theo `Asia/Ho_Chi_Minh` — REQ-113), `RoomBoardPage.tsx` (chip đếm 8 trạng thái lọc được, phòng trống/sẵn sàng đón khách tách riêng — REQ-098), `BookingFormModal.tsx` (lọc phòng chọn được theo `selectable` — REQ-099), `SettingsPanel.tsx` (reset bị vô hiệu ở INTEGRATED kèm lý do `aria-describedby` — REQ-112). Test mới `labels.test.ts`, `BookingFormModal.test.ts`. |
| T030 | DONE — post-code APPROVED | `BookingDetailDrawer.tsx` (MovePanel: radio tình trạng nguồn mặc định INSPECTION_REQUIRED, xác nhận UNUSED_CONFIRMED, lý do ≤ 500 ký tự bắt buộc cho MAINTENANCE_REQUIRED, preview trạng thái nguồn/đích theo mode + block, chỉ đích hợp lệ `isMoveTarget`, lịch sử hiện tình trạng + lý do), `IntegrationDataPage.tsx` (`SIMULATION_TRANSITIONS` khớp §5.5, checkbox `maintenanceResolved` cho MAINTENANCE → READY). Test mới `BookingDetailDrawer.test.ts`, `IntegrationDataPage.test.ts`. E2E `web/e2e/room-turnover-loop.spec.ts` thêm bước 6 (chuyển phòng "Đã sử dụng": nguồn DIRTY turnover +2, đích OCCUPIED turnover giữ nguyên) — **đã viết, CHƯA chạy** (hoãn tới T031). Frontend: `npm run typecheck` exit 0; `npm run lint` exit 0, 0 error / 8 warning (6 mới `react(only-export-components)` do helper export từ file component để giữ file boundary; 2 `use-resource.ts` đã biết); `npm run test` 5 file / 27 test PASS; `npm run build` exit 0. Grep `AVAILABLE` trong `web/` (trừ node_modules/dist): không còn. **Gate T031**: chưa migrate `BookingSimulatorDB`, chờ Human approval. |
| T031 | DONE — post-code APPROVED | **A. Backup + migration** (`plans/reports/evidence-261206-0930-t031-backup-migration.md`): backup `BookingSimulatorDB_pre-RoomStatusV2_261206-0930.bak` COPY_ONLY + CHECKSUM, `RESTORE VERIFYONLY` hợp lệ; snapshot source+build `plans/reports/source-snapshot-261206-0930-pre-roomstatusv2.zip` (không commit); `dotnet tool run dotnet-ef database update` áp `RoomStatusV2` (09:30:19→09:30:23): AVAILABLE 3 → 0 (101, 203, 302 → DIRTY), DIRTY 4 → 7, tổng 10 phòng; Bookings 4 / BookingEvents 16 / RoomMoveHistories 2, `CurrentBookingId`/`IsBlocked`/`TurnoverNo` không đổi; 203 là DIRTY (không ghi đè MAINTENANCE). **B. Chín exact command** (`plans/reports/evidence-261206-0931-nine-commands.txt`): restore exit 0; build exit 0, 0 warning/0 error; test exit 0, **152 PASS / 0 FAIL / 2 SKIP** (`[IN]` BLOCKED, không tính PASS), không còn DB `BookingSimulatorDB_Test_*`; npm install exit 0, 0 vulnerability; typecheck exit 0; lint exit 0, 0 error / 8 warning (đã chấp nhận); test 5 file / 27 PASS; build exit 0; test:e2e exit 0, **2/2 PASS** trên API 5230 → DB cô lập `BookingSimulatorDB_Test_e2e5996ab5d972f` (đã xóa), không fallback `BookingSimulatorDB`. **C.** Screenshot 8 trạng thái, 4 nhánh Room Move (đều PASS, hai lượt), luồng Maintenance (RESERVED → MAINTENANCE nhả giữ, booking vẫn RESERVED — kiểm SQL; MAINTENANCE → READY cần `maintenanceResolved`): `plans/reports/screenshots-261206-t031/README.md`. `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` cập nhật theo source cuối. Snapshot `BookingSimulatorDB` sau E2E/screenshot trùng snapshot ngay sau migration. API/preview đã dừng. AC `[IN]`: BLOCKED. |
| T032 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | `BookingChannel` enum, `IRoomRateProvider` + `RoomRateProvider` (STD 500000 / SUP 750000 / DLX 1000000 từ cấu hình `RoomRates`, thiếu → `ROOM_RATE_NOT_CONFIGURED` 422), `BookingInputValidator` (điện thoại, email, giấy tờ, kênh/OTA, người lớn/trẻ em, giờ dự kiến, cọc; lỗi chỉ nêu trường + quy tắc, không echo giá trị), mã lỗi `GUEST_ID_REQUIRED` 400; build 0 warning/0 error |
| T033 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | `Booking` thêm 13 cột (`ApplyInformation`, `RecordGuestId`, `RecordGuestPhone`, `ActualCheckInAt`), `BookingConfiguration`, migration `20261206034011_BookingInformation` (backfill `AdultCount = GuestCount`, `ChildCount = 0`, cột còn lại NULL); `Persistence/BookingInformationMigrationTests.cs` diễn tập trên `BookingSimulatorDB_Test_<guid>` (backup COPY_ONLY + CHECKSUM + VERIFYONLY, số dòng không đổi, restore về schema trước); evidence `plans/reports/evidence-261206-1105-booking-info-rehearsal.md`; `BookingSimulatorDB` **không** bị chạm |
| T034 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | `CreateReservationHandler`/`WalkInHandler` (guestCount = adult + child, đơn giá/số đêm/tổng do backend tính, kiểm tra cọc, walk-in `DIRECT_WALK_IN` bắt buộc giấy tờ, `ActualCheckInAt = now`), `CheckInHandler` (thứ tự: trạng thái → phòng → ngày → giấy tờ `GUEST_ID_REQUIRED` → điện thoại; không ghi đè dữ liệu có sẵn; `IN_HOUSE` idempotent), `BookingQuery` (`Information`, chỉ `guestIdMasked` + `hasGuestId`), contracts + `BookingsController` (`CheckInRequest` body tùy chọn); tests mới `BookingInformationReservationTests`, `BookingInformationWalkInTests`, `BookingInformationCheckInTests`; chạm `Fakes/TestWorld.cs` (Rates, `GuestExtras`, `CheckInWithIdAsync`) và `SqlServerIsolatedDbTests` để theo chữ ký mới |
| T035 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | `UseCase/Rooms/RoomAvailabilityQuery.cs`, `GET /api/rooms/catalog` (chi nhánh/loại phòng/phòng từ bảng `Rooms`), `GET /api/rooms/availability` (`mode` RESERVATION theo REQ-099 | WALK_IN chỉ `READY`, không block, không giữ; lọc chi nhánh/loại/sức chứa/overlap; trả `nightlyRate`, `nights`, `expectedTotal`; walk-in tính đêm từ hôm nay), contracts, DI; `Rooms/RoomAvailabilityQueryTests.cs` 12 test PASS |
| T036 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | `Bookings/BookingInformationRegressionTests.cs` 11 test PASS: booking cũ vẫn nhận phòng (bổ sung giấy tờ + điện thoại)/Room Move/Check-out/Cancellation, không có giá trị bịa; Room Move không tính lại đơn giá; Cancellation giữ dữ liệu và cọc; payload 5 loại sự kiện đúng 13 trường, `schemaVersion` `1.1`, không chứa giấy tờ/điện thoại/email/tên khách; chi tiết chỉ trả giấy tờ đã che; `VALIDATION_ERROR` không echo giá trị; handler/query không nhận logger (kiểm tra bằng reflection) nên không thể ghi log dữ liệu khách; trùng phòng/ngày chỉ một thành công (song song thật ở `SqlServerIsolatedDbTests`). Assertion payload đặt trong file mới thay vì `OutboundDeliveryTests.cs`. Full suite `dotnet test BookingSimulator.slnx -c Debug --nologo`: 255 PASS / 0 FAIL / 2 SKIP (AC `[IN]` BLOCKED) |
| T037 | DONE — Migration Gate APPROVED (2026-12-06T11:47:00+07:00); migration đã áp ở T042 | Báo cáo `.sdd/reviews/migration-gate-booking-simulator-261206-1051.md` (13 cột, backfill, tác động 4 bảng bằng SELECT COUNT chỉ đọc: Rooms 10 / Bookings 5 / BookingEvents 32 / RoomMoveHistories 7, diễn tập T033, kế hoạch backup COPY_ONLY + CHECKSUM + VERIFYONLY, lệnh áp, rollback bằng restore, điều kiện dừng API). **Dừng chờ Human ghi APPROVED**; chưa backup, chưa áp migration, chưa khởi động API trên DB thật. T042 bị chặn đến khi gate APPROVED và T041 xong |
| T038 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | `booking-validation.ts`, `api-client.ts`, `labels.ts` (+ test): validation khớp backend, kiểu/endpoint mới, nhãn kênh và `formatVnd`. Vitest PASS |
| T039 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | `BookingFormModal.tsx` (Reservation/Walk-in dùng chung, bốn nhóm, tài chính mô phỏng từ availability của backend), `GuestIdDialog.tsx` (+ test). Chạm thêm `Modal.tsx` (size `xl`) ngoài danh sách file — cần Human xem |
| T040 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | `lib/check-in-flow.ts`, `use-check-in.tsx`, `RoomBoardPage.tsx`, `BookingDetailDrawer.tsx` (năm nhóm thông tin, "Chưa có thông tin", giấy tờ đã che); mọi đường nhận phòng dùng chung một luồng. Sửa lỗi tràn ngang 390px: `relative` cho khung `overflow-x-auto` ở `BookingsPage.tsx`, `IntegrationDataPage.tsx` |
| T041 | DONE — APPROVED (post-code T032–T041, 2026-12-06T11:45:21+07:00) | Vitest 8 file / 58 PASS; typecheck, lint (0 error), build exit 0; Playwright 8/8 PASS trên API 5230 → DB cô lập `BookingSimulatorDB_Test_*` (đã xóa). Evidence `plans/reports/evidence-261206-1120-t038-t041-frontend-e2e.md`. `BookingSimulatorDB` không bị chạm. AC `[IN]` BLOCKED |

| T042 | DONE — APPROVED (Human Final Review, 2026-12-06T12:46:00+07:00) | Trace 27/27 REQ-117..143 COVERED, 0 orphan, thêm `@ears` REQ-130/134/135/137/138/143 (chỉ comment; build 0 warning/0 error). Backup + migration thật: `BookingSimulatorDB` 3 → 4 migration, số dòng 10/5/32/7/0 không đổi, Bookings 12 → 25 cột, AdultCount = GuestCount và ChildCount = 0 cho 5/5, 11 cột còn lại NULL, giá trị nghiệp vụ cũ giống hệt baseline. Chín command EXIT = 0: backend 255 PASS / 0 FAIL / 2 SKIP, Vitest 58 PASS, E2E 8/8 PASS, lint 0 error / 14 warning. 18 screenshot 1440/390, không tràn popup, không cuộn ngang. Docs cập nhật. AC `[IN]` BLOCKED. Evidence: `plans/reports/evidence-261206-1153-t042-backup-migration.md`, `evidence-261206-1205-nine-commands.txt`, `screenshots-261206-t042/`, `.sdd/reviews/post-code-booking-simulator-261206-t042.md` |
| T043 | DONE — Human Checkpoint APPROVED (2026-12-06T16:30:00+07:00) | Baseline v3 tại `D:\FULearning\Booking-v3-baseline\` (ngoài repo): nguồn khớp repo 0 khác biệt, `MANIFEST.sha256` 370 tệp xác minh 0 mismatch, build + 255 test backend PASS (2 `[IN]` SKIP), frontend 58 test PASS, `dotnet publish` PASS, chạy thử publish trên DB tạm (DB đã xóa), `RESTORE.md`. Không ghi `BookingSimulatorDB`, không Git, không bí mật. Evidence: `plans/reports/baseline-v3-261206-1620.md` |
| T044–T050 | DONE — backend (Domain, Persistence, Room lifecycle, Room move, Guest Support, Integration, Interface) | Backend 318 PASS / 0 FAIL / 2 SKIP. Evidence: `plans/reports/evidence-261206-1455-t044-domain.md` … `t050-interface.md`. Chưa áp migration lên `BookingSimulatorDB` |
| T051 | DONE | Frontend nền. Evidence: `plans/reports/evidence-261206-1530-t051-frontend-base.md` |
| T052 | DONE | Room Board, Room Detail, Room Move, mô phỏng; Vitest 80 PASS, tsc/oxlint/build PASS. Evidence: `plans/reports/evidence-261206-1700-t052-room-board-detail-move-simulation.md` |
| T053 | DONE | Trang Booking Detail (`/bookings/:bookingCode`, tab Thông tin/Hỗ trợ/Lịch sử), Guest Support (tạo, danh sách, chuyển bước), trang chi tiết Integration (`/integration/:direction/:eventId`); bỏ drawer. Vitest 87 PASS, tsc/oxlint 0 error/build PASS. Kiểm tra trình duyệt dời sang T054. Evidence: `plans/reports/evidence-261206-1740-t053-booking-detail-support-integration.md` |
| T054 | DONE | E2E viết lại cho UI v4 (trang Booking Detail, hộp thoại căn giữa, vòng quay phòng gồm hỗ trợ khách, mô phỏng dọn, chuyển phòng "Đã sử dụng") trên API cổng 5230 + DB cô lập đã xóa sau chạy. Playwright 8 PASS, Vitest 87 PASS, tsc/oxlint 0 error; 16 ảnh chụp 1440/390 không cuộn ngang. Evidence: `plans/reports/evidence-261206-1520-t054-e2e-browser-verification.md` |
| T055 | DONE — Human Migration Gate APPROVED (tranc, 2026-12-06T18:00:00+07:00) | Báo cáo Migration Gate: `.sdd/reviews/migration-gate-booking-simulator-261206-1530.md`. Diễn tập migration + rollback trên bản restore backup thật, baseline v3 `checked=370 mismatches=0`, script `plans/reports/migration-v4-idempotent-261206.sql`. Sửa migration (bọc backfill bằng `EXEC`) để script idempotent chạy được. |
| T056 | DONE — chờ Human Final Review | Backup `BookingSimulatorDB-pre-v4-t056-261206-1746.bak` (SHA-256 `81720043…7F3E`, `VERIFYONLY` hợp lệ); migration `MultiDimensionalRoomStatus` đã áp (4 → 5 migration); số dòng 10/6/37/8/1/0 và checksum cột v3 không đổi; backfill đúng §5.8; `DBCC CHECKDB` sạch. Chín command exit 0: xUnit 318 PASS / 0 FAIL / 2 SKIP, Vitest 87 PASS, Playwright 8/8 PASS (DB cô lập), lint 0 error / 12 warning. Trace 50/109 REQ có literal (TRACE-T1). Docs Mục 0 cập nhật. v4 chạy bằng `npm run dev` (5220/5173). Evidence: `plans/reports/evidence-261206-t056-migration-and-verification.md`, `.sdd/reviews/trace-booking-simulator-261206-t056.md`, `.sdd/reviews/post-code-booking-simulator-261206-t056.md` |

### Execution Record — E-booking-simulator-T056-A1
- Execution mode: `direct` (canonical `Project Ownership: solo`, `Agent Execution: direct`); runtime identity/enforcement `UNVERIFIED`
- Selection: `T056`; classification `single-owned`; grant dựa trên Human Migration Gate T055 APPROVED (tranc — Project Owner, 2026-12-06T18:00:00+07:00)
- Checkpoint: Human Final Review (post-code) — `PENDING`; Agent không tự duyệt
- Integration state: migration áp lên `BookingSimulatorDB`; chín command exit 0; API 5220 và Vite 5173 đang chạy bằng `npm run dev` để Human kiểm tra. Không commit/push, không đụng HotelOps2, không gửi sự kiện tới HotelOps thật
- Retry count: 0
- Residual blocker: AC `[IN]` BLOCKED

### Known Issues (T056)

| ID | Mô tả | Quyết định / xử lý |
| :--- | :--- | :--- |
| KI-T056-01 | TRACE-T1: 59/109 REQ (144..252) không có tham chiếu literal trong mã; test không chứa literal REQ/AC | Chờ Human disposition; không refactor |
| KI-T056-02 | 12 lint warning `react-refresh/only-export-components` (0 error) | Chờ Human chấp nhận |
| KI-T056-03 | `InboundReceipts` 0 dòng nên bảo toàn inbound chưa chứng minh bằng dữ liệu | Giới hạn đã biết |
| KI-T056-04 | Script idempotent chỉ có bằng chứng diễn tập thủ công | Giới hạn đã biết; không mở task tự động hóa |
| KI-T056-05 | Booking đã trả phòng ở Standalone vẫn hiện nút chuyển bước Guest Support; yêu cầu hỗ trợ còn mở sau check-out/chuyển phòng không bị tự hủy | Chấp nhận theo thiết kế |
| KI-T056-06 | `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` Mục 1–11 còn mô tả v3 (có banner trỏ tới Mục 0) | Chờ Human quyết định có viết lại |
| KI-T056-07 | Chưa có commit; rollback mã dựa vào baseline v3 + backup DB | Ghi nhận |
| KI-T056-08 | AC `[IN]` và 2 test `Real_hotelops_*` BLOCKED/SKIP | BLOCKED |

### Known Issues (T042)

| ID | Mô tả | Quyết định / xử lý |
| :--- | :--- | :--- |
| KI-T042-01 | TRACE-T1: tên test không chứa literal `REQ-XXX`/`AC-XXX`, truy vết test ↔ REQ theo tên test và evidence | Ghi nhận, không refactor test; chờ Human disposition |
| KI-T042-02 | Diễn tập migration chưa chứng minh bảo toàn `InboundReceipts` bằng dữ liệu thật (0 dòng ở DB thật, migration không chạm bảng) | Giới hạn đã biết |
| KI-T042-03 | `npm run lint`: 14 warning `react-refresh/only-export-components` (0 error) | Human chấp nhận |
| KI-T042-04 | Ba ngoại lệ phạm vi UI (`Modal.tsx` size `xl`; `relative` ở `BookingsPage.tsx`, `IntegrationDataPage.tsx`) | Human phê duyệt |
| KI-T042-05 | `web/playwright.config.ts` đặt `workers: 1` vì các spec dùng chung một API/DB cô lập; không đổi test hay assertion | Đã xử lý |
| KI-T042-06 | DB test không chạy backfill của migration: booking cũ chèn bằng SQL thô phải tự điền `AdultCount`/`ChildCount` | Ghi nhận cho người viết test |
| KI-T042-07 | AC `[IN]` (AC-022, 023, 030–033) BLOCKED; 2 test `Real_hotelops_*` SKIP; tích hợp HotelOps thật chưa được chứng minh | BLOCKED |

### Known Issues (T031)

| ID | Mô tả | Quyết định / xử lý |
| :--- | :--- | :--- |
| KI-T031-01 | `npm run lint`: 8 warning (6 `react(only-export-components)` ở `BookingFormModal.tsx`, `IntegrationDataPage.tsx`, `BookingDetailDrawer.tsx`; 2 `use-resource.ts` có từ T014) | Human chấp nhận (quyết định T031 #2); không refactor chỉ để bỏ warning |
| KI-T031-02 | Không có build v1.0.3 để rollback ứng dụng (repository chưa có commit) | Giảm thiểu: snapshot source+build `source-snapshot-261206-0930-pre-roomstatusv2.zip` (86 MB, **không commit**). Rollback DB = dừng API, restore `.bak`, không khởi động lại API hiện tại trên DB đã restore |
| KI-T031-03 | Migration áp bằng `dotnet-ef database update` thay vì migrate lúc khởi động API như kế hoạch | Kết quả tương đương (cùng migration `RoomStatusV2`); ghi nhận để Human review |
| KI-T031-04 | Thông báo SKIP trong `web/e2e/room-turnover-loop.spec.ts` ghi cứng `http://localhost:5220`, kể cả khi API chạy cổng khác | Chỉ là nội dung thông báo; không sửa |
| KI-T031-05 | AC `[IN]` (HotelOps thật gửi/nhận) — 2 test SKIP | **BLOCKED**, chưa kiểm chứng; không tính PASS |
| KI-T031-07 | REQ-112 (reset vô hiệu ở INTEGRATED) chưa có test tự động | Human sẽ kiểm tra thủ công khi dùng website (quyết định post-code review) |
| KI-T031-06 | I-27: Nhận phòng (CHECK_IN) không có hộp xác nhận | Còn mở, ngoài phạm vi T025–T031 |
 T025-T031. Preserve completed T001-T024. Execute T025-T030 continuously using isolated test databases only. Approve backend tests within each task and defer E2E execution to T031. Before T031, stop at the mandatory database migration gate and report implementation results, isolated migration and restore evidence, backup plan, and rollback readiness. Do not modify BookingSimulatorDB until explicit human approval at that gate. Keep real HotelOps integration AC [IN] BLOCKED. No scope expansion, no HotelOps2 access, no commit, no push.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T09:06:48+07:00
- Follow-up: /add-execute --feature=booking-simulator --task=T025..T030
- Lịch sử: v1.1.0 APPROVED bởi tranc (Project Owner) lúc 2026-12-06T02:12:51+07:00 (follow-up `/add-execute --feature=booking-simulator --task=T021..T024`); v1.0.0 APPROVED lúc 2026-12-06T00:05:18+07:00. Các bản duyệt đó không áp dụng cho v2.0.0.
