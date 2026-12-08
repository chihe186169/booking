# TASKS — Booking Simulator

## v5.3.0 — Hoàn thiện sau nghiệm thu (2026-12-08)

- [x] T087 — REQ-206: thông báo kết quả không còn lặp chữ "phòng". `npm run test`.
- [x] T088 — REQ-208, AC-153: test chứng chỉ không tin cậy và chuyển hướng trên API chạy thật. `dotnet test BookingSimulator.slnx -c Release`.
- [x] T089 — REQ-210, AC-152: test input sai; tắt thông báo lỗi lộ tên kiểu nội bộ. `dotnet test BookingSimulator.slnx -c Release`.

Execution Record (2026-12-08, `solo`/`direct`):

- Yêu cầu của Human: "Hoàn thiện các vấn đề còn lại trong một lượt".
- File: `Program.cs`, `RoomsController.cs`, `RunningApiTests.cs`, `RoomBoardPage.tsx`, `RoomBoardPage.test.tsx`.
- Trước khi sửa: backend 38 pass, 2 fail (lộ tên kiểu); web 8 pass, 1 fail (lặp chữ). Sau khi sửa: backend 41 pass, web 9 pass, e2e 2 pass, typecheck, lint và build pass.
- Kiểm tra ngược: tạm cho phép chuyển hướng và nhận mọi chứng chỉ thì hai test REQ-208 fail; sau đó khôi phục `Program.cs`.
- Chờ post-code Human Final Review.

## v5.1.0 — Tình trạng phòng theo HotelOps

- [x] T085 — REQ-204, AC-149, AC-150: ánh xạ, nhãn, nhóm lọc và số đếm theo màn lễ tân HotelOps; test backend và web.
- [x] T086 — REQ-204, AC-151: nhãn thứ hai ghi chi tiết theo mã readiness của HotelOps.

## v5.0.0 — Bỏ trang Booking và database (2026-12-07)

Status: thực thi theo phạm vi Human quyết định; chờ post-code Human Final Review. Các phần từ "v4.0.0 (lịch sử)" trở xuống không còn là việc phải làm.

- [x] T080 — Backend chỉ còn đọc phòng và chuyển bốn thao tác sang HotelOps; gỡ EF Core, migration và controller cũ (REQ-203..209). `dotnet test BookingSimulator.slnx -c Release`.
- [x] T081 — Web chỉ còn Room Board với bốn nút (REQ-204..207, REQ-209). `npm run typecheck`, `lint`, `test`, `build`, `test:e2e`.
- [x] T082 — Script khởi động không còn tạo hay kết nối database Booking (AC-142).
- [x] T083 — Cập nhật đặc tả, Architecture Profile và tài liệu.
- [x] T084 — Human thử bốn thao tác trên HotelOps thật. Human xác nhận 2026-12-08: "Tôi đã nghiệm thu trực tiếp T084, cả sáu bước đều đạt và trạng thái hai web đồng bộ đúng."

Bằng chứng: `.sdd/reviews/post-code-booking-simulator-261207-remove-bookings-and-database.md`.

---

## v4.0.0 (lịch sử)

| Trường | Giá trị |
| :--- | :--- |
| Feature | `booking-simulator` |
| Version | `4.0.0` |
| Status | `DRAFT` — Nhóm 11 (T074..T079) thực thi theo phạm vi Human duyệt 2026-12-07 (SPEC 3.4.0 / PLAN 3.4.0): T074..T077 `[x]`; T078, T079 còn mở (xem bằng chứng ở Nhóm 11); Human cho phép thực thi đợt A không cần duyệt riêng (2026-12-06); T057 `[x]`, T058 `[x]` (Human nghiệm thu đợt A), T059 `[x]` code+test, T060 `[x]` (Human nghiệm thu đợt B 2026-12-07); T061 trở đi chưa triển khai |
| Nguồn | `PLAN.md` v3.2.0 `APPROVED` (delta §18, §18.10); `SPEC.md` v3.2.0 `APPROVED & LOCKED` (traceability: REQ-144..184 → PLAN §18 → T057..T071; T032..T042 giữ nguyên) |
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

---

## Nhóm 10 — Delta SPEC 3.1.0 / PLAN 3.1.0 (T057..T073; T043..T056 thuộc v4 đã rollback, không dùng lại)

Bốn đợt A→B→C→D; mỗi đợt dừng ở Human Checkpoint (Human kiểm tra trên localhost) trước khi sang đợt sau. Migration C và D: sinh trong repo, diễn tập trên DB cô lập, **không áp lên `BookingSimulatorDB` khi chưa có Human Approval**. Không đổi integration contract; không sửa HotelOps2; không commit/push.

### T057 — Đợt A — nhãn trạng thái và bỏ thông tin trùng (frontend)
- Intent reference: `REQ-160`..`REQ-163`; AC-092, AC-093
- Input and expected outcome: `DIRTY`→"Cần dọn dẹp"; radio `USED`/lịch sử Room Move→"Cần vệ sinh lại"; bỏ badge "Đón khách được"/"Chưa đón khách"; READY chỉ "Sẵn sàng" (+"Khóa"); soát và bỏ bộ đếm sẵn sàng đón khách nếu trùng số đếm theo trạng thái; không đổi enum, payload, backend
- Layer and file boundary: `web/src/lib/labels.ts`, `web/src/lib/labels.test.ts`, `web/src/pages/RoomBoardPage.tsx`, `web/src/components/BookingDetailDrawer.tsx`, `web/src/components/StatusBadge.tsx`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: N/A (Human checkpoint ở T058)
- High-risk review route: N/A
- Post-code review: N/A
- Execution readiness: single-owned; direct
- blockedBy: —
- Estimated effort: 2h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` (tại `D:\FULearning\Booking\web`)
- Scope category: UI contract (nhãn)
- Shared contract and sync-back: PLAN §18.1; ghi kết quả soát bộ đếm vào Progress Log

### T058 — Đợt A — E2E hồi quy nhãn và Human Checkpoint A
- Intent reference: `REQ-160`..`REQ-163`; AC-092, AC-093
- Input and expected outcome: Cập nhật assert nhãn trong E2E, chạy E2E trên DB cô lập; khởi động app tại `localhost:5173` cho Human kiểm tra; dừng chờ Human duyệt
- Layer and file boundary: `web/e2e/room-turnover-loop.spec.ts`, `web/e2e/booking-information.spec.ts` (chỉ assert nhãn)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required — Human nghiệm thu AC-092, AC-093 trên trình duyệt
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T057
- Estimated effort: 1h
- Profile binding and exact verification command: `npm run test:e2e` (tại `D:\FULearning\Booking\web`)
- Scope category: UI contract
- Shared contract and sync-back: Human Checkpoint A

### T059 — Đợt B — bốn tình trạng phòng nguồn, trang chi tiết booking, thanh bên thu gọn (frontend)
- Intent reference: `REQ-166`, `REQ-167`, `REQ-182`..`REQ-184`; AC-094, AC-095, AC-118..AC-120
- Input and expected outcome (SPEC 3.2.0): bốn radio tình trạng phòng nguồn (mặc định "Khách đã sử dụng phòng"); "Khách thấy phòng không sạch" lưu `reason` = `<lý do>[: <ghi chú>]` ≤ 500 ký tự; "Phòng cần bảo trì" cần ghi chú riêng; chi tiết booking là trang `/bookings/:bookingCode` hai cột; thanh bên thu gọn được; backend không đổi
- Layer and file boundary: `web/src/components/BookingDetailDrawer.tsx`, `web/src/components/BookingDetailDrawer.test.ts`, `web/src/components/AppLayout.tsx`, `web/src/pages/BookingDetailPage.tsx`, `web/src/pages/BookingsPage.tsx`, `web/src/pages/RoomBoardPage.tsx`, `web/src/App.tsx`, `web/src/lib/labels.ts`, `web/e2e/room-turnover-loop.spec.ts`, `web/e2e/booking-information.spec.ts`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required — Human nghiệm thu AC-094, AC-095, AC-118..AC-120
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T058 (Human duyệt đợt A)
- Estimated effort: 3h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` (tại `D:\FULearning\Booking\web`); `npm run test:e2e` (tại `D:\FULearning\Booking\web`); `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: UI contract
- Shared contract and sync-back: Human Checkpoint B

### T060 — Đợt B — Human Checkpoint B
- Intent reference: `REQ-166`, `REQ-167`, `REQ-182`..`REQ-184`; AC-094, AC-095, AC-118..AC-120
- Input and expected outcome: Khởi động app tại `localhost:5173` cho Human kiểm tra; dừng chờ duyệt
- Layer and file boundary: —
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required — Human nghiệm thu đợt B
- High-risk review route: N/A
- Post-code review: N/A
- Execution readiness: single-owned; direct
- blockedBy: T059
- Estimated effort: 0.5h
- Profile binding and exact verification command: —
- Scope category: UI contract
- Shared contract and sync-back: Human Checkpoint B

### T061 — Đợt C1 — Domain `HousekeepingStep`, rà soát đường đổi `Room.Status`, cấu hình EF, migration (chưa áp)
- Intent reference: `REQ-144`..`REQ-148`; AC-102, AC-103, AC-107
- Input and expected outcome: Enum + trường nullable; phương thức Room cho mọi đường vào/ra `MAINTENANCE`; `ResetFrom` đặt null; cấu hình EF; sinh migration, không áp
- Layer and file boundary: `Domain/Enums/HousekeepingStep.cs`, `Domain/Entities/Room.cs`, `Infra/Persistence/Configurations/RoomConfiguration.cs`, `Infra/Persistence/Migrations/`, `Infra/Persistence/SimulationResetStore.cs`, `tests/BookingSimulator.Api.Tests/Rooms/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T060 (Human duyệt đợt B)
- Estimated effort: 4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: persistence schema (1 cột nullable), room state transition
- Shared contract and sync-back: PLAN §18.3; SPEC §5.8

### T062 — Đợt C2 — handler mô phỏng bước vệ sinh, hoàn thành bảo trì, Room Move, inbound
- Intent reference: `REQ-146`, `REQ-147`, `REQ-149`..`REQ-159`; AC-096..AC-106
- Input and expected outcome: `SimulateHousekeepingStepHandler`, `CompleteMaintenanceHandler` mới; thu hẹp `SimulateRoomStatusHandler` từ `MAINTENANCE`; `RoomMoveHandler` `MAINTENANCE_REQUIRED`→step `DIRTY`; `ApplyInboundRoomStatusHandler` áp bảng §5.9 (giữ step khi `MAINTENANCE` lặp lại); không đổi contract
- Layer and file boundary: `UseCase/Simulation/`, `UseCase/Bookings/RoomMoveHandler.cs`, `UseCase/Integration/ApplyInboundRoomStatusHandler.cs`, `tests/BookingSimulator.Api.Tests/Simulation/`, `tests/BookingSimulator.Api.Tests/Integration/`, `tests/BookingSimulator.Api.Tests/Bookings/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T061
- Estimated effort: 4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: room state transition, business state
- Shared contract and sync-back: PLAN §18.3; integration contract không đổi

### T063 — Đợt C3 — API, DTO, Room Board query
- Intent reference: `REQ-144`, `REQ-149`, `REQ-152`, `REQ-156`, `REQ-164`; AC-101
- Input and expected outcome: `POST /api/simulation/housekeeping-step`, `POST /api/simulation/complete-maintenance`; `housekeepingStep` trong response phòng
- Layer and file boundary: `Interface/Controllers/SimulationController.cs`, `Interface/Contracts/`, `UseCase/Rooms/RoomBoardQuery.cs`, `tests/BookingSimulator.Api.Tests/Rooms/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T062
- Estimated effort: 3h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: public API contract (thêm field/endpoint)
- Shared contract and sync-back: T064 frontend đồng bộ contract

### T064 — Đợt C4 — frontend popup hoàn thành bảo trì, điều khiển mô phỏng vệ sinh, dòng phụ
- Intent reference: `REQ-164`, `REQ-165`; AC-096..AC-101, AC-108
- Input and expected outcome: Thay ô tick `maintenanceResolved` bằng popup hai radio không chọn sẵn; điều khiển mô phỏng bước vệ sinh cho phòng `MAINTENANCE`; dòng phụ trên Room Board; giữ mọi thao tác mô phỏng v3; gọi API mới
- Layer and file boundary: `web/src/lib/labels.ts`, `web/src/lib/api-client.ts`, `web/src/pages/RoomBoardPage.tsx`, `web/src/pages/IntegrationDataPage.tsx`, `web/src/pages/IntegrationDataPage.test.ts`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T063
- Estimated effort: 4h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` (tại `D:\FULearning\Booking\web`)
- Scope category: UI contract
- Shared contract and sync-back: PLAN §18.3

### T065 — Đợt C5 — diễn tập migration trên DB cô lập và E2E kịch bản A/B/C/D (Human Migration Gate)
- Intent reference: `REQ-144`..`REQ-165`; AC-096..AC-108
- Input and expected outcome: Backup `COPY_ONLY`+`CHECKSUM`+`RESTORE VERIFYONLY`; khôi phục DB cô lập, áp migration, so sánh trước/sau; E2E `web/e2e/housekeeping-maintenance.spec.ts` chạy kịch bản A, B, C, D, kiểm tra không đạt; **dừng, trình evidence, chờ Human duyệt áp lên `BookingSimulatorDB`**
- Layer and file boundary: `web/e2e/housekeeping-maintenance.spec.ts`, `tests/BookingSimulator.Api.Tests/Persistence/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required — Human Migration Gate
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T064
- Estimated effort: 4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`); `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` (tại `D:\FULearning\Booking\web`); `npm run test:e2e` (tại `D:\FULearning\Booking\web`)
- Scope category: persistence schema, business-data migration
- Shared contract and sync-back: Human Migration Gate C

### T066 — Đợt C6 — áp migration thật sau Gate, Human Checkpoint C
- Intent reference: `REQ-144`..`REQ-165`; AC-096..AC-108
- Input and expected outcome: Chỉ chạy khi Human duyệt T065: backup mới, áp migration lên `BookingSimulatorDB`, kiểm chứng, khởi động app cho Human kiểm tra
- Layer and file boundary: — (vận hành; không sửa source)
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required — Human nghiệm thu AC-096..AC-108
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T065 APPROVED
- Estimated effort: 2h
- Profile binding and exact verification command: chín command của profile + `dotnet-ef database update`
- Scope category: business-data migration trên DB thật
- Shared contract and sync-back: Human Checkpoint C; rollback bằng restore backup

### T067 — Đợt D1 — Domain/Infra `GuestRequest`, reset, migration (chưa áp)
- Intent reference: `REQ-168`, `REQ-174`, `REQ-175`, `REQ-179`; AC-115, AC-116
- Input and expected outcome: Entity, enum, repository, EF config, DbSet, migration bảng mới (chưa áp); Reset xóa `GuestRequest` và preview có số bản ghi
- Layer and file boundary: `Domain/Entities/GuestRequest.cs`, `Domain/Enums/GuestRequestType.cs`, `Domain/Enums/GuestRequestStatus.cs`, `UseCase/Ports/`, `Infra/Persistence/`, `UseCase/Simulation/ResetSimulationHandler.cs`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T066 (Human duyệt đợt C)
- Estimated effort: 4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: persistence schema (1 bảng), business state
- Shared contract and sync-back: PLAN §18.4; SPEC §5.8

### T068 — Đợt D2 — use case và API yêu cầu hỗ trợ
- Intent reference: `REQ-169`..`REQ-177`, `REQ-180`, `REQ-181`; AC-109..AC-114, AC-117
- Input and expected outcome: Create/UpdateStatus/Query handler; sáu route nội bộ theo PLAN §18.4; mã lỗi `GUEST_REQUEST_NOT_FOUND`, `GUEST_REQUEST_STATE_INVALID`; chỉ ghi ở `STANDALONE`; không đổi `Room`/`Booking`, không `BookingEvent`
- Layer and file boundary: `UseCase/GuestRequests/`, `Interface/Controllers/GuestRequestsController.cs`, `Interface/Contracts/GuestRequestContracts.cs`, `Shared/Errors/`, `tests/BookingSimulator.Api.Tests/GuestRequests/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T067
- Estimated effort: 4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`)
- Scope category: public API contract, business state
- Shared contract and sync-back: PLAN §18.4

### T069 — Đợt D3 — frontend yêu cầu hỗ trợ (drawer và Modal "Lịch sử yêu cầu")
- Intent reference: `REQ-177`, `REQ-178`; AC-109..AC-115
- Input and expected outcome: `GuestRequestPanel` trong `BookingDetailDrawer`; nút "Lịch sử yêu cầu" trên `RoomTile` mở `Modal` chỉ đọc; không sidebar/route mới
- Layer and file boundary: `web/src/components/GuestRequestPanel.tsx`, `web/src/components/GuestRequestHistoryModal.tsx`, `web/src/components/BookingDetailDrawer.tsx`, `web/src/pages/RoomBoardPage.tsx`, `web/src/lib/api-client.ts`, `web/src/lib/labels.ts`, `web/src/components/SettingsPanel.tsx`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required (post-code review)
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T068
- Estimated effort: 4h
- Profile binding and exact verification command: `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` (tại `D:\FULearning\Booking\web`)
- Scope category: UI contract
- Shared contract and sync-back: PLAN §18.0, §18.4

### T070 — Đợt D4 — diễn tập migration DB cô lập và E2E yêu cầu hỗ trợ (Human Migration Gate)
- Intent reference: `REQ-168`..`REQ-181`; AC-109..AC-117
- Input and expected outcome: Backup + khôi phục DB cô lập + áp migration; E2E `web/e2e/guest-requests.spec.ts` (tạo, xử lý, chuyển phòng rồi xem theo booking và phòng, Reset); dừng chờ Human duyệt áp DB thật
- Layer and file boundary: `web/e2e/guest-requests.spec.ts`, `tests/BookingSimulator.Api.Tests/Persistence/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required — Human Migration Gate
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T069
- Estimated effort: 4h
- Profile binding and exact verification command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo` (tại `D:\FULearning\Booking`); `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` (tại `D:\FULearning\Booking\web`); `npm run test:e2e` (tại `D:\FULearning\Booking\web`)
- Scope category: persistence schema, business-data migration
- Shared contract and sync-back: Human Migration Gate D

### T071 — Đợt D5 — áp migration thật, chín command, trace, tài liệu, post-code review, Human Checkpoint D
- Intent reference: `REQ-144`..`REQ-181`; AC-092..AC-117
- Input and expected outcome: Chỉ chạy khi Human duyệt T070; chín command của profile; `/sdd-trace` REQ-144..181; cập nhật `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; BL-01, BL-02 ghi `BLOCKED`
- Layer and file boundary: `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`, `.sdd/README.md`, `.sdd/reviews/`
- Owner and dependencies: Agent (direct)
- Sizing signal: within-guideline
- Human checkpoint: required — Human nghiệm thu AC-109..AC-116
- High-risk review route: N/A
- Post-code review: required
- Execution readiness: single-owned; direct
- blockedBy: T070 APPROVED
- Estimated effort: 3h
- Profile binding and exact verification command: chín command của profile
- Scope category: business-data migration, documentation
- Shared contract and sync-back: `/sdd-trace`, `/sdd-sync`

## Nhóm 11 — Tích hợp HotelOps (SPEC 3.5.0 / PLAN §19)

Owner: Agent (direct). Phạm vi file theo PLAN §19. Command: `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo`; tại `web/`: `npm run typecheck`, `lint`, `test`, `build`, `test:e2e` (DB cô lập). Sync-back: `/sdd-trace`, `/sdd-sync`. Post-code review: required. `[x]` chỉ khi có kết quả chạy.

| Task | Nội dung | REQ / AC | Phụ thuộc | Checkpoint | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| T074 | Đồng bộ Master Data, trạng thái theo ID; polling; xác thực và ca lễ tân | REQ-185..188, 194 / AC-121, 122 | — | — | `[x]` E1, E2, E5 |
| T075 | Giữ phòng, hủy, check-in, walk-in, check-out, chuyển phòng; nhật ký thao tác | REQ-189..192, 195, 196, 199 / AC-123..127, 129, 134 | T074 | — | `[x]` E1, E2, E7 (AC-125, 126, 134 chỉ bằng gateway giả) |
| T076 | API và giao diện Integration Data, giá mô phỏng | REQ-193, 197 / AC-130, 131 | T075 | — | `[x]` E1, E2, E3 |
| T077 | Migration additive, guard khởi động, backup và diễn tập trên bản sao | REQ-198 / AC-132 | T075 | Human Migration Gate | `[x]` E4, E8; Human duyệt có điều kiện 2026-12-07 |
| T078 | Kiểm thử hai chiều trên DB cô lập và regression Standalone | AC-121..129, 133 | T076, T077 | — | `[ ]` đã chạy E1, E2, E5, E7; AC-133 (yêu cầu hỗ trợ khách) `BLOCKED` |
| T079 | Áp migration thật, kết nối HotelOps dev | — | T078 | Human cho phép (migration và ghi dữ liệu) | `[x]` E8, E10, E11 |
| T080 | Mặc định `INTEGRATED` khi đã cấu hình, thông báo đúng kết quả, bỏ màn hình Integration Data, tên chi nhánh/tầng/loại phòng đã đồng bộ, script nhập tài khoản | REQ-075..080, 193, 200, 201 / AC-135..137 | T076 | — | `[x]` E9 (AC-135, 136 chỉ bằng test; chưa chạy với HotelOps dev) |
| T081 | HotelOps: xác thực API Key, API `/api/v2/pms`, ghi nguồn PMS | REQ-202 / AC-139, AC-140 | T080 | — | `[x]` E10 |
| T082 | Simulator: dùng API Key, bỏ tài khoản và ca; script cấu hình một lần | REQ-063, 187..189, 200, 202 / AC-124, AC-135 | T081 | — | `[x]` E10 |
| T083 | Kiểm thử cặp database cô lập và bật trên máy dev | AC-138..AC-141 | T082 | — | `[x]` E10 |

Bằng chứng (2026-12-07):

- **E1 — hai chiều thật**, Simulator ↔ bản sao HotelOps cô lập: đạt đồng bộ 96 phòng theo ID (giữ 10 phòng cũ), giữ/hủy/check-in/walk-in/check-out/chuyển phòng, gửi lặp không tạo trùng, đổi trạng thái trực tiếp trên HotelOps, thiếu ca lễ tân, HotelOps tắt rồi bật lại, chặn trả phòng của lần ở đã kết thúc; không có mật khẩu/token trong response, log, database, diff. Đợt này chưa kiểm dọn phòng, nghiệm thu, bảo trì (bổ sung ở E5); yêu cầu hỗ trợ khách `BLOCKED` (AC-133).
- **E2 — regression:** `dotnet test` 260 đạt, 0 lỗi, 1 skip; typecheck, lint (còn warning), Vitest 61/61, build đạt; Playwright `STANDALONE` 13/13 trên DB cô lập; `HotelOps.Compact.Tests` 372 đạt, 0 lỗi, 116 skip (cần DB riêng, không tính đạt).
- **E3 — giao diện `INTEGRATED`:** Agent mở Integration Data và Room Board trên trình duyệt, 0 lỗi console; chưa có Human nghiệm thu, chưa có test tự động riêng cho panel kết nối.
- **E4 — diễn tập migration:** backup database thật, áp `HotelOpsIntegration` trên bản sao, checksum dữ liệu không đổi; database thật vẫn 4 migration.
- **E5 — dọn phòng, nghiệm thu, bảo trì** trên bản sao cô lập: dọn → nghiệm thu không đạt → làm lại → đạt (`DIRTY` → `CLEANING` → `INSPECTION` → `DIRTY` → `READY`); báo hỏng an toàn → sửa → nghiệm thu không đạt → sửa lại → đạt: Simulator giữ `MAINTENANCE`, từ chối walk-in (409 `ROOM_BLOCKED`), chỉ về `READY` khi Operations Manager mở khóa. Cập nhật qua polling không bấm đồng bộ: 3,1 s và 5,2 s. Sửa lỗi phát hiện khi kiểm: gateway đăng nhập lại mỗi lần thử lại gây 429; sau sửa `dotnet test` 261 đạt, 0 lỗi, 1 skip.
- **E6 — giao diện HotelOps** (`VITE_PMS_INTEGRATED=true`, mặc định tắt): ẩn giữ, hủy giữ, check-in, check-out, chuyển phòng; backend HotelOps không đổi. Test trình duyệt với API giả đạt; typecheck đạt. `compact-reception-rooms.mjs` lỗi sẵn từ trước (lỗi y hệt trên HEAD sạch).
- **E7 — đóng booking đã trả trên HotelOps, giờ UTC+7, regression:** `dotnet build` 0 warning; `dotnet test` 266 đạt, 0 lỗi, 1 skip; typecheck đạt, lint chỉ còn warning, Vitest 62/62, build đạt; Playwright `STANDALONE` 13/13 trên DB cô lập (đã xóa DB sau khi chạy).
- **E8 — migration thật:** diễn tập lại trên bản sao (áp → `Down` → áp: dữ liệu không đổi, schema sau `Down` trùng schema cũ). `BookingSimulatorDB`: backup COPY_ONLY/CHECKSUM `BookingSimulatorDB-pre-hotelops-20261207-172356.bak`, `RESTORE VERIFYONLY` đạt; áp `HotelOpsIntegration`; số dòng và SHA-256 của 6 bảng cũ không đổi; CHECKDB, CHECKCONSTRAINTS sạch. Booking chạy `STANDALONE` sau migration.
- **E9 — theo REVISE nghiệm thu (SPEC 3.5.0):** `dotnet build` 0 warning; `dotnet test` 271 đạt, 0 lỗi, 1 skip; typecheck đạt, lint chỉ còn warning, Vitest 69/69, build đạt; Playwright `STANDALONE` 13/13 trên DB cô lập. Đã backup `BookingSimulatorDB-pre-catalog-sync-20261207-175257.bak` (đã kiểm tra) trước lần đồng bộ danh mục đầu tiên. Chưa đồng bộ danh mục dev vì chưa có tài khoản.

**E10 (2026-12-07, SPEC 4.0.0).** Lệnh T081: `dotnet test HotelOps.slnx` — 381 đạt, 116 bỏ qua (cần database riêng), 0 lỗi. Lệnh T082: `dotnet test BookingSimulator.slnx` — 273 đạt, 1 bỏ qua; `npm run typecheck`, `lint` (chỉ cảnh báo có sẵn), `test` (69 đạt), `build`, `test:e2e` (13/13, database test cô lập). T083 trên bản sao: 2 chi nhánh 96 phòng; tắt mọi ca, thu hồi mọi phiên vẫn đặt/hủy/nhận/chuyển/trả/walk-in khớp; khóa sai bị 401, khóa đúng không gọi được API khác; mất kết nối trả 502 và tự phục hồi; dọn, nghiệm thu, bảo trì tự đồng bộ. Fixture trên bản sao có chỉnh bằng SQL (tạm tắt trigger ca và phạm vi tầng rồi bật lại, dời ca một nhân viên buồng phòng, đóng một phiếu sửa tạo nhầm). Máy dev: backup `BookingSimulatorDB`, chạy script cấu hình, `INTEGRATED`, 96/96 phòng ánh xạ; số phòng, sự kiện, audit và tài khoản của HotelOps dev không đổi.

**E11 (2026-12-07, Human cho phép ghi HotelOps dev).** Backup và `RESTORE VERIFYONLY` cả hai database; chạy `scripts/start-integrated.ps1 -Restart`. Chi nhánh Bùi Viện: walk-in 806, chuyển 806 sang 805, trả 805 từ web Simulator; sau mỗi bước web Simulator, web HotelOps (Human tự đăng nhập lễ tân) và hai database khớp, web HotelOps tự cập nhật không tải lại. Năm bản ghi audit PMS không có người thực hiện; `room_events` không đổi. Hai phòng giữ trạng thái chờ dọn để nghiệm thu vệ sinh.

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
     → T057 → T058[CP-A] → T059 → T060[CP-B]                               (SPEC 3.1.0, A, B)
     → T061 → T062 → T063 → T064 → T065[Gate C] → T066[CP-C]                (đợt C)
     → T067 → T068 → T069 → T070[Gate D] → T071[CP-D]                       (đợt D)
```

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
| 12 | Patch SPEC 3.0.1 (HD-06) bổ sung điện thoại khi nhận phòng nằm ngoài bản 3.0.0 đã lock | Ghi rõ HD-06; Human xác nhận khi duyệt TASKS này |

## Change Impact Record

- Changed intent, requirement, architecture, or task assumption: thêm Nhóm 10 (T057..T071) thực thi PLAN v3.1.0 §18 cho SPEC v3.1.0, bốn đợt A/B/C/D, mỗi đợt có Human Checkpoint; Nhóm 1..9 giữ nguyên.
- Feature Lock boundary affected: locked scope SPEC v3.1.0 §12; BL-01, BL-02 `BLOCKED`.
- Material state-change classification: persistence schema (T061, T067), business-data migration (T066, T071 sau Gate T065, T070), room state transition, public API contract, UI contract.
- Downstream artifacts invalidated: code/test theo PLAN §18; E2E; `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`.
- Required trace, test, and sync actions: exact command theo từng task; `/sdd-trace` REQ-144..181 ở T071; `/sdd-sync` sau mỗi đợt.
- Review follow-up: Human cho phép `/add-execute` đợt A (T057..T058) liên tục sau khi PLAN APPROVED; mỗi Human Checkpoint và Gate vẫn bắt buộc.

## AI Agent Recommendation

- **Status:** PENDING HUMAN REVIEW (Human cho phép thực thi đợt A không cần duyệt TASKS riêng; không áp dụng cho đợt B..D)
- **Scope:** `TASKS.md` v3.1.0 — Nhóm 10 (T057..T071).
- **Recommendation:** Phê duyệt T057..T071; thực thi đợt A ngay, dừng ở T058 chờ Human.
- **Evidence:** SPEC v3.1.0 APPROVED & LOCKED; PLAN v3.1.0 APPROVED; boundary lấy từ PLAN §18.
- **Risks and assumptions:** migration C/D chỉ áp sau Gate; T058 chạy E2E trên DB cô lập.
- **Alternatives considered:** gộp C thành một task — không chọn, vượt sizing ~4h.
- **Required human decision:** Duyệt TASKS v3.1.0 trước khi bắt đầu đợt B.

## Human Final Review

- Status: PENDING
- Decision: —
- Reviewer: —
- Reviewed at: —
- Follow-up: —
- Ghi chú: 2026-12-06 Human (tranc) cho phép `/add-execute` đợt A (T057..T058) mà không cần dừng duyệt TASKS riêng; duyệt chính thức cho đợt B..D vẫn cần trước khi bắt đầu.

## Current Handoff State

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


## Execution Record — E-booking-simulator-T059-A1 (2026-12-06)

- Mode: `solo` / `direct`; Human nghiệm thu đợt A (T058 `[x]`, AC-092, AC-093) và cho phép chạy T059 liên tục; Runtime enforcement: UNVERIFIED.
- Changed boundary: `web/src/components/BookingDetailDrawer.tsx` (checkbox "Khách cảm thấy phòng không sạch" tự chọn `USED`, vẫn đổi được; `composeMoveReason` tạo `<lý do>` hoặc `<lý do>: <ghi chú>`; `moveFormError` kiểm tra tổng ≤ 500 và `MAINTENANCE_REQUIRED` vẫn cần ghi chú riêng), `web/src/components/BookingDetailDrawer.test.ts`, `web/e2e/room-turnover-loop.spec.ts`. Không đổi API, DB, backend, logic Room Move v3.
- Kết quả: `npm run typecheck` PASS; `lint` PASS (0 error); `npm run test` PASS 61/61; `build` PASS; `npm run test:e2e` PASS 8/8 trên API 5230 + DB cô lập (đã DROP, API 5230 đã dừng; `BookingSimulatorDB` không bị chạm). Backend test không chạy (backend không đổi).
- Trạng thái: T059 `[x]`; T060 (Human Checkpoint B: nghiệm thu AC-094, AC-095 tại http://127.0.0.1:5173) `[/]` PENDING. Đợt C chưa bắt đầu.

## Execution Record — E-booking-simulator-T057-A1 (2026-12-06)

- Mode: `solo` / `direct`; selection: T057; Human cho phép chạy liên tục (không duyệt TASKS riêng). Runtime enforcement: UNVERIFIED.
- Changed boundary: `web/src/lib/labels.ts` (DIRTY→"Cần dọn dẹp", USED→"Cần vệ sinh lại"), `web/src/pages/RoomBoardPage.tsx` (bỏ badge "Đón khách được"/"Chưa đón khách", bỏ bộ đếm "Sẵn sàng đón khách" vì trùng số đếm READY; giữ "Phòng trống", giữ badge "Khóa"; sửa câu "Bẩn"), `web/src/components/BookingDetailDrawer.tsx` (câu "Bẩn"), `web/e2e/room-turnover-loop.spec.ts` (assert nhãn mới). Backend, `RoomBoardQuery.cs`, `isReadyForGuest`/`readyForGuest` trong API giữ nguyên.
- Kết quả lệnh (`web/`): `npm run typecheck` PASS; `npm run lint` PASS (0 error, chỉ warning có sẵn); `npm run build` PASS; `npm run test` **FAIL** (8/8 file, lỗi hạ tầng Vitest 5.1.2: `Cannot read properties of undefined (reading 'config')` với pool mặc định, kể cả test rỗng và khi chưa có thay đổi; dependency đã khôi phục bằng `npm ci` theo lockfile); chẩn đoán `npx vitest run --pool=vmThreads` 58/58 PASS (không phải exact command, không tính PASS cho `npm run test`); `npm run test:e2e` **chưa chạy** (SKIPPED, thuộc T058).
- Residual blocker: pool mặc định của Vitest lỗi trên môi trường này (Node 24.18.0, Windows); cần Human chọn xử lý (ví dụ đặt `test.pool: 'vmThreads'` trong `web/vite.config.ts` — thay đổi config chưa được duyệt).
- Vận hành: đã dừng dev server cũ (PID 2212, 25084) và backend cũ (PID 22272) của Booking Simulator, chạy `npm run dev` tại gốc; frontend 5173 và backend 5220 hoạt động. Không đổi DB, không sửa HotelOps2, không commit/push.
- Trạng thái: T057 `[/]` — code xong, chờ `npm run test` khắc phục và Human nghiệm thu AC-092, AC-093 (T058).

### Cập nhật A1 (19:40)
- Cấu hình: thêm `test.pool: 'vmThreads'` vào `web/vite.config.ts` (Human duyệt; không đổi Node/dependency). `npm run test` (lệnh chuẩn) PASS 8 file / 58 test.
- E2E: `npm run test:e2e` PASS 8/8 trên API cổng 5230 + DB cô lập mới `BookingSimulatorDB_Test_e2e<hhmmss>` (preview 4173 proxy 5230, `E2E_ISOLATED_DB` đặt); không dùng `BookingSimulatorDB`. Sau chạy: dừng API 5230, preview 4173 tự đóng, DB cô lập đã DROP.
- Toàn bộ lệnh T057 (typecheck, lint, test, build) PASS; E2E PASS. T057 `[x]`.
- T058: phần tự động `[x]`; Human Checkpoint A (nghiệm thu AC-092, AC-093 trên http://127.0.0.1:5173) **PENDING** — T058 giữ `[/]` đến khi Human duyệt. Đợt B chưa bắt đầu.

## Execution Record — rollback v4 → v3 (2026-12-06)

- Phạm vi hiện hành: **T001–T042** (SPEC 3.0.1 `APPROVED & LOCKED`, PLAN 3.0.0, TASKS 3.0.0). Nội dung các phiên bản trên không bị viết lại; được khôi phục byte-exact từ `history/`.
- T043–T056 thuộc đợt triển khai **v4 (SPEC 4.0.1 / PLAN 4.0.1 / TASKS 4.0.0) đã rollback**: đã triển khai kỹ thuật, chưa đạt Human Final Review, không phải chức năng đang hoạt động. Hồ sơ lưu tại `.sdd/features/booking-simulator/archive-v4-rolled-back/`, `.sdd/reviews/archive-v4-rolled-back/`, `plans/reports/archive-v4-rolled-back/`.
- Quyết định rollback do Human (tranc, Project Owner) xác nhận ngày 2026-12-06. Báo cáo: `plans/reports/rollback-v4-to-v3-261206-1830.md`.
- Không có task mới; không áp migration; không commit/push.
## Execution Record — E-booking-simulator-T059-A2 (2026-12-07)

- Yêu cầu Human: (1) chuyển ngăn chi tiết booking bên cạnh thành trang riêng; (2) tình trạng phòng nguồn khi chuyển phòng gồm 4 lựa chọn.
- Thay đổi (chỉ frontend, không đổi API/DB): trang `/bookings/:bookingCode` (`BookingDetailPage.tsx`; `?action=move` mở thẳng form chuyển phòng; link cũ `/bookings?booking=CODE` chuyển hướng); 4 lựa chọn: Khách chưa sử dụng phòng (UNUSED_CONFIRMED), Khách đã sử dụng phòng (USED → Cần dọn dẹp, mặc định), Khách thấy phòng không sạch (USED → Cần dọn dẹp, ghi lý do "Khách thấy phòng không sạch[: ghi chú]"), Phòng cần bảo trì (MAINTENANCE_REQUIRED → bảo trì, bắt buộc mô tả).
- Kiểm chứng: typecheck, lint (0 error), test 8 file / 61 test, build PASS; E2E 8/8 PASS trên DB cô lập (đã DROP, `BookingSimulatorDB` không bị đụng).
- Ghi chú đồng bộ: REQ-166/167, AC-094/095 của SPEC 3.1.0 (checkbox + mặc định) bị thiết kế 4 lựa chọn thay thế — cần `/sdd-update` đồng bộ SPEC/PLAN. T060 chờ Human nghiệm thu; chưa bắt đầu đợt C/D.

## Execution Record — E-booking-simulator-T059-A3 (2026-12-07)

- Đồng bộ TASKS với SPEC v3.2.0 `APPROVED & LOCKED` và PLAN v3.2.0 `APPROVED` (REQ-166, REQ-167, REQ-182..REQ-184; AC-094, AC-095, AC-118..AC-120). Không task mới; không đổi API/DB.
- Test mới (`web/e2e/booking-information.spec.ts`): AC-119 — bố cục 2 cột ở 1440px và 1024px, 1 cột (thông tin → thao tác → lịch sử) ở 390px, không cuộn ngang; AC-120 — thu gọn thanh bên, giữ trạng thái sau khi tải lại, mở rộng lại.
- Kiểm chứng: typecheck PASS; lint 0 error; test 8 file / 61 test PASS; build PASS; E2E 12/12 PASS trên DB cô lập (đã DROP; `BookingSimulatorDB` không bị đụng).
- T060 vẫn `[/]` chờ Human nghiệm thu đợt B; chưa bắt đầu đợt C/D.

## Execution Record — E-booking-simulator-T060 (2026-12-07)

- T060 `[x]`: Human (tranc, Project Owner) APPROVED đợt B sau khi nghiệm thu giao diện.
- Post-code review: `.sdd/reviews/post-code-booking-simulator-261207-wave-b.md` `APPROVED`. AC `[IN]` giữ BLOCKED.
- Đợt C/D (T061 trở đi) chưa triển khai; trạng thái giữ nguyên.
