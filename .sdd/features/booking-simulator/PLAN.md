# PLAN — Booking Simulator

## v5.0.0 — Bỏ trang Booking và database (2026-12-07)

Status: `APPROVED`. Spec nguồn: `SPEC.md` v5.3.0. Architecture Profile: v2.0.0. Các phần từ "v4.0.0 (lịch sử)" trở xuống bị thay thế.

Luồng dữ liệu: `web` → `RoomsController` → `RoomBoardQuery` / `RoomActionHandler` → port `IHotelOpsGateway` → `HotelOpsGateway` → HotelOps `/api/v2/pms`. Không có persistence, poller hay trạng thái trong bộ nhớ.

| REQ | Component | Task | Kiểm chứng |
| :--- | :--- | :--- | :--- |
| 203 | `RoomBoardQuery`, `HotelOpsGateway.ReadSnapshotAsync`, `App.tsx` | T080, T081 | `RoomUseCaseTests` |
| 204 | `HotelOpsGateway.MapStatus`, `labels.ts`, `rooms.ts`, `RoomBoardPage` | T085, T086 | `HotelOpsGatewayTests`, `RoomBoardPage.test.tsx` |
| 205 | `RoomBoardQuery.ActionsFor`, `RoomBoardPage` | T080, T081 | `RoomUseCaseTests`, `RoomBoardPage.test.tsx` |
| 206, 207 | `RoomsController`, `RoomActionHandler`, `HotelOpsGateway.SendAsync`, `RoomBoardPage` | T080, T081 | `RoomUseCaseTests`, `RoomBoardPage.test.tsx` |
| 208 | `HotelOpsGateway`, cấu hình `HttpClient` trong `Program.cs` | T080, T088 | `HotelOpsGatewayTests` (khóa), `RunningApiTests` (TLS, chuyển hướng) |
| 209 | `RoomBoardQuery`, `RoomBoardPage` | T080, T081 | `RoomUseCaseTests`, `RoomBoardPage.test.tsx` |
| 210 | `RoomsController`, cấu hình JSON và lỗi model trong `Program.cs` | T089 | `RunningApiTests` |

Ghi nhận quy trình: T080..T086 được thực thi theo quyết định phạm vi của Human trước khi Plan này và Architecture Profile v2.0.0 được duyệt, và không có Action Record riêng. Không tạo bù hay sửa lịch sử.

Command: mục 7 của Architecture Profile.
Rủi ro: lệnh không rõ kết quả không còn được theo dõi (người vận hành làm mới để kiểm tra); chuyển phòng không còn trên web nào khi HotelOps ở chế độ tích hợp.

Rollback: khôi phục source từ commit `a4aa3c9`. Database không bị đụng tới nên không cần khôi phục dữ liệu.

## AI Agent Recommendation (v5)

- Status: PENDING HUMAN REVIEW
- Scope: PLAN v5 theo SPEC 5.3.0
- Recommendation: duyệt.
- Evidence: bảng REQ ở trên và phần Trace của `lint-audit-trace-booking-simulator-261208.md`
- Risks and assumptions: code được làm trước khi Plan được duyệt (ghi nhận ở trên).
- Alternatives considered: không có.
- Required human decision: duyệt Plan và ghi nhận sai lệch quy trình.

## Human Final Review (v5)

- Status: APPROVED
- Decision: "Tôi là tranc (Project Owner), chính thức đồng ý duyệt các tài liệu và thay đổi code đã báo cáo, đồng thời cho phép commit và push cả hai repository."
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-08T00:49:16+07:00
- Follow-up: `/git-validate --scope=commit --feature=booking-simulator`

---

## v4.0.0 (lịch sử)

| Trường | Giá trị |
| :--- | :--- |
| Feature | `booking-simulator` |
| Artifact | `PLAN.md` |
| Version | `4.0.0` |
| Status | `APPROVED` |
| Spec nguồn | `.sdd/features/booking-simulator/SPEC.md` v3.3.0 `APPROVED & LOCKED` (v3.1.0 duyệt 2026-12-06T19:19:18+07:00; bản chụp `history/SPEC-v3.1.0-approved.md`) |
| Architecture Profile | `.sdd/architecture-profile.md` v1.2.0 `APPROVED` (2026-12-05T23:47:10+07:00) |
| Depth | `DETAILED` — kế thừa từ `CONTEXT.md`/`SPEC.md`, không đổi |
| Risk posture | `elevated` — kế thừa |
| Ngôn ngữ artifact | Tiếng Việt; định danh kỹ thuật tiếng Anh (AS-04) |

---

## 1. Architecture Profile Reference

Binding đã approved: ASP.NET Core Web API + C#, EF Core + LINQ, EF Core Migrations, EF Core seed data, built-in DI, Swagger/OpenAPI, xUnit; React + TypeScript, Vite, Tailwind CSS, React Router, Axios, Lucide React, Vitest, Playwright; Microsoft SQL Server với database riêng `BookingSimulatorDB`; REST hai chiều; monolith.

**Quyết định kỹ thuật chốt tại Plan này:** dùng **Data Annotations** cho validation request DTO; **không** dùng FluentValidation (tránh thêm package và hai nguồn validation song song).

Exact verification command (đã chạy thật, dùng nguyên văn):

| Command | Working directory |
| :--- | :--- |
| `dotnet restore BookingSimulator.slnx` | `D:\FULearning\Booking` |
| `dotnet build BookingSimulator.slnx -c Debug --nologo` | `D:\FULearning\Booking` |
| `dotnet test BookingSimulator.slnx -c Debug --nologo` | `D:\FULearning\Booking` |
| `npm install` | `D:\FULearning\Booking\web` |
| `npm run typecheck` | `D:\FULearning\Booking\web` |
| `npm run lint` | `D:\FULearning\Booking\web` |
| `npm run test` | `D:\FULearning\Booking\web` |
| `npm run build` | `D:\FULearning\Booking\web` |
| `npm run test:e2e` | `D:\FULearning\Booking\web` |

Ghi chú evidence: `dotnet test` hiện 0 test nghiệp vụ; sau mỗi task phải chạy lại và đọc kết quả thật. Kết quả scaffold không phải bằng chứng nghiệp vụ.

---

## 2. Architectural Approach

Monolith một project backend theo Clean/Hexagonal layering bằng folder/namespace: `Domain` → `UseCase` → port → `Infra`. `Interface` chỉ gọi usecase và không chạm `DbContext` (ARCH-01). Frontend là SPA riêng gọi REST.

Nguyên tắc áp dụng:

- **Spec là nguồn duy nhất.** Plan không thêm requirement, không triển khai nghiệp vụ Housekeeping, không ghi database HotelOps.
- **Simulator sở hữu:** trạng thái booking, trạng thái vận hành phòng, bộ đếm `turnover_no`, bản ghi trao đổi. **HotelOps sở hữu:** Cleaning Task, nhân viên, vật tư, nghiệm thu, Rework, Room Issue, Room Block và tính đúng đắn của `READY` trong Integrated Mode.
- **Đồng bộ, không broker.** Một request REST một chiều tại thời điểm gọi; lỗi ghi `FAILED`, gửi lại thủ công (REQ-062, REQ-065).
- **Idempotency hai chiều** bằng `eventId` (REQ-056, REQ-068) và `Idempotency-Key` khi gửi đi.
- **Không ghi một phần.** Mỗi thao tác nghiệp vụ trong một transaction database (SPEC §6.3).
- **Không hardcode bí mật.** `apiKeyRef` chỉ là tên khóa cấu hình; giá trị đọc từ `user-secrets`/biến môi trường (AS-03, REQ-063).

---

## 3. Components

### 3.1 Domain — `src/BookingSimulator.Api/Domain/`

| Component | Trách nhiệm | File path |
| :--- | :--- | :--- |
| `Room` | Thực thể phòng; `turnoverNo`, `roomStatus`, `isBlocked`, `lastStatusSource`, `currentBookingId`; method `MarkOccupied`, `MarkDirtyAndIncrementTurnover`, `MarkReady`, `ReleaseForReservation` | `Domain/Entities/Room.cs` |
| `Booking` | Booking + vòng đời trạng thái; `CheckIn`, `CheckOut`, `Cancel`, `MoveTo` | `Domain/Entities/Booking.cs` |
| `BookingEvent` | Bản ghi trao đổi hai hướng; `payloadJson`, `deliveryStatus`, `attemptCount` | `Domain/Entities/BookingEvent.cs` |
| `RoomMoveHistory` | Lịch sử chuyển phòng (REQ-038) | `Domain/Entities/RoomMoveHistory.cs` |
| `InboundReceipt` | Chống xử lý trùng cho trạng thái nhận về (REQ-056) | `Domain/Entities/InboundReceipt.cs` |
| `IntegrationSetting` | Chế độ `STANDALONE`/`INTEGRATED`, `hotelOpsBaseUrl`, `apiKeyRef` | `Domain/Entities/IntegrationSetting.cs` |
| Enums | `BookingStatus`, `RoomStatus`, `BookingSource`, `EventType`, `EventDirection`, `DeliveryStatus`, `StatusSource`, `IntegrationMode`, `InspectionResult` | `Domain/Enums/*.cs` |
| `DomainRuleException` | Lỗi nghiệp vụ mang `ErrorCode` + HTTP status, map tại `Interface` | `Domain/DomainRuleException.cs` |

Domain không tham chiếu package ngoài (ARCH-01).

### 3.2 UseCase — `src/BookingSimulator.Api/UseCase/`

| Component | Trách nhiệm | REQ | File path |
| :--- | :--- | :--- | :--- |
| `RoomBoardQuery` | Danh sách phòng, tìm kiếm/lọc, booking hiện tại hoặc sắp tới gần nhất, cờ hành động hợp lệ | REQ-001..REQ-007 | `UseCase/Rooms/RoomBoardQuery.cs` |
| `CreateReservationHandler` | Tạo booking `RESERVED`, kiểm tra ngày, sức chứa, overlap, reservation tương lai không đổi trạng thái phòng | REQ-008..REQ-014 | `UseCase/Bookings/CreateReservationHandler.cs` |
| `WalkInHandler` | Tạo booking + nhận phòng trong một transaction | REQ-021..REQ-023 | `UseCase/Bookings/WalkInHandler.cs` |
| `CheckInHandler` | `RESERVED` → `IN_HOUSE`, phòng `OCCUPIED`, idempotent | REQ-015..REQ-020 | `UseCase/Bookings/CheckInHandler.cs` |
| `CheckOutHandler` | `IN_HOUSE` → `CHECKED_OUT`, phòng `DIRTY`, `turnoverNo` +1, tạo `CHECK_OUT` | REQ-024..REQ-030 | `UseCase/Bookings/CheckOutHandler.cs` |
| `RoomMoveHandler` | Đổi phòng đích, phòng nguồn `DIRTY` + turnover, lịch sử move, tạo `ROOM_MOVE` | REQ-031..REQ-039 | `UseCase/Bookings/RoomMoveHandler.cs` |
| `CancelBookingHandler` | `RESERVED` → `CANCELLED`, giải phóng khoảng thời gian, không đổi phòng sang `DIRTY` | REQ-040..REQ-043 | `UseCase/Bookings/CancelBookingHandler.cs` |
| `BookingQuery` | Danh sách/tìm kiếm booking, chi tiết + lịch sử sự kiện theo thời gian | REQ-044..REQ-047 | `UseCase/Bookings/BookingQuery.cs` |
| `OutboundEventFactory` | Dựng payload §10.2 từ trạng thái sau thao tác | REQ-048..REQ-051, REQ-053 | `UseCase/Integration/OutboundEventFactory.cs` |
| `DeliverOutboundEventHandler` | Gửi REST, đánh dấu `ACKNOWLEDGED`/`FAILED`, lưu lỗi; không bao giờ báo thành công giả | REQ-052, REQ-064, REQ-072 | `UseCase/Integration/DeliverOutboundEventHandler.cs` |
| `RetryOutboundEventHandler` | Gửi lại bản ghi `FAILED` với `eventId` cũ | REQ-065, REQ-077, REQ-078 | `UseCase/Integration/RetryOutboundEventHandler.cs` |
| `ApplyInboundRoomStatusHandler` | Xác thực API key (tại adapter), chống trùng `eventId`, chặn `STALE_TURNOVER`, kiểm tra điều kiện `READY`, cập nhật phòng với nguồn `HOTELOPS` | REQ-054..REQ-061, REQ-066..REQ-068 | `UseCase/Integration/ApplyInboundRoomStatusHandler.cs` |
| `IntegrationDataQuery` | Danh sách bản ghi, chi tiết payload | REQ-075, REQ-076 | `UseCase/Integration/IntegrationDataQuery.cs` |
| `SimulationModeService` | Đọc/đổi chế độ, chặn gọi ra HotelOps ở Standalone và chặn mô phỏng ở Integrated | REQ-069..REQ-074 | `UseCase/Simulation/SimulationModeService.cs` |
| `SimulateRoomStatusHandler` | Mô phỏng `CLEANING`/`INSPECTION`/`READY`, đánh dấu `SIMULATED` | REQ-070, REQ-073, REQ-079 | `UseCase/Simulation/SimulateRoomStatusHandler.cs` |
| `ResetSimulationHandler` | Xác nhận tường minh, xóa dữ liệu mô phỏng, nạp lại seed, giữ `READY` có nguồn `HOTELOPS` | REQ-081..REQ-085 | `UseCase/Simulation/ResetSimulationHandler.cs` |

**Port** — `UseCase/Ports/`: `IRoomRepository`, `IBookingRepository`, `IBookingEventRepository`, `IInboundReceiptRepository`, `IIntegrationSettingRepository`, `IUnitOfWork`, `IHotelOpsClient`, `IClock`, `IIdGenerator`, `IEventPayloadSerializer`.

### 3.3 Interface — `src/BookingSimulator.Api/Interface/`

| Component | Trách nhiệm | File path |
| :--- | :--- | :--- |
| `RoomsController` | `GET /api/rooms`, `GET /api/rooms/{roomCode}` | `Interface/Controllers/RoomsController.cs` |
| `BookingsController` | Tạo reservation, walk-in, check-in, check-out, room-move, cancel, danh sách, chi tiết | `Interface/Controllers/BookingsController.cs` |
| `IntegrationController` | `POST /api/integration/room-status` (inbound), danh sách/chi tiết bản ghi, retry | `Interface/Controllers/IntegrationController.cs` |
| `SimulationController` | Đọc/đổi chế độ, reset, mô phỏng trạng thái phòng | `Interface/Controllers/SimulationController.cs` |
| Request/Response DTO | Data Annotations cho request; response không lộ bí mật | `Interface/Contracts/*.cs` |
| `ApiKeyAuthenticationFilter` | Xác thực `X-Api-Key` cho endpoint inbound; so sánh constant-time | `Interface/Security/ApiKeyAuthenticationFilter.cs` |
| `ProblemResponseMiddleware` | Map `DomainRuleException` → schema `{ error_code, message, request_id, timestamp }` (ENG-02) | `Interface/Middleware/ProblemResponseMiddleware.cs` |
| `RequestIdMiddleware` | Sinh/propagate `request_id`, không log bí mật | `Interface/Middleware/RequestIdMiddleware.cs` |

### 3.4 Infra — `src/BookingSimulator.Api/Infra/`

| Component | Trách nhiệm | File path |
| :--- | :--- | :--- |
| `BookingSimulatorDbContext` | 6 DbSet, cấu hình khóa/index/unique | `Infra/Persistence/BookingSimulatorDbContext.cs` |
| Entity configurations | Unique `(RoomCode, BranchCode)`, unique `BookingCode`, unique `(EventId, Direction)`, unique `InboundReceipt.EventId` | `Infra/Persistence/Configurations/*.cs` |
| Repositories | Triển khai port bằng EF Core + LINQ | `Infra/Persistence/*Repository.cs` |
| `HotelOpsApiClient` | `HttpClient` gửi `POST {base}/api/integration/booking-events` với `Authorization: ApiKey` và `Idempotency-Key`; map status theo §10.2 | `Infra/Integration/HotelOpsApiClient.cs` |
| `IntegrationOptions` | Bind `HotelOps:BaseUrl`, `HotelOps:ApiKey`, `Integration:InboundApiKey` từ cấu hình | `Infra/Integration/IntegrationOptions.cs` |
| `SeedData` | Nạp phòng mẫu và setting mặc định khi database trống; dùng lại cho reset | `Infra/Persistence/SeedData.cs` |
| Migrations | `InitialCreate` khi bắt đầu implement | `Infra/Persistence/Migrations/` |

### 3.5 Shared — `src/BookingSimulator.Api/Shared/`

`Shared/Errors/ErrorCodes.cs` (đủ mã ở SPEC §6.2), `Shared/Time/SystemClock.cs`, `Shared/Ids/GuidIdGenerator.cs`.

### 3.6 Frontend — `web/src/`

| Component | Trách nhiệm | File path |
| :--- | :--- | :--- |
| `apiClient` | Axios instance, base URL cấu hình, map lỗi `error_code` sang thông báo tiếng Việt | `web/src/lib/api-client.ts` |
| `RoomBoardPage` | Bảng phòng, tìm kiếm/lọc, badge trạng thái, nguồn trạng thái, hành động nhanh theo ngữ cảnh | `web/src/pages/RoomBoardPage.tsx` |
| `BookingsPage` | Danh sách/tìm kiếm booking, chi tiết + lịch sử, form reservation/walk-in, check-in/out, move, cancel | `web/src/pages/BookingsPage.tsx` |
| `IntegrationDataPage` | Danh sách bản ghi trao đổi, xem payload JSON, xuất JSON, retry, nút mô phỏng Standalone | `web/src/pages/IntegrationDataPage.tsx` |
| `SettingsPanel` | Modal: chế độ, địa chỉ HotelOps, ghi chú API key từ cấu hình, Reset kèm xác nhận | `web/src/components/SettingsPanel.tsx` |
| Shared components | `StatusBadge`, `SourceBadge` (`SIMULATED`/`HOTELOPS`), `ConfirmDialog`, `EmptyState` | `web/src/components/` |
| Router/App | Ba route `/rooms`, `/bookings`, `/integration`; layout tiếng Việt | `web/src/App.tsx`, `web/src/main.tsx` |

Không tạo màn hình hay component cho Cleaning Task, nhân viên làm sạch, vật tư hay nghiệm thu.

---

## 4. Data Model (vật lý)

Chỉ 6 bảng, đều thuộc database `BookingSimulatorDB`. Không có bảng Housekeeping, không có FK chéo database, không truy cập schema HotelOps.

| Bảng | Cột chính | Ràng buộc |
| :--- | :--- | :--- |
| `Rooms` | `RoomId`, `RoomCode`, `BranchCode`, `Floor`, `RoomTypeCode`, `Capacity`, `RoomStatus`, `IsBlocked`, `TurnoverNo`, `LastStatusSource`, `LastStatusAt`, `CurrentBookingId?` | Unique `(RoomCode, BranchCode)` |
| `Bookings` | `BookingId`, `BookingCode`, `RoomId`, `GuestName`, `GuestCount`, `PlannedCheckIn`, `PlannedCheckOut`, `Status`, `Note?`, `Source`, `CreatedAt`, `ActualCheckInAt?`, `ActualCheckOutAt?`, `CancelledAt?` | Unique `BookingCode`; FK `RoomId` |
| `BookingEvents` | `EventId`, `EventType`, `Direction`, `BookingId?`, `RoomId`, `SourceRoomId?`, `TargetRoomId?`, `FromBookingStatus?`, `ToBookingStatus?`, `FromRoomStatus?`, `ToRoomStatus?`, `TurnoverNo`, `OccurredAt`, `PayloadJson`, `DeliveryStatus`, `AttemptCount`, `LastError?`, `CreatedAt` | Unique `(EventId, Direction)` |
| `RoomMoveHistories` | `MoveId`, `BookingId`, `FromRoomId`, `ToRoomId`, `MovedAt`, `SourceRoomCondition?`, `SourceStatusAfter?`, `Reason?` (v2.0.0, §16.3) | FK `BookingId` |
| `IntegrationSettings` | `Id`, `Mode`, `HotelOpsBaseUrl?`, `ApiKeyRef?`, `UpdatedAt` | Một dòng cấu hình |
| `InboundReceipts` | `EventId`, `RoomCode`, `Result`, `ReceivedAt` | PK `EventId` |

Không có bảng/cột giá, tiền cọc, thanh toán, nhân viên, vật tư, cleaning task, inspection, room block history.

Thời điểm lưu UTC; hiển thị theo múi giờ cấu hình (AS-04).

---

## 5. Data Flow

### 5.1 Tra cứu Room Board

`RoomBoardPage` → `RoomsController` → `RoomBoardQuery` → `IRoomRepository` (+ booking hiện tại/sắp tới) → JSON. Không đổi state. REQ-001..REQ-007.

### 5.2 Reservation

Form → `POST /api/bookings` → `CreateReservationHandler`: validate field → kiểm tra ngày, sức chứa, overlap trong transaction → lưu `RESERVED`; nếu ngày nhận = ngày nghiệp vụ và phòng `READY`, không block, chưa có holder → phòng `RESERVED`, `currentBookingId` = booking (REQ-086); ngày quá khứ → `INVALID_DATE_RANGE`; reservation tương lai không đổi phòng → tạo `BookingEvent` `RESERVATION` (outbound) → nếu Integrated: gửi ngay, cập nhật delivery → response kèm `bookingCode`. REQ-008..REQ-014, REQ-048..

### 5.3 Check-in / Walk-in

`POST /api/bookings/{code}/check-in` hoặc `/walk-in` → check-in: phòng `READY` hoặc `RESERVED` có `currentBookingId` = booking, không block, `checkIn ≤ today < checkOut` theo ngày nghiệp vụ (`CHECK_IN_DATE_INVALID`), không overlap; walk-in: chỉ phòng `READY` không có holder → booking `IN_HOUSE`, phòng `OCCUPIED` → `BookingEvent` `CHECK_IN` → gửi nếu Integrated. Một transaction. REQ-015..REQ-023.

### 5.4 Check-out

`POST /api/bookings/{code}/check-out` → `IN_HOUSE` → `CHECKED_OUT`, phòng `DIRTY`, `turnoverNo +1` → `BookingEvent` `CHECK_OUT` chứa turnover mới → gửi nếu Integrated. Idempotent khi lặp. REQ-024..REQ-030.

### 5.5 Room Move

Thay thế bởi §16.4 (v2.0.0): phòng nguồn theo nhánh `sourceRoomCondition`, không còn luôn `DIRTY`. REQ-031..REQ-039, REQ-100..REQ-106.

### 5.6 Cancellation

`POST /api/bookings/{code}/cancel` → `RESERVED` → `CANCELLED`; phòng về `READY` chỉ khi phòng `RESERVED`, không block và `currentBookingId` = booking bị hủy (xóa holder); booking không giữ phòng không đổi phòng; không tăng turnover; không chuyển `DIRTY`; tạo `BookingEvent` `CANCELLATION`. REQ-040..REQ-043.

### 5.7 Inbound room status

HotelOps → `POST /api/integration/room-status` → `ApiKeyAuthenticationFilter` → `ApplyInboundRoomStatusHandler`: chống trùng `eventId` → chặn `STALE_TURNOVER` → chặn `STALE_EVENT` (occurredAt UTC sớm hơn event đã áp dụng cùng phòng + turnover; bằng nhau xử lý theo thứ tự đến) → nếu `READY` kiểm tra đủ 4 điều kiện → phòng `OCCUPIED`: `ROOM_STATE_CONFLICT`, ghi `REJECTED` kèm cờ `blocked` nhận về trong lỗi; phòng `RESERVED` có holder: `READY` giữ hold, trạng thái khác/`blocked` áp dụng và gỡ hold → cập nhật phòng + `isBlocked` (`lastStatusSource = HOTELOPS`) → ghi `InboundReceipt` + `BookingEvent` inbound. REQ-054..REQ-061, REQ-066..REQ-068.

### 5.8 Retry và mô phỏng

`POST /api/integration/events/{eventId}/retry` → chỉ khi `FAILED` → gửi lại cùng `eventId`. `POST /api/simulation/room-status` → chỉ Standalone → tạo bản ghi `SIMULATED`; Integrated trả `DELIVERY_STATE_INVALID`/từ chối. REQ-065, REQ-073, REQ-077..REQ-079.

### 5.9 Reset

`POST /api/simulation/reset` với `confirm = true` → Integrated trả `RESET_NOT_ALLOWED` (REQ-097) → xóa `Bookings`, `BookingEvents`, `RoomMoveHistories`, `InboundReceipts`, giữ `Rooms` có `LastStatusSource = HOTELOPS` ở trạng thái hiện tại (REQ-085), nạp lại seed cho phần còn lại → không gọi HotelOps. REQ-081..REQ-085.

---

## 6. State-change Classification

| Flow | Category | Checkpoint cần |
| :--- | :--- | :--- |
| Room Board query | `none` | Không |
| Reservation / Walk-in / Check-in / Check-out / Move / Cancel | `persistence schema + business-data mutation` | Post-code Human review |
| Inbound room status | `business-data mutation + external contract` | Post-code Human review; AC `[IN]` chỉ PASS với HotelOps thật |
| Outbound delivery / retry | `external/irreversible side effect` | Post-code Human review; không tự retry |
| Đổi chế độ, đổi base URL | `runtime configuration` | Post-code Human review |
| Reset | `destructive persistence mutation` | Post-code Human review + xác nhận tường minh |
| Thêm EF migration | `persistence schema` | Post-code Human review, migration có rollback |

---

## 7. Shared-contract Impact

Integration Contract tại `SPEC.md` §10 là hợp đồng **PROPOSED** hai chiều; từ v2.0.0 outbound `schemaVersion = "1.1"`, inbound nhận `"1.0"` hoặc `"1.1"` (§16.6).

| Khía cạnh | Giá trị |
| :--- | :--- |
| Producer | Simulator (outbound) và HotelOps (inbound) |
| Consumer | HotelOps (outbound) và Simulator (inbound) |
| Owner | Human project owner + phía HotelOps; Simulator chỉ triển khai phía mình |
| Compatibility | Chỉ thay đổi additive; đổi tên/bỏ field phải bump `schemaVersion` và qua `/sdd-update` |
| Sync-back | Khi HotelOps chấp thuận hoặc sửa contract, cập nhật `SPEC.md` §10 qua `/sdd-update --artifact=spec` |
| Ràng buộc | Không đổi schema HotelOps, không ghi DB HotelOps (RR-03, H-01..H-06 chỉ là external requirement) |

---

## 8. Testing Strategy

| Lớp | Cách kiểm chứng | Command |
| :--- | :--- | :--- |
| Domain + UseCase | xUnit, repository giả viết tay trong test project, `HttpMessageHandler` giả cho `IHotelOpsClient` — không thêm package | `dotnet test BookingSimulator.slnx -c Debug --nologo` |
| Controller contract | Test usecase-level cho mọi error code; không dựng `WebApplicationFactory` vì cần thêm package chưa approved | như trên |
| Frontend unit | Vitest + Testing Library cho formatter, trạng thái badge, logic hiển thị | `npm run test` |
| E2E | Playwright: luồng Standalone đóng kín READY → check-in → OCCUPIED → check-out → DIRTY → mô phỏng READY → check-in lần hai; cần API + SQL Server cục bộ | `npm run test:e2e` |
| AC `[IN]` | AC-022, AC-023, AC-030..AC-033, AC-038 | **BLOCKED / NOT RUN** khi không có HotelOps thật; mock không phải bằng chứng |

Không test nghiệp vụ Housekeeping, không test vật tư/nhân viên/checklist/nghiệm thu.

---

## 9. Consistency Map

| Nhóm requirement | Plan component | Task kỳ vọng | Exact command | Evidence kỳ vọng | `/sdd-sync` | Post-code review |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| REQ-001..REQ-007 | `RoomsController`, `RoomBoardQuery` | Nhóm 2, 7 | `dotnet test ...`, `npm run test` | Test lọc/tìm kiếm/rỗng + E2E Room Board | Không | Không (read-only) |
| REQ-008..REQ-014 | `CreateReservationHandler` | Nhóm 3, 8 | `dotnet test ...` | Test overlap/ngày/sức chứa/reservation tương lai | Không | Có |
| REQ-015..REQ-020 | `CheckInHandler` | Nhóm 3, 8 | `dotnet test ...` | Test `READY` bắt buộc, block, idempotent, event `CHECK_IN` | Không | Có |
| REQ-021..REQ-023 | `WalkInHandler` | Nhóm 3, 8 | `dotnet test ...` | Test atomic, nguồn `WALK_IN` | Không | Có |
| REQ-024..REQ-030 | `CheckOutHandler` | Nhóm 3, 8 | `dotnet test ...` | Test `CHECKED_OUT`, `DIRTY`, turnover +1, idempotent | Không | Có |
| REQ-031..REQ-039 | `RoomMoveHandler` | Nhóm 3, 8 | `dotnet test ...` | Test nguồn/đích, lịch sử, event `ROOM_MOVE` | Không | Có |
| REQ-040..REQ-043 | `CancelBookingHandler` | Nhóm 3, 8 | `dotnet test ...` | Test `CANCELLED`, không `DIRTY` | Không | Có |
| REQ-044..REQ-047 | `BookingQuery` | Nhóm 3, 8 | `dotnet test ...` | Test lọc, chi tiết, 404 | Không | Không |
| REQ-048..REQ-053 | `OutboundEventFactory`, `DeliverOutboundEventHandler` | Nhóm 4, 9 | `dotnet test ...` | Test payload §10.2, không field Housekeeping, `FAILED` khi lỗi | Có khi contract đổi | Có |
| REQ-054..REQ-061 | `ApplyInboundRoomStatusHandler` | Nhóm 4, 9 | `dotnet test ...` | Test API key, trùng, stale, 4 điều kiện `READY` | Có khi contract đổi | Có |
| REQ-062..REQ-068 | `HotelOpsApiClient`, middleware | Nhóm 4, 9 | `dotnet test ...` | Test không broker, cấu hình bí mật, idempotency hai chiều | Có | Có |
| REQ-069..REQ-074 | `SimulationModeService`, `SimulateRoomStatusHandler` | Nhóm 5, 9 | `dotnet test ...`, `npm run test` | Test Standalone không gọi ra, Integrated chặn mô phỏng | Không | Có |
| REQ-075..REQ-080 | `IntegrationDataQuery`, `IntegrationDataPage` | Nhóm 5, 9 | `dotnet test ...`, `npm run test` | Test danh sách/payload/retry/nhãn `SIMULATED` | Không | Có |
| REQ-081..REQ-085 | `ResetSimulationHandler` | Nhóm 5, 10 | `dotnet test ...` | Test xác nhận, phạm vi xóa, giữ `READY` nguồn `HOTELOPS` | Không | Có |
| Toàn bộ AC `[SA]` | — | Nhóm 10 | `dotnet test ...`, `npm run test:e2e` | Đóng vòng READY → … → READY | Không | Có |
| AC `[IN]` | — | Nhóm 4 | — | **BLOCKED** đến khi có HotelOps thật | Có | Có |

---

## 10. Dependencies và thứ tự implement

1. Foundation: `Domain` + `DbContext` + migration `InitialCreate` + seed + DI + middleware lỗi.
2. Room Board usecase/controller.
3. Booking usecases/controllers.
4. Integration usecases + `HotelOpsApiClient` + endpoint inbound.
5. Simulation (mode, simulate, reset).
6. Frontend: api client, router, Room Board.
7. Frontend: Bookings.
8. Frontend: Integration Data + Settings/Reset.
9. Test backend theo AC `[SA]`.
10. E2E đóng vòng + rà soát cuối.

Phụ thuộc external: SQL Server cục bộ cho migration và E2E; HotelOps thật cho AC `[IN]`.

---

## 11. Risks & Mitigations

| # | Rủi ro | Ảnh hưởng | Mitigation |
| :--- | :--- | :--- | :--- |
| R1 | Không có SQL Server khả dụng trên máy | Không chạy được migration/E2E | Kiểm tra trước khi implement; ghi BLOCKED thay vì thay provider; unit test usecase không cần DB |
| R2 | Hai request đồng thời tạo booking giao thời gian | Overbooking | Transaction + kiểm tra overlap trong cùng transaction; unique index hỗ trợ tra cứu |
| R3 | Đảo điều kiện `STALE_TURNOVER` | Phòng nhận trạng thái cũ | So sánh `<` đúng SPEC; test biên `4` vs `5` và bằng nhau |
| R4 | Gửi lặp tạo cleaning task trùng phía HotelOps | Sai dữ liệu ngoài Simulator | Giữ nguyên `eventId` khi retry; `Idempotency-Key`; không đổi `eventId` |
| R5 | Contract chưa được HotelOps chấp thuận (RR-03) | AC `[IN]` không thể PASS | Tách rõ Standalone/Integrated; không tuyên bố tích hợp thật khi chưa có |
| R6 | Frontend phình thành module Housekeeping | Vi phạm scope | Chỉ 3 màn hình; màn hình thứ ba tên "Dữ liệu tích hợp", chỉ hiển thị |
| R7 | Lộ API key qua log/response | SEC-01 | Đọc từ cấu hình; che khi log; không trả về response |

---

## 12. Questions for Human reviewer

### Q1: Cơ chế validation request
- **Điều chưa rõ**: SPEC không chọn Data Annotations hay FluentValidation.
- **Assumption hiện tại**: Data Annotations.
- **Ảnh hưởng nếu assumption sai**: Toàn bộ DTO request và test `VALIDATION_ERROR` phải viết lại.
- **Câu hỏi cụ thể**: Xác nhận Data Annotations cho MVP?

### Q2: Phạm vi test backend
- **Điều chưa rõ**: Có được thêm `Microsoft.AspNetCore.Mvc.Testing` và `Microsoft.EntityFrameworkCore.InMemory` không.
- **Assumption hiện tại**: Không thêm; test ở usecase với repository giả viết tay.
- **Ảnh hưởng nếu assumption sai**: Không kiểm chứng được pipeline HTTP thật; phải bổ sung package và profile.
- **Câu hỏi cụ thể**: Đồng ý test usecase-level, không thêm package?

### Q3: Reset trong Integrated Mode
- **Điều chưa rõ**: REQ-085 yêu cầu giữ `READY` có nguồn `HOTELOPS`, nhưng seed mặc định phòng là `DIRTY` (GBR-039).
- **Assumption hiện tại**: Reset xóa booking/sự kiện; phòng có `LastStatusSource = HOTELOPS` giữ nguyên trạng thái, phòng còn lại về seed.
- **Ảnh hưởng nếu assumption sai**: Logic reset và AC-038 thay đổi.
- **Câu hỏi cụ thể**: Xác nhận cách hiểu này?

### Q4: Quản lý phòng
- **Điều chưa rõ**: SPEC không có requirement tạo/sửa phòng.
- **Assumption hiện tại**: Phòng chỉ đến từ seed data; không có endpoint CRUD phòng.
- **Ảnh hưởng nếu assumption sai**: Phải thêm màn hình và API quản lý phòng (ngoài scope hiện tại).
- **Câu hỏi cụ thể**: Xác nhận không có CRUD phòng trong MVP?

### Q5: Múi giờ hiển thị
- **Điều chưa rõ**: SPEC ghi "múi giờ phù hợp" nhưng không chốt giá trị.
- **Assumption hiện tại**: Lưu UTC, hiển thị `Asia/Ho_Chi_Minh`.
- **Ảnh hưởng nếu assumption sai**: Đổi cấu hình hiển thị, không đổi dữ liệu.
- **Câu hỏi cụ thể**: Dùng `Asia/Ho_Chi_Minh`?

### Q6: Điều kiện PASS cho E2E
- **Điều chưa rõ**: E2E cần API + SQL Server; chưa xác nhận môi trường có sẵn.
- **Assumption hiện tại**: Chạy cục bộ với SQL Server; nếu thiếu thì ghi BLOCKED, không thay bằng SQLite.
- **Ảnh hưởng nếu assumption sai**: Không hoàn tất nhóm 10.
- **Câu hỏi cụ thể**: Xác nhận SQL Server cục bộ là môi trường E2E?

---

## 13. DoD Checklist

- [x] Depth `DETAILED` giữ nguyên; không đưa deferred scope vào Plan.
- [x] Boundary và dependency direction rõ (`Interface` → `UseCase` → port → `Infra`).
- [x] Mọi `REQ-XXX` (001..085) có component và data flow.
- [x] Component có trách nhiệm, layer và path.
- [x] Data flow chỉ dùng adapter đã approved.
- [x] State-change category cho mọi flow.
- [x] Shared-contract impact ghi owner/compatibility/sync-back.
- [x] Consistency Map liên kết requirement, component, task, command và evidence.
- [x] Có 7 risk với mitigation.
- [x] Có 6 câu hỏi cho Human reviewer.

---

## 14. Bug-fix delta v1.0.1 (SPEC 1.0.3)

Phạm vi đóng băng (chỉ thị STRICT BUG FIX 2026-12-06): chỉ sửa F-01..F-12 đã xác minh, không refactor, không thêm màn hình/package/migration.

| Thành phần | Thay đổi tối thiểu | REQ |
| :--- | :--- | :--- |
| `Domain/Entities/Room.cs` | `Reserve(bookingId, now)` ghi holder; `ReleaseReservation(bookingId, now)` chỉ khi đúng holder và không block; `ApplyHotelOpsStatus` nhận `blocked` | REQ-086, REQ-042, REQ-092, REQ-055 |
| `CreateReservationHandler` | Giữ phòng chỉ cho ngày nhận = hôm nay khi phòng đủ điều kiện; từ chối ngày quá khứ | REQ-013, REQ-086..089 |
| `CheckInHandler` | Chấp nhận `RESERVED` của chính booking; kiểm tra ngày nghiệp vụ; overlap | REQ-015, 016, 090, 091 |
| `WalkInHandler` | Xác nhận không vào phòng có holder khác (đã đúng — chỉ thêm test) | REQ-022 |
| `CancelBookingHandler` | Giải phóng theo holder | REQ-042, 043, 092 |
| `ApplyInboundRoomStatusHandler` | Guard `OCCUPIED`, `RESERVED`, `STALE_EVENT`, đồng bộ `isBlocked` | REQ-093..095 |
| `IntegrationContracts` / `Program.cs` | `schemaVersion == "1.0"`; enum dạng số bị từ chối (`allowIntegerValues: false`) | REQ-096 |
| `ResetSimulationHandler` | Guard Integrated | REQ-097 |
| `Infra/Persistence/UnitOfWork.cs` | Retry ≤ 3 lần | NFR-017 |
| `ErrorCodes` + `ErrorHandlingMiddleware` | 5 mã mới → 409 | §6.2 |
| `RoomBoardQuery`, `BookingDetailDrawer` | `CHECK_IN` cho phòng `RESERVED` giữ cho booking đến hạn | REQ-001..007, REQ-015 |

**Điều kiện triển khai đã được Human chốt (không đổi requirement):**

- AS-07: không đổi `status`, `currentBookingId`, `turnoverNo` của phòng `OCCUPIED`; giá trị `blocked` nhận về giữ trong message lỗi của bản ghi `REJECTED` (hiển thị ở Integration Data) để cảnh báo không bị bỏ qua. Không triển khai incident/Housekeeping.
- AS-08: so sánh `occurredAt` sau khi chuẩn hóa UTC với event inbound `RECEIVED` gần nhất cùng phòng và cùng `turnoverNo`; chỉ từ chối khi sớm hơn hẳn; bằng nhau xử lý theo thứ tự đến; không áp thứ tự trạng thái cứng nên rework (INSPECTION → CLEANING) vẫn hợp lệ.
- AS-10: retry tối đa 3 lần chỉ cho `SqlException` 1205 (deadlock), 3960 (snapshot/serialization) và `DbUpdateConcurrencyException`; mỗi lần `ChangeTracker.Clear()` và transaction mới; outbound gửi sau commit nên chỉ gửi một lần; unique index `BookingCode` và `(EventId, Direction)` chặn bản ghi trùng; turnover chỉ tăng trong attempt commit thành công. Hết lượt → `409 CONCURRENCY_CONFLICT`.
- Reset và concurrency test chỉ chạy trên database test cô lập `BookingSimulatorDB_Test_<guid>` do test tự tạo và xóa; không chạm dữ liệu người dùng trong `BookingSimulatorDB` và không truy cập database HotelOps. Không thêm package test (giữ quyết định Q2).

**Changelog:** v1.0.1 (2026-12-06) — patch theo SPEC 1.0.3; sửa header Status cho khớp review (v1.0.0 đã APPROVED 2026-12-05T23:59:36+07:00).

---

## 16. Delta v2.0.0 (SPEC 2.0.0)

Phạm vi đóng băng theo brief 2026-12-06 và HD-02/HD-03: chỉ các thay đổi dưới đây; không refactor, không thêm màn hình, package hay layer; không chạm HotelOps2 hoặc database HotelOps; không triển khai Housekeeping, Maintenance task, nhân viên, checklist, tài sản, auth hay thanh toán. T001–T024 không thực thi lại.

### 16.1 Backend components

| File | Thay đổi tối thiểu | REQ |
| :--- | :--- | :--- |
| `Domain/Enums/RoomStatus.cs` | Bỏ `AVAILABLE`, thêm `MAINTENANCE` (đúng tám giá trị). Lưu dạng chuỗi nên giá trị khác giữ nguyên | REQ-098, REQ-116 |
| `Domain/Enums/SourceRoomCondition.cs` (mới) | `UNUSED_CONFIRMED`, `INSPECTION_REQUIRED`, `USED`, `MAINTENANCE_REQUIRED` | REQ-100 |
| `Domain/Entities/Room.cs` | Bỏ `ReleaseAvailable`; thêm `ReleaseAfterMove(status, now)` (phòng nguồn sang trạng thái của nhánh, bỏ holder, turnover +1); `ReleaseReservation` nhả holder kể cả khi bị block, về `READY` chỉ khi `IsHeldBy(bookingId)`; `ApplySimulatedStatus` nhận `RESERVED` → `MAINTENANCE` thì bỏ holder | REQ-035, REQ-042, REQ-111, REQ-114 |
| `Domain/Entities/RoomMoveHistory.cs` | Thêm `SourceRoomCondition?`, `SourceStatusAfter?`, `Reason?` | REQ-038 |
| `UseCase/Bookings/RoomMoveHandler.cs` | Nhận `sourceRoomCondition`, `unusedConfirmed`, `reason`; chọn trạng thái phòng nguồn theo nhánh và chế độ (§16.4); phòng đích `MAINTENANCE` → `ROOM_NOT_READY` với message bảo trì | REQ-031, REQ-033, REQ-035, REQ-100..REQ-104 |
| `UseCase/Integration/OutboundEventFactory.cs` | `SchemaVersion = "1.1"`; payload `ROOM_MOVE` thêm `sourceRoomCondition`, `reason`; `roomStatus` = trạng thái phòng nguồn sau chuyển | REQ-105 |
| `UseCase/Bookings/CancelBookingHandler.cs` | Dùng `ReleaseReservation` mới; không ghi đè trạng thái khác | REQ-042, REQ-092 |
| `CreateReservationHandler`, `CheckInHandler`, `WalkInHandler` | Phòng `MAINTENANCE`: reservation → `ROOM_BLOCKED`; check-in, walk-in → `ROOM_NOT_READY`; message nêu "đang bảo trì" | REQ-016, REQ-022, REQ-089 |
| `UseCase/Rooms/RoomBoardQuery.cs` | Số đếm tám trạng thái; tách "phòng trống" và "sẵn sàng đón khách" | REQ-098 |
| `UseCase/Simulation/SimulateRoomStatusHandler.cs` | Thay danh sách cố định bằng bảng §5.5 SPEC; chặn `OCCUPIED`; `READY` cần không block, và từ `MAINTENANCE` cần `maintenanceResolved = true`; `RESERVED` → `MAINTENANCE` bỏ holder | REQ-070, REQ-108..REQ-111, REQ-115 |
| `UseCase/Integration/ApplyInboundRoomStatusHandler.cs` | Chấp nhận `MAINTENANCE` (không áp cho `OCCUPIED`; trên `RESERVED` gỡ hold theo REQ-094) | REQ-107 |
| `Interface/Contracts/BookingContracts.cs` | `RoomMoveRequest` thêm `SourceRoomCondition` (bắt buộc), `UnusedConfirmed`, `Reason` (≤ 500); response lịch sử move thêm ba field | REQ-038, REQ-100..REQ-102 |
| `Interface/Contracts/IntegrationContracts.cs` | Inbound `schemaVersion` khớp `^1\.[01]$`; `roomStatus` thêm `MAINTENANCE` | REQ-096, REQ-107 |
| Request mô phỏng (contract hiện có trong `SimulationController`) | Thêm `maintenanceResolved` (tùy chọn) | REQ-115 |
| `Infra/Persistence/Configurations/RoomMoveHistoryConfiguration.cs` | Ba cột cho phép rỗng; `SourceRoomCondition`, `SourceStatusAfter` lưu chuỗi; `Reason` `nvarchar(500)` | REQ-038 |
| `Infra/Persistence/SeedData.cs` | `101`, `302` → `DIRTY`; `203` → `MAINTENANCE` (chỉ khi database rỗng hoặc reset) | REQ-116 |
| `Infra/Persistence/Migrations/<timestamp>_RoomStatusV2.cs` (mới) | Câu UPDATE chuyển `Rooms.RoomStatus` từ `AVAILABLE` sang `DIRTY`; thêm ba cột. `BookingEvents` không có cột enum trạng thái phòng (chỉ `PayloadJson`), nên lịch sử giữ nguyên | REQ-116, §5.4 |

`@ears` thêm cho method mới/sửa theo REQ tương ứng.

### 16.2 Frontend components

| File | Thay đổi tối thiểu | REQ / Issue |
| :--- | :--- | :--- |
| `web/src/lib/api-client.ts` | Union `RoomStatus` tám giá trị; type `SourceRoomCondition`; request move ba field mới | REQ-098, REQ-100 |
| `web/src/lib/labels.ts` | `MAINTENANCE` "Đang bảo trì", bỏ `AVAILABLE`; `todayIso()` tính theo `Asia/Ho_Chi_Minh` (`Intl.DateTimeFormat`), không theo múi giờ trình duyệt | REQ-098, REQ-113 (I-25) |
| `web/src/pages/RoomBoardPage.tsx` | Bộ lọc/đếm tám trạng thái; hai số "phòng trống" và "sẵn sàng đón khách" | REQ-098 |
| `web/src/components/BookingFormModal.tsx` | Danh sách phòng reservation theo REQ-099 (không block, thuộc sáu trạng thái cho phép) | REQ-099 (I-24) |
| `web/src/components/BookingDetailDrawer.tsx` | Form chuyển phòng: bốn lựa chọn, mặc định `INSPECTION_REQUIRED`, checkbox, ô lý do, xem trước trạng thái nguồn/đích theo chế độ, danh sách đích chỉ phòng `READY` không block đủ sức chứa; lịch sử move hiển thị ba field | REQ-106 (I-28), REQ-038 |
| `web/src/pages/IntegrationDataPage.tsx` | Mô phỏng: chọn đích theo bảng §5.5; ô `maintenanceResolved` khi `MAINTENANCE` → `READY` | REQ-108, REQ-115 |
| `web/src/components/SettingsPanel.tsx` | Nút reset disabled kèm lý do khi `INTEGRATED` | REQ-112 (I-26) |

### 16.3 Data model

Chỉ bảng `RoomMoveHistories` thêm ba cột cho phép rỗng; enum vẫn lưu chuỗi; không bảng mới, không đổi cột khác.

### 16.4 Data flow

- **Room Move:** validate request (thiếu/ sai `sourceRoomCondition`, thiếu xác nhận, thiếu/ quá dài lý do → `400 VALIDATION_ERROR`) → kiểm tra phòng đích như cũ (+ `MAINTENANCE` → `ROOM_NOT_READY`) → phòng nguồn: `UNUSED_CONFIRMED` → `READY` (Standalone, không block) hoặc `INSPECTION` (Integrated hoặc bị block); `INSPECTION_REQUIRED` → `INSPECTION`; `USED` → `DIRTY`; `MAINTENANCE_REQUIRED` → `MAINTENANCE`; turnover nguồn +1, phòng đích `OCCUPIED`, turnover đích giữ nguyên → `RoomMoveHistory` ba field → đúng một `ROOM_MOVE` schema `1.1`. Một transaction.
- **Cancellation:** booking `CANCELLED`; nếu phòng `RESERVED` giữ cho chính booking → `READY`, bỏ holder, giữ `IsBlocked`, `TurnoverNo`; ngược lại không đổi phòng.
- **Mô phỏng:** chỉ Standalone; kiểm tra cặp (nguồn, đích) theo bảng §5.5 → điều kiện `READY` → áp dụng, ghi `SIMULATED`. Không gửi sang HotelOps.
- **Inbound:** như §5.7, thêm `MAINTENANCE`.

### 16.5 State-change classification

| Thay đổi | Category | Checkpoint |
| :--- | :--- | :--- |
| Migration `RoomStatusV2` | `persistence schema + business-data mutation (irreversible without restore)` | Backup trước; diễn tập trên database cô lập; post-code Human review |
| Room Move, Cancel, Simulation, Inbound | `business-data mutation` | Post-code Human review |
| Payload `ROOM_MOVE` schema `1.1` | `external contract` | Post-code Human review; AC `[IN]` BLOCKED |

### 16.6 Shared-contract impact

Outbound `schemaVersion` `1.0` → `1.1` (thêm field, `roomStatus` của `ROOM_MOVE` đổi nghĩa thành trạng thái phòng nguồn sau chuyển). Inbound tương thích ngược (`1.0` và `1.1`). HotelOps thật chưa chấp thuận (H-07, H-08 trong SPEC §10.4) — không gửi dữ liệu mô phỏng, không gửi `READY` như trạng thái đã xác nhận. Sync-back qua `/sdd-update --artifact=spec` khi HotelOps phản hồi.

### 16.7 Migration và rollback (thực thi SPEC §5.4)

1. Diễn tập trên database cô lập `BookingSimulatorDB_Test_<guid>`: test xUnit trong `Persistence/` tạo DB, migrate tới `AlignBookingEventsForInbound`, chèn phòng `AVAILABLE`, migrate tới `RoomStatusV2`, kiểm tra `DIRTY`, không thêm `READY`, trạng thái khác giữ nguyên; xóa DB sau test.
2. Diễn tập restore trên database cô lập: `BACKUP DATABASE ... WITH COPY_ONLY` → migrate → `RESTORE` sang tên mới → kiểm tra dữ liệu như trước migration → xóa.
3. Backup `BookingSimulatorDB` (`COPY_ONLY`, như T024), ghi đường dẫn file vào evidence.
4. Áp dụng lên `BookingSimulatorDB` (startup `MigrateAsync`); đếm phòng theo trạng thái trước/sau.
5. Rollback: restore backup bước 3 và chạy bản build v1.0.3.

Seed không ghi đè dữ liệu đang có (`EnsureSeededAsync` chỉ seed khi database rỗng); phòng `203` hiện có thành `DIRTY` như các phòng khác.

### 16.8 Testing và Consistency Map

| Nhóm | Component | Exact command | Evidence |
| :--- | :--- | :--- | :--- |
| REQ-098, REQ-114, REQ-116 | `RoomStatus`, `RoomBoardQuery`, `SeedData` | `dotnet test BookingSimulator.slnx -c Debug --nologo` | Tám trạng thái, hai số đếm, seed |
| REQ-016, REQ-022, REQ-033, REQ-089 | Booking handlers | như trên | Lỗi + message bảo trì (AC-056) |
| REQ-031..REQ-038, REQ-100..REQ-105 | `RoomMoveHandler`, `OutboundEventFactory` | như trên | Bốn nhánh × hai chế độ, turnover, một event, validation (AC-059..AC-065) |
| REQ-042, REQ-092 | `CancelBookingHandler` | như trên | AC-067 |
| REQ-070, REQ-108..REQ-111, REQ-115 | `SimulateRoomStatusHandler` | như trên | Bảng §5.5 (AC-057, AC-058) |
| REQ-096, REQ-107 | Inbound | như trên | `1.0`/`1.1`, `MAINTENANCE` (AC-066) |
| §5.4 | Migration | như trên (test SQL Server cô lập) | AC-055 |
| REQ-099, REQ-106, REQ-112, REQ-113 | Frontend | `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` | Vitest cho `todayIso`, lọc phòng, preview |
| Toàn luồng `[SA]` | — | `npm run test:e2e` | E2E cập nhật bước move có `sourceRoomCondition` |
| AC `[IN]` | — | — | **BLOCKED** đến khi có HotelOps thật |

Final verification: đủ chín exact command của Architecture Profile, evidence lưu `plans/reports/`; screenshot thật các màn bị ảnh hưởng.

### 16.9 Thứ tự

1. Domain + migration + seed + diễn tập database cô lập. 2. Usecase backend (move, cancel, guards, simulation, inbound, outbound). 3. Contract/controller. 4. Test backend. 5. Frontend. 6. Vitest + E2E. 7. Backup và áp dụng lên `BookingSimulatorDB`; chín command; screenshot; cập nhật `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`.

### 16.10 Risks

| # | Rủi ro | Mitigation |
| :--- | :--- | :--- |
| R8 | Dòng `AVAILABLE` còn sót làm EF đọc lỗi enum | UPDATE trong cùng migration, trước khi app đọc; kiểm chứng đếm sau migration |
| R9 | Migration không đảo ngược dữ liệu tự động | Backup bắt buộc; diễn tập restore trên database cô lập |
| R10 | HotelOps chưa chấp thuận schema `1.1` | Không tuyên bố tích hợp; AC `[IN]` BLOCKED; inbound giữ tương thích `1.0` |
| R11 | `PayloadJson` lịch sử còn chuỗi `AVAILABLE` | Không đổi: payload là bản ghi lịch sử dạng chuỗi, không map enum khi đọc; hiển thị nguyên văn |
| R12 | E2E đổi dữ liệu `BookingSimulatorDB` | Backup trước E2E như T024 |

### 16.11 Questions for Human reviewer

- **Q7 — Tạo migration:** dùng `dotnet ef migrations add RoomStatusV2` (tool `dotnet-ef` 10.0.15 đã có trong `dotnet-tools.json`), thêm câu UPDATE bằng tay vào `Up`; `Down` chỉ bỏ ba cột, không đảo dữ liệu. Đây là lệnh sinh code, không phải verification command. Xác nhận?
- **Q8 — Backup/restore:** dùng `sqlcmd` (`BACKUP DATABASE ... WITH COPY_ONLY`, `RESTORE DATABASE ... WITH MOVE`) như precedent T024; lệnh vận hành, không thêm vào Architecture Profile. Xác nhận?
- **Q9 — `maintenanceResolved`:** field tùy chọn trong request mô phỏng; chỉ bắt buộc cho `MAINTENANCE` → `READY`, bị bỏ qua ở chuyển trạng thái khác. Xác nhận?

**Changelog:** v2.0.0 (2026-12-06) — major, theo SPEC 2.0.0 (tám trạng thái, Room Move bốn nhánh, schema `1.1`, migration có backup). Mục 1–14 giữ nguyên trừ §4 `RoomMoveHistories`, §5.5, §7 trỏ sang §16.

---

## 17. Delta v3.0.0 (SPEC 3.0.0 — Booking Information)

Phạm vi đóng băng theo brief 2026-12-06 và HD-04/HD-05: chỉ thông tin booking, popup Reservation/Walk-in, giấy tờ khi nhận phòng, tài chính mô phỏng và migration cộng thêm. Không thêm màn hình, package, layer, bảng, login, CRM, thanh toán; không đổi 8 trạng thái phòng, 4 nhánh Room Move, schema `1.1`; không chạm HotelOps2; T001–T031 không thực thi lại. Bảng `RoomMoveHistories` không đổi.

### 17.1 Backend components

| File | Thay đổi tối thiểu | REQ |
| :--- | :--- | :--- |
| `Domain/Enums/BookingChannel.cs` (mới) | `WALK_UP_HOTLINE`, `BOOKING_COM`, `AGODA`, `COMPANY`, `ZALO_FACEBOOK`, `OTHER`, `DIRECT_WALK_IN`; lưu chuỗi | REQ-119 |
| `Domain/Entities/Booking.cs` | Thêm `GuestPhone`, `GuestEmail`, `GuestIdNumber`, `AdultCount`, `ChildCount`, `BookingChannel`, `OtaReference`, `ExpectedArrivalTime`, `ExpectedDepartureTime` (`TimeOnly?`), `NightlyRate`, `ExpectedTotal`, `DepositAmount` (`decimal?`), `ActualCheckInAt` (`DateTime?` UTC). `Create(...)` nhận gói thông tin; `CheckIn(now)` ghi `ActualCheckInAt`; `RecordGuestId(id)` chỉ ghi khi chưa có. `GuestCount` luôn = tổng | REQ-117..REQ-129, REQ-131 |
| `UseCase/Bookings/BookingGuestInfo.cs` (mới) | Record dữ liệu khách/kênh/tài chính đã chuẩn hóa + `BookingInputValidator` (trim, độ dài, định dạng điện thoại/email/giấy tờ, kênh ↔ OTA, giờ `HH:mm`, cọc) — một nơi dùng cho Reservation và Walk-in, ném `DomainRuleException(VALIDATION_ERROR)` nêu tên trường, không echo giá trị | REQ-117..REQ-124, REQ-127, REQ-128, NFR-019 |
| `UseCase/Ports/IRoomRateProvider.cs` (mới) + `Infra/Configuration/RoomRateOptions.cs` (mới) | Đơn giá theo mã loại phòng từ section `RoomRates` của `appsettings.json` (STD 500000, SUP 750000, DLX 1000000), `decimal`; thiếu → `ROOM_RATE_NOT_CONFIGURED` | REQ-125, REQ-126, §5.6 |
| `UseCase/Bookings/CreateReservationHandler.cs` | Dùng validator; kiểm tra chi nhánh/loại phòng khớp phòng; tính `nights`, giá, tổng; kiểm cọc ≤ tổng; lưu mọi trường; giữ thứ tự kiểm tra cũ (phòng, block, sức chứa, overlap) | REQ-008, REQ-012, REQ-117..REQ-128, REQ-134 |
| `UseCase/Bookings/WalkInHandler.cs` | Ngày nhận = `LocalTime.TodayLocal`; bắt buộc giấy tờ (`GUEST_ID_REQUIRED`); không giờ đến; `bookingChannel = DIRECT_WALK_IN`; `ActualCheckInAt = now`; vẫn một transaction | REQ-021, REQ-129, REQ-130 |
| `UseCase/Bookings/CheckInHandler.cs` | Nhận `guestIdNumber?` và `guestPhone?`; thứ tự lỗi: trạng thái booking → phòng/block → ngày → giấy tờ → điện thoại; lưu giá trị còn thiếu + check-in cùng transaction; không ghi đè giá trị có sẵn, không bắt nhập lại; idempotent cho `IN_HOUSE` | REQ-015, REQ-020, REQ-131, REQ-132 |
| `UseCase/Rooms/RoomAvailabilityQuery.cs` (mới) | Danh mục chi nhánh/loại phòng từ bảng `Rooms`; phòng khả dụng theo chi nhánh, loại, ngày, số khách, `mode` (RESERVATION theo REQ-099, WALK_IN chỉ `READY` không block không giữ), loại phòng bị overlap/vượt sức chứa; kèm `nightlyRate`, `nights`, `expectedTotal` | REQ-099, REQ-133 |
| `UseCase/Bookings/RoomMoveHandler.cs`, `CancelBookingHandler.cs`, `CheckOutHandler.cs` | Không đổi hành vi; chỉ test chứng minh dữ liệu khách/giá không đổi | REQ-135 |
| `UseCase/Bookings/BookingQuery.cs` + `Interface/Contracts/BookingContracts.cs` | Request: `CreateReservationRequest`, `WalkInRequest` thêm trường mới (bỏ nhận `guestCount`/ngày nhận walk-in từ client; `guestCount` nếu gửi phải bằng tổng); `CheckInRequest { GuestIdNumber?, GuestPhone? }` (body tùy chọn); response chi tiết thêm trường mới, `guestIdMasked` + `hasGuestId`, không bao giờ trả số đầy đủ; booking cũ trả `null`, `adultCount = guestCount`; danh sách giữ thông tin cốt lõi | REQ-136, REQ-138, AS-18 |
| `Interface/Controllers/RoomsController.cs` | `GET api/rooms/catalog`, `GET api/rooms/availability` | REQ-133 |
| `Interface/Controllers/BookingsController.cs` | Check-in nhận body tùy chọn; `@ears` mới | REQ-131 |
| `Shared/Errors/ErrorCodes.cs` + `ErrorHandlingMiddleware` | Thêm `GUEST_ID_REQUIRED` (400), `ROOM_RATE_NOT_CONFIGURED` (422) | §6.2 |
| `UseCase/Integration/OutboundEventFactory.cs` | Không đổi; test khẳng định payload không chứa trường mới | REQ-137 |
| Logging | Không log giấy tờ/điện thoại/email; thông báo lỗi chỉ nêu tên trường | NFR-018 |
| `Infra/Persistence/Configurations/BookingConfiguration.cs` | `GuestPhone` 20, `GuestEmail` 254, `GuestIdNumber` 30, `OtaReference` 50, `BookingChannel` 20 (chuỗi), `NightlyRate`/`ExpectedTotal`/`DepositAmount` `decimal(18,2)`, giờ `time`, `AdultCount`/`ChildCount` `int`, `ActualCheckInAt` `datetime2`; `GuestName` giữ 120 | REQ-143 |
| `Infra/Persistence/Migrations/<timestamp>_BookingInformation.cs` (mới) | Thêm 13 cột; backfill `AdultCount = GuestCount`, `ChildCount = 0`; cột khác để `NULL`; `Down` chỉ bỏ cột | REQ-136, REQ-143, §5.7 |
| `appsettings.json` | Section `RoomRates` (cấu hình, không bí mật) | REQ-125 |

Các thông tin REQ-117..REQ-128 phải qua cùng validator ở mọi đường tạo booking; không có truy cập DB từ controller.

### 17.2 Frontend components

| File | Thay đổi tối thiểu | REQ |
| :--- | :--- | :--- |
| `web/src/lib/booking-validation.ts` (mới) | Cùng bộ quy tắc với backend (trim, độ dài, điện thoại, email, giấy tờ, OTA, `HH:mm`, cọc, sức chứa); hàm thuần dùng cho cả hai popup và hộp thoại giấy tờ | NFR-019 |
| `web/src/lib/api-client.ts`, `labels.ts` | Type `BookingChannel`, request/response mới, `getRoomCatalog`, `getAvailableRooms`; nhãn kênh; `formatVnd`; `todayIso()` giữ `Asia/Ho_Chi_Minh` | REQ-139..REQ-142 |
| `web/src/components/BookingFormModal.tsx` | Thiết kế lại theo năm nhóm cho cả Reservation và Walk-in (một component, hai chế độ): chi nhánh → loại phòng → phòng từ API, prefill từ Room Board, lọc lại khi đổi ngày/khách, thông báo không có phòng, mã OTA chỉ cho Booking.com/Agoda và xóa khi đổi kênh, số đêm/giá/tổng chỉ đọc từ backend, lỗi dưới từng trường, loading, chặn gửi trùng, giữ dữ liệu khi lỗi; rộng ~900px, hai cột desktop/một cột mobile, thân cuộn | REQ-139..REQ-141 |
| `web/src/components/GuestIdDialog.tsx` (mới, dùng `Modal.tsx`) | Hộp thoại bổ sung CCCD/hộ chiếu và/hoặc số điện thoại còn thiếu (chỉ hiện ô còn thiếu) khi nhận phòng; gửi cùng request check-in | REQ-131 |
| `web/src/pages/RoomBoardPage.tsx`, `BookingsPage.tsx`, `components/BookingDetailDrawer.tsx` | Mọi nút "Nhận phòng" dùng chung luồng: nếu booking biết là thiếu giấy tờ (`hasGuestId = false`) hoặc điện thoại (`guestPhone = null`), hoặc backend trả `GUEST_ID_REQUIRED` / `VALIDATION_ERROR` tên `guestPhone`, thì mở `GuestIdDialog`; đã đủ thì nhận phòng ngay, không hỏi lại; Drawer hiển thị năm nhóm, tài chính gắn "mô phỏng", giấy tờ đã che, "Chưa có thông tin"; bảng Bookings giữ thông tin cốt lõi | REQ-131, REQ-138 |

Không thêm trang, route hay package.

### 17.3 Data model

Chỉ bảng `Bookings` thêm 13 cột (SPEC §5.7); không bảng mới; `GuestCount` giữ làm tổng.

### 17.4 Data flow

- **Reservation:** validate → phòng tồn tại, đúng chi nhánh/loại → block/trạng thái/sức chứa/overlap như cũ → giá từ cấu hình → cọc ≤ tổng → lưu booking + event `RESERVATION` (payload không đổi). Một transaction.
- **Walk-in:** validate (có giấy tờ) → phòng `READY` không block → tạo booking `IN_HOUSE` + `ActualCheckInAt` + sự kiện → phòng `OCCUPIED`. Một transaction.
- **Check-in:** điều kiện cũ → giấy tờ (có sẵn hoặc trong request) → lưu giấy tờ + check-in cùng transaction; lỗi thì không lưu gì.
- **Room Move / Cancel / Check-out:** không chạm trường mới.
- **Availability:** truy vấn chỉ đọc; backend vẫn kiểm tra lại khi gửi.

### 17.5 State-change classification

| Thay đổi | Category | Checkpoint |
| :--- | :--- | :--- |
| Migration `BookingInformation` | `persistence schema + business-data mutation` | **Human Migration Gate**: diễn tập trên DB cô lập, báo cáo, dừng; sau duyệt mới backup `COPY_ONLY` + `CHECKSUM`, `RESTORE VERIFYONLY`, áp dụng; post-code Human review |
| Contract Reservation/Walk-in/Check-in/Booking (breaking) | `public API contract` | Post-code Human review |
| Dữ liệu cá nhân (giấy tờ, điện thoại, email) | `personal data` | Không log, không gửi HotelOps, che khi hiển thị; chỉ dữ liệu giả trong test/ảnh |
| Payload gửi HotelOps | `external contract` — **không đổi** | Test khẳng định |

### 17.6 Shared-contract impact

Outbound `schemaVersion` `1.1` và các `eventType` không đổi; không trường mới. Inbound không đổi. API nội bộ Simulator↔frontend có breaking change có chủ ý (RR-09); frontend cập nhật cùng phiên bản. AC `[IN]` vẫn BLOCKED.

### 17.7 Migration và rollback (thực thi SPEC §5.7)

1. Tạo migration bằng `dotnet tool run dotnet-ef migrations add BookingInformation` (sinh code, không phải verification command), thêm backfill bằng tay vào `Up`.
2. Diễn tập trên DB cô lập `BookingSimulatorDB_Test_<guid>` (test xUnit tạo DB): migrate tới `RoomStatusV2`, chèn booking cũ, migrate tới `BookingInformation`, kiểm tra số dòng, `AdultCount = GuestCount`, `ChildCount = 0`, cột mới rỗng; backup `COPY_ONLY` → migrate → restore sang tên mới → dữ liệu như trước; xóa DB.
3. **Dừng ở Human Migration Gate**: dừng API cổng 5220 trước; báo cáo thay đổi schema, tác động dữ liệu, evidence diễn tập.
4. Sau duyệt: backup `BookingSimulatorDB` (`sqlcmd`, `COPY_ONLY`, `CHECKSUM`), `RESTORE VERIFYONLY`, áp bằng `dotnet tool run dotnet-ef database update` (như T031, không khởi động API tự migrate), đếm bảng trước/sau.
5. Rollback: dừng API → restore backup bước 4; chạy build trước v3.0.0 (không có sẵn build rời — dựa vào zip snapshot, xem T031).

### 17.8 Testing và Consistency Map

| Nhóm | Component | Exact command | Evidence |
| :--- | :--- | :--- | :--- |
| REQ-117..REQ-128 | Validator, `CreateReservationHandler` | `dotnet test BookingSimulator.slnx -c Debug --nologo` | AC-073..AC-079 |
| REQ-129, REQ-130 | `WalkInHandler` | như trên | AC-080, AC-081 |
| REQ-131, REQ-132 | `CheckInHandler` (mọi đường), legacy | như trên | AC-082..AC-084 |
| REQ-133, REQ-134 | `RoomAvailabilityQuery` | như trên | AC-079, AC-087 |
| REQ-135 | Room Move, Cancel, Check-out | như trên | AC-085 |
| REQ-137, NFR-018 | `OutboundEventFactory`, log | như trên | AC-086 |
| REQ-143, §5.7 | Migration | như trên (SQL Server cô lập) | AC-091 |
| REQ-138..REQ-142, NFR-019 | Frontend (validation, popup, drawer) | `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` | AC-088..AC-090 |
| Toàn luồng `[SA]` | E2E trên DB cô lập | `npm run test:e2e` | Cập nhật E2E cho trường bắt buộc mới |
| AC `[IN]` | — | — | **BLOCKED** |

Final verification: chín exact command của Architecture Profile; evidence `plans/reports/`; screenshot Reservation, Walk-in, Booking Detail, lỗi validation, OTA, desktop và mobile (dữ liệu giả, DB cô lập).

### 17.9 Thứ tự

1. Domain + validator + rate + migration + diễn tập DB cô lập. 2. Handler (reservation, walk-in, check-in) + availability + contract + controller. 3. Test backend. **Human Migration Gate** (có thể chạy song song với frontend vì không cần áp lên DB thật). 4. Frontend (validation, popup, check-in dialog, drawer). 5. Vitest + E2E trên DB cô lập. 6. Sau duyệt gate: áp migration thật; chín command; screenshot; cập nhật `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; post-code review.

### 17.10 Risks

| # | Rủi ro | Mitigation |
| :--- | :--- | :--- |
| R13 | Migration thêm cột vào bảng có dữ liệu thật | Gate, backup kiểm chứng, rollback bằng restore |
| R14 | Dữ liệu cá nhân bị log hoặc rò vào payload | Validator không echo giá trị; test payload và log; che giá trị ở response |
| R15 | Client/E2E cũ thiếu trường bắt buộc | Cập nhật frontend/E2E cùng phiên bản (RR-09) |
| R16 | Lệch quy tắc validation giữa frontend và backend | Backend là nguồn quyết định; test từng quy tắc ở cả hai lớp |
| R17 | Race khi check-in kèm lưu giấy tờ | Chạy trong `ExecuteSerializableAsync` như cũ |

### 17.11 Quyết định thiết kế cần Human xác nhận khi duyệt PLAN

- **Q10 — Đơn giá:** đặt trong `appsettings.json` section `RoomRates` (không phải DB, không hard-code frontend). Xác nhận?
- **Q11 — Truy vấn:** thêm `GET api/rooms/catalog` và `GET api/rooms/availability` trong `RoomsController` hiện có; không thêm controller. Xác nhận?
- **Q12 — Check-in:** `POST api/bookings/{code}/check-in` nhận body tùy chọn `{ guestIdNumber }`; client cũ không gửi body vẫn chạy khi booking đã có giấy tờ. Xác nhận?
- **Q13 — Component:** thêm `GuestIdDialog.tsx`, `booking-validation.ts` (frontend) và `BookingGuestInfo.cs` (backend) — không thêm trang hay package. Xác nhận?

**Changelog:** v3.0.0 (2026-12-06) — major, theo SPEC 3.0.0. Mục 1–16 giữ nguyên; §17 là delta. Cùng ngày, theo HD-06 (SPEC 3.0.1): §17.1 `CheckInHandler`, `BookingContracts` và §17.2 `GuestIdDialog`, `RoomBoardPage` mở rộng để bổ sung số điện thoại còn thiếu khi nhận phòng; không đổi component, file hay migration.

---

## 18. Delta v3.1.0 (SPEC 3.1.0 — vệ sinh/bảo trì độc lập, nhãn, lý do chuyển phòng, yêu cầu hỗ trợ khách)

Delta tối thiểu trên PLAN v3.0.0, chia **bốn đợt độc lập** A → B → C → D. Mỗi đợt kết thúc bằng một **Human Checkpoint**: Project Owner tự thao tác trên localhost (backend + `web`) và duyệt trước khi bắt đầu đợt sau. Không phục hồi v4; giữ tám `Room.Status`, bố cục, quy trình và chức năng v3 ngoài delta; không đổi integration contract; không sửa HotelOps2.

### 18.0 Xác minh source frontend (vị trí lịch sử yêu cầu theo phòng)

Đã đọc source thật: `RoomBoardPage.tsx` **không có** panel chi tiết phòng — chỉ có `RoomTile` với nút hành động nhanh (điều hướng sang `/bookings?...`) và `ConfirmDialog`. `BookingDetailDrawer` chỉ được mở từ `BookingsPage` (`?booking=`). Vì vậy REQ-178 không thể dựa vào "panel chi tiết phòng" như SPEC AS-28 giả định. **Đề xuất nhỏ nhất:** thêm nút "Yêu cầu hỗ trợ" trên `RoomTile` mở một `Modal` hiện có (`components/Modal.tsx`) liệt kê lịch sử theo phòng (chỉ đọc + link mở booking); không thêm route, sidebar hay màn hình. Đây là cách triển khai REQ-177/REQ-178 trong phạm vi SPEC; nếu Human muốn vị trí khác thì quyết định ở Q14.

### 18.1 Đợt A — Thu gọn nhãn (không DB/API)

| Việc | File |
| :--- | :--- |
| `DIRTY` → "Cần dọn dẹp"; `USED` → "Cần vệ sinh lại"; bỏ badge "Đón khách được"/"Chưa đón khách"; READY chỉ "Sẵn sàng" (+ "Khóa" nếu block) | `web/src/lib/labels.ts`, `web/src/pages/RoomBoardPage.tsx`, `web/src/components/BookingDetailDrawer.tsx`, `web/src/components/StatusBadge.tsx` |
| Soát bộ đếm "sẵn sàng đón khách" (`StatusCounts`) có trùng số đếm theo trạng thái không; bỏ khỏi UI nếu trùng, ghi kết quả vào evidence; giữ `isReadyForGuest`/`readyForGuest` ở backend | `RoomBoardPage.tsx` (không sửa `RoomBoardQuery.cs`) |
| Test | `web/src/lib/labels.test.ts` cập nhật; Vitest cho badge; Playwright cập nhật `room-turnover-loop.spec.ts` nếu assert nhãn cũ |

REQ-160..163; AC-092, AC-093.

### 18.2 Đợt B — Lý do chuyển phòng nhanh (không DB/API)

Chỉ `BookingDetailDrawer.tsx` (+ helper trong `web/src/lib/` nếu cần): ô chọn lý do nhanh "Khách cảm thấy phòng không sạch", chọn sẵn `USED` nhưng đổi được, ghép chuỗi `<lý do>` hoặc `<lý do>: <ghi chú>` ≤ 500 ký tự vào `reason` hiện có (`MOVE_REASON_MAX_LENGTH`), `MAINTENANCE_REQUIRED` vẫn cần ghi chú riêng. Backend `RoomMoveHandler` **không đổi** ở đợt này. Test: `BookingDetailDrawer.test.ts`, Playwright cho đường chuyển phòng. REQ-166, REQ-167; AC-094, AC-095.

### 18.3 Đợt C — Vệ sinh và bảo trì độc lập

**Backend**

| Component | Thay đổi |
| :--- | :--- |
| `Domain/Enums/HousekeepingStep.cs` (mới) | `DIRTY`, `CLEANING`, `INSPECTION`, `CLEAN` |
| `Domain/Entities/Room.cs` | Thêm `HousekeepingStep? HousekeepingStep`; phương thức thuần Domain: `EnterMaintenance(step)`, `ApplyHousekeepingStep(step)`, `CompleteMaintenance(recleanRequired, canBeReady)`; **rà soát từng đường đổi `Status`** để giữ bất biến REQ-145: `Reserve`, `Occupy`, `ReleaseDirty`, `ReleaseReservation`, `ReleaseAfterMove`, `ApplySimulatedStatus`, `ApplyHotelOpsStatus`, `ResetFrom` — mọi đường rời `MAINTENANCE` hoặc không vào `MAINTENANCE` đặt step null; mọi đường vào `MAINTENANCE` đặt step theo REQ-146/147/§5.9 |
| `UseCase/Simulation/SimulateRoomStatusHandler.cs` | Đích `MAINTENANCE` lưu step theo REQ-146; thu hẹp nguồn `MAINTENANCE` theo REQ-158 (`READY` → `READY_CONDITION_NOT_MET` nếu step ≠ `CLEAN`/block; chỉ `OUT_OF_SERVICE` hoặc `maintenanceResolved=true` với đích tương đương lựa chọn REQ-152..155); các nguồn khác giữ nguyên bảng v3 |
| `UseCase/Simulation/SimulateHousekeepingStepHandler.cs` (mới) | REQ-149..151: chuyển bước theo bảng SPEC §5.5, chỉ `STANDALONE`, chỉ phòng `MAINTENANCE`, không `OCCUPIED`; ghi `SIMULATED` + bản ghi như REQ-070 |
| `UseCase/Simulation/CompleteMaintenanceHandler.cs` (mới) | REQ-152..157: `recleanRequired` bắt buộc boolean; bảng kết quả SPEC §5.5; guard block/occupancy/booking, `turnoverNo` không đổi |
| `UseCase/Bookings/RoomMoveHandler.cs` | `MAINTENANCE_REQUIRED` → `EnterMaintenance(DIRTY)` (REQ-147); ba nhánh còn lại không đổi |
| `UseCase/Integration/ApplyInboundRoomStatusHandler.cs` | Áp bảng §5.9 sau khi các kiểm tra hiện có (stale, duplicate, conflict, READY) qua; `MAINTENANCE` lặp lại giữ step; không đổi `Validate()` hay contract |
| `Interface/Controllers/SimulationController.cs`, `Interface/Contracts/*` | Thêm hai route `POST /api/simulation/housekeeping-step` và `POST /api/simulation/complete-maintenance` (DTO `roomCode`, `housekeepingStep` / `recleanRequired`); thêm `housekeepingStep` vào response phòng (`RoomBoardContracts`) và `RoomBoardQuery` |
| `Infra/Persistence/Configurations/RoomConfiguration.cs` + migration | Một cột nullable, lưu dạng chuỗi như `Status`; không backfill (REQ-148) |

**Frontend**: `labels.ts` (nhãn bước), `RoomBoardPage.tsx` (dòng phụ theo REQ-164), `IntegrationDataPage.tsx` (thay ô tick `maintenanceResolved` bằng popup hai radio không chọn sẵn; thêm điều khiển mô phỏng bước vệ sinh cho phòng `MAINTENANCE`; giữ nguyên mọi thao tác mô phỏng v3 khác; gọi API mới, không dùng API cũ để thoát bảo trì), `api-client.ts`, helper `needsMaintenanceResolved` cập nhật.

**Migration (SPEC §5.8, Human Migration Gate):** (1) sinh migration trong repo nhưng **không áp lên `BookingSimulatorDB`**; (2) `COPY_ONLY` + `CHECKSUM` backup, `RESTORE VERIFYONLY`; (3) khôi phục vào DB cô lập, áp migration, kiểm số phòng theo trạng thái/`turnoverNo`/`isBlocked`/booking/sự kiện trước–sau; (4) dừng, trình evidence, chờ Human duyệt bằng văn bản mới áp lên DB thật; rollback bằng restore backup. Không reset DB.

**Test:** xUnit `Simulation/` (bảng bước vệ sinh, hoàn thành bảo trì: A/B/C/D + kiểm tra không đạt AC-096..AC-100, API cũ AC-104, guard AC-105, INTEGRATED AC-106), test bất biến cho từng đường đổi `Status` (AC-103), `Integration/` cho bảng §5.9, `Persistence/` cho migration (AC-107), `Bookings/` cho Room Move `MAINTENANCE_REQUIRED`; Vitest cho popup/helper; Playwright E2E mới `web/e2e/housekeeping-maintenance.spec.ts` chạy các kịch bản A, B, C, D và kiểm tra không đạt trên trình duyệt.

REQ-144..159, 164, 165; AC-096..AC-108.

### 18.4 Đợt D — Yêu cầu hỗ trợ khách

| Component | Thay đổi |
| :--- | :--- |
| `Domain/Entities/GuestRequest.cs`, `Domain/Enums/GuestRequestType.cs`, `GuestRequestStatus.cs` (mới) | REQ-168; bảng chuyển trạng thái SPEC AS-22 (gồm `RECEIVED`→`COMPLETED`) nằm ở Domain |
| `UseCase/Ports/IGuestRequestRepository.cs` (mới), `Infra/Persistence/Repositories/GuestRequestRepository.cs`, `Configurations/GuestRequestConfiguration.cs`, `BookingSimulatorDbContext.cs`, migration | Bảng mới + khóa ngoại tới booking và phòng; không đổi bảng cũ |
| `UseCase/GuestRequests/` (mới): `CreateGuestRequestHandler`, `UpdateGuestRequestStatusHandler`, `GuestRequestQuery` | REQ-169..177; chỉ `STANDALONE` cho ghi; không chạm `Room`/`Booking`/`BookingEvent` (REQ-174) |
| `Interface/Controllers/GuestRequestsController.cs` (mới), `Interface/Contracts/GuestRequestContracts.cs` | `POST /api/bookings/{bookingCode}/guest-requests`, `GET` theo booking, `GET /api/rooms/{roomCode}/guest-requests`, `POST /api/guest-requests/{requestId}/status` |
| `Shared/Errors/` (ErrorCodes và ánh xạ HTTP status hiện có) | `GUEST_REQUEST_NOT_FOUND` 404, `GUEST_REQUEST_STATE_INVALID` 409 |
| `Infra/Persistence/SimulationResetStore.cs`, `UseCase/Simulation/ResetSimulationHandler.cs` | Xóa `GuestRequest` trong Reset, thêm số bản ghi vào preview (REQ-179) |

**Frontend:** `GuestRequestPanel` (mới, trong `BookingDetailDrawer`: form tạo, lịch sử theo booking, nút chuyển trạng thái), `GuestRequestHistoryModal` (mới, mở từ nút trên `RoomTile` — §18.0), cập nhật `api-client.ts`, `labels.ts`, `SettingsPanel.tsx` (hiển thị phạm vi reset).

**Migration:** cùng quy trình Human Migration Gate như đợt C (backup, diễn tập DB cô lập, chờ duyệt, rollback bằng restore).

**Test:** xUnit `GuestRequests/` (tạo/validate/vòng đời/INTEGRATED/không đổi trạng thái phòng/giữ `roomId` sau chuyển phòng/Reset), `Persistence/`; Vitest cho panel; Playwright `web/e2e/guest-requests.spec.ts` (tạo, xử lý, chuyển phòng rồi xem lại theo booking và theo phòng, Reset).

REQ-168..181; AC-109..AC-117 (AC-117 `BLOCKED`).

### 18.5 Data flow, state-change, shared-contract

- **State-change:** đợt A, B — UI only. Đợt C — persistence schema (1 cột nullable), room state transition, business state; đợt D — persistence schema (1 bảng), business state (Reset mở rộng). Cả hai đợt cần Human Migration Gate riêng.
- **Shared-contract:** integration contract §10 **không đổi**. API nội bộ: thêm field `housekeepingStep` vào response phòng, thêm bốn endpoint mới ở C/D, hai mã lỗi mới, thu hẹp API mô phỏng cũ từ `MAINTENANCE` (AS-24, frontend cập nhật cùng đợt C).
- **Data flow C:** UI popup → `complete-maintenance` → `CompleteMaintenanceHandler` → `Room` (miền) → `UnitOfWork`; mô phỏng bước → `SimulateHousekeepingStepHandler`; inbound → handler hiện có + bảng §5.9.

### 18.6 Consistency Map (delta)

| Thay đổi | Nơi phải đồng bộ |
| :--- | :--- |
| `housekeepingStep` | `Room.cs`, 4 handler (Simulate, RoomMove, Inbound, CompleteMaintenance), `RoomBoardQuery`/contracts, `labels.ts`, `RoomBoardPage`, `IntegrationDataPage`, `ResetFrom` |
| Nhãn `DIRTY`/`USED` | `labels.ts`, `RoomBoardPage`, `BookingDetailDrawer`, test nhãn |
| `GuestRequest` | domain, repository, DbContext, reset store/handler, controller, `api-client`, `BookingDetailDrawer`, `RoomBoardPage` |
| Tài liệu | `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`, `.sdd/README.md` sau khi hoàn tất từng đợt |

**Ánh xạ REQ → đợt → task dự kiến → bằng chứng:**

| REQ | Đợt / component | Task dự kiến | Bằng chứng (command profile + trace) | Post-code review |
| :--- | :--- | :--- | :--- | :--- |
| REQ-160..163 | A — §18.1 | T-A | `npm` ×5, `/sdd-trace`, `/sdd-sync` | Có (UI contract) |
| REQ-166, 167 | B — §18.2 | T-B | `npm` ×5, `dotnet test` hồi quy, `/sdd-trace` | Có |
| REQ-144..158 | C — §18.3 backend | T-C1 (domain + migration), T-C2 (handlers) | `dotnet build`, `dotnet test`, backup/diễn tập, `/sdd-trace` | Có (schema, contract) |
| REQ-159 | C — inbound handler, bảng §5.9 | T-C2 | `dotnet test` (`Integration/`) | Có |
| REQ-164, 165 | C — §18.3 frontend | T-C3 | `npm` ×5 + E2E | Có |
| REQ-168..177, 179..181 | D — §18.4 backend | T-D1 (domain + migration), T-D2 (use case + API) | `dotnet build`, `dotnet test`, backup/diễn tập | Có |
| REQ-177, 178 | D — §18.4 frontend | T-D3 | `npm` ×5 + E2E | Có |
| REQ-180 | D — không gửi HotelOps, BL-02 `BLOCKED` | T-D2 (test không tạo `BookingEvent`) | `dotnet test` | Có |

### 18.7 Thứ tự và Human Checkpoint

| Đợt | Phụ thuộc | Verification (exact command, profile) | Human Checkpoint (localhost) |
| :--- | :--- | :--- | :--- |
| A | — | `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build`, `npm run test:e2e` (trong `web/`) | Project Owner mở Room Board/Bookings: nhãn đúng, không badge trùng, bố cục v3 nguyên vẹn (AC-092, AC-093) |
| B | A duyệt | Như A + `dotnet test BookingSimulator.slnx -c Debug --nologo` (hồi quy `RoomMoveHandler`) | Chuyển phòng với lý do nhanh, bốn nhánh cũ vẫn đúng (AC-094, AC-095) |
| C | B duyệt; migration cần Gate | `dotnet build BookingSimulator.slnx -c Debug --nologo`, `dotnet test BookingSimulator.slnx -c Debug --nologo`, bốn lệnh `npm` + `npm run test:e2e` | Tự chạy kịch bản A/B/C/D và kiểm tra không đạt trên trình duyệt; thao tác mô phỏng v3 còn nguyên; duyệt evidence migration trước khi áp lên DB thật (AC-096..AC-108) |
| D | C duyệt; migration cần Gate | Như C | Tạo/xử lý yêu cầu, chuyển phòng rồi xem lịch sử theo booking và theo phòng, Reset (AC-109..AC-116); BL-02 ghi `BLOCKED` |

Mỗi đợt dừng cho Human duyệt; không tự chuyển đợt. Khi `dotnet test` cũ pass vẫn không đủ — mỗi đợt phải có test mới đúng phạm vi và kịch bản trình duyệt (§18.3, §18.4, E2E).

### 18.8 Risks

| ID | Rủi ro | Giảm thiểu |
| :--- | :--- | :--- |
| R18 | Bỏ sót một đường đổi `Room.Status` làm `housekeepingStep` sai | Rà soát danh sách ở §18.3, test bất biến từng đường (AC-103) |
| R19 | API mô phỏng cũ bị thu hẹp làm hỏng thao tác frontend hiện có | Cập nhật `IntegrationDataPage` cùng đợt C, E2E bao phủ mọi thao tác mô phỏng v3 (AC-108) |
| R20 | Inbound đè mất `housekeepingStep` | Bảng §5.9 + test inbound lặp lại (AC-106) |
| R21 | Migration trên DB thật | Backup, diễn tập DB cô lập, Gate, rollback bằng restore |
| R22 | Số đếm "sẵn sàng đón khách" bị bỏ nhầm khi không trùng | Soát và ghi evidence trước khi bỏ (AC-093) |

### 18.9 Questions for Human reviewer

- **Q14:** Chấp nhận vị trí lịch sử yêu cầu theo phòng là nút "Yêu cầu hỗ trợ" trên `RoomTile` mở `Modal` chỉ đọc (§18.0)?
- **Q15:** Chấp nhận tên route nội bộ mới: `POST /api/simulation/housekeeping-step`, `POST /api/simulation/complete-maintenance`, `POST /api/bookings/{bookingCode}/guest-requests`, `GET /api/bookings/{bookingCode}/guest-requests`, `GET /api/rooms/{roomCode}/guest-requests`, `POST /api/guest-requests/{requestId}/status`?

### 18.10 Delta v3.2.0 (SPEC 3.2.0 — trang chi tiết booking, bốn tình trạng phòng nguồn, thanh bên thu gọn)

Chỉ frontend; không đổi API, payload, database, integration contract; không migration. Thay thế phần giao diện của §18.2 (ô tick lý do nhanh) và việc dùng `BookingDetailDrawer` như ngăn trượt ở §18.0, §18.5.

| Thành phần | Thay đổi | REQ |
| :--- | :--- | :--- |
| `web/src/pages/BookingDetailPage.tsx` (mới) | Route `/bookings/:bookingCode`; `PageHeader` có liên kết "Danh sách booking"; `?action=move` mở sẵn form chuyển phòng; vùng `region` có tên `Booking <mã>` | REQ-182 |
| `web/src/components/BookingDetailDrawer.tsx` | Giữ tên file để hạn chế churn; xuất `BookingDetailBody` (không còn `Modal`); lưới hai cột `lg:grid-cols-[3fr_2fr]`: trái thông tin, phải (sticky) thao tác + `MovePanel` rồi `History`; dưới 1024px một cột | REQ-045, REQ-182 |
| `MovePanel` | `MoveChoice` ∈ `UNUSED`/`USED`/`UNCLEAN`/`MAINTENANCE` ánh xạ `UNUSED_CONFIRMED`/`USED`/`USED`/`MAINTENANCE_REQUIRED`, mặc định `USED`; `UNCLEAN` ghép `reason` = `Khách thấy phòng không sạch[: ghi chú]` (`composeMoveReason`); `unusedConfirmed = (condition === UNUSED_CONFIRMED)`; chặn >500 ký tự; `MAINTENANCE` bắt buộc ghi chú | REQ-166, REQ-167 |
| `web/src/lib/labels.ts` | `UNUSED_CONFIRMED` "Khách chưa sử dụng phòng", `USED` "Khách đã sử dụng phòng", `MAINTENANCE_REQUIRED` "Phòng cần bảo trì"; `INSPECTION_REQUIRED` "Cần kiểm tra" giữ cho lịch sử cũ | REQ-161 |
| `BookingsPage.tsx`, `RoomBoardPage.tsx`, `App.tsx` | Bỏ ngăn trượt và highlight chọn dòng; mở booking bằng `navigate('/bookings/<mã>')`; nút chuyển phòng ở Room Board dẫn tới `?action=move`; `/bookings?booking=<mã>[&action=move]` chuyển hướng `replace` sang route mới | REQ-182 |
| `web/src/components/AppLayout.tsx` | Trạng thái `collapsed` lưu `localStorage` (khóa `booking-simulator.sidebar-collapsed`, bọc `try/catch`); cột lưới 232px ↔ 64px; nhãn dùng `sr-only` và `title`; `ModeIndicator compact`; nút bật/tắt `aria-expanded`; chỉ từ `lg` trở lên | REQ-183, REQ-184 |

**Kiểm thử:** `BookingDetailDrawer.test.ts` (`composeMoveReason`, `moveFormError`), E2E `booking-information.spec.ts` và `room-turnover-loop.spec.ts` dùng `getByRole('region', { name: /^Booking BK-/ })` và radio bốn lựa chọn (AC-094, AC-095, AC-118). **Khoảng trống:** AC-119 (bố cục hai cột) và AC-120 (thanh bên) chưa có test tự động — bổ sung E2E hoặc Human nghiệm thu thủ công. Lệnh: `npm run typecheck`, `lint`, `test`, `build`, `test:e2e` tại `web/` (DB cô lập).

**Consistency map:** REQ-166, 167 → `MovePanel`, `labels.ts` → AC-094, 095; REQ-182 → `BookingDetailPage`, `BookingsPage`, `RoomBoardPage`, `App.tsx` → AC-118, 119; REQ-183, REQ-184 → `AppLayout` → AC-120. **Thứ tự:** thuộc đợt B (không Gate). **Rủi ro R23:** liên kết/E2E cũ trỏ tới hộp thoại booking — giảm thiểu bằng chuyển hướng tương thích và cập nhật E2E.

## 19. Delta v3.3.0 (SPEC 3.3.0 — tích hợp HotelOps qua API thực tế)

Thay §5.7, §5.8 (retry) và phần outbound client ở `INTEGRATED`. Giữ monolith và binding hiện có; không thêm package ngoài `UserSecretsId` của SDK. Quyết định: `hotelops-integration-delta.md`.

| Layer | Thành phần | Trách nhiệm | REQ |
| :--- | :--- | :--- | :--- |
| Domain | `HotelOpsRoomState`, `HotelOpsOperation`, cột mapping trên `Room` | Ánh xạ trạng thái; nhật ký thao tác | 185, 186, 190 |
| UseCase | Port `IHotelOpsGateway`; `BookingCommandService`; `HotelOpsSyncService`; `HotelOpsMonitor` | HotelOps trước, lưu sau; đồng bộ; theo dõi | 185..193, 195 |
| Infra | `HotelOpsGateway`, `HotelOpsPoller`, repository thao tác, `RoomRateOptions`, `SimulationResetStore` | Client `/api/v2`, polling, giá mô phỏng, reset | 188, 194, 196, 197 |
| Interface | `IntegrationController`, `BookingsController`, contracts | API §10.6 | 193 |
| Host | `Program.cs` | Chặn tự migrate database đã có schema | 198 |
| Web | `HotelOpsPanel`, `lib/hotelops.ts`, Integration Data, Room Board, form booking, chi tiết booking, Settings | Chọn chi nhánh, trạng thái kết nối, lịch sử thao tác, giới hạn Room Move | 192..195 |

**Dữ liệu:** một migration additive (cột nullable trên bảng hiện có, bảng thao tác mới, unique index có lọc trên `HotelOpsRoomId`). **Rollback:** restore backup COPY_ONLY. **Gate:** diễn tập trên bản sao cô lập; không áp lên `BookingSimulatorDB` trước khi Human duyệt.

**State-change:** persistence schema, public API nội bộ, room state transition, mutation trên HotelOps, cấu hình bí mật (User Secrets).

**Kiểm thử:** xUnit (gateway giả, chỉ chứng minh logic Simulator); Vitest, build, E2E Standalone trên DB cô lập; kiểm thử hai chiều với HotelOps chạy trên bản sao database tại `http://localhost:7444`. Kịch bản cần tài khoản giám sát hoặc buồng phòng ghi `BLOCKED` nếu chưa được cấp. AC-121..AC-133.

**Rủi ro:** thao tác dở dang chặn phòng cho tới khi người vận hành xử lý; thiếu ca lễ tân thì chỉ xem; khóa tài khoản HotelOps nếu thử đăng nhập lặp (đã chặn retry); giá phòng là giả định.

**Bổ sung v3.4.0 (REQ-199 / AC-134):** `BookingCommandService.CloseDepartedStayAsync` và `POST /api/bookings/{bookingCode}/close-departed` đóng booking ở Simulator sau khi đọc trạng thái hiện tại của HotelOps, không gửi lệnh; loại thao tác `CLOSE_LOCAL` lưu trong cột chuỗi sẵn có, không đổi schema. Thời gian trả về API kèm `Z` (`UtcDateTimeJsonConverter`), giao diện hiển thị theo `Asia/Ho_Chi_Minh` (NFR-011).

**Delta v3.5.0 (REQ-200, REQ-201, REQ-075..080, REQ-193):** `SimulationModeService.ActivateConfiguredIntegrationAsync` chạy lúc khởi động (địa chỉ và tài khoản trong User Secrets, bỏ qua DB kiểm thử); `describeCommandResult` nhận chế độ hiện tại; bỏ route và trang Integration Data, chuyển trạng thái kết nối, thao tác chưa rõ kết quả và mô phỏng vào hộp cài đặt; Room Board cảnh báo mất đồng bộ; `scripts/set-hotelops-accounts.ps1`. Thay phần Integration Data trong bảng trên. Không đổi schema, API tích hợp hay HotelOps.

## 20. Delta v4.0.0 (SPEC 4.0.0 — xác thực hệ thống PMS thay tài khoản lễ tân)

Thay phần xác thực và kiểm tra ca của §19; đồng bộ, nhật ký thao tác, đối soát và giao diện giữ nguyên.

- **Simulator:** gateway gửi header `X-Pms-Api-Key` tới `/api/v2/pms`, không đăng nhập, không theo redirect; bỏ cấu hình tài khoản, phiên và điều kiện ca; `scripts/set-hotelops-integration.ps1` thay script nhập tài khoản; web dev cố định cổng 5174.
- **HotelOps (repository riêng):** scheme xác thực API Key chỉ cho `PmsController`; `RoomService.Pms.cs` dùng lại quy tắc trạng thái phòng, ghi audit log với actor trống; hàng chờ dọn, lịch sử phòng và báo cáo sự kiện đọc thêm nguồn PMS.
- **Schema:** không đổi ở cả hai bên.
- **Kiểm chứng:** test hai repository, cặp database cô lập cho AC-138..AC-141, rồi mới kết nối đọc HotelOps dev.
- **Rollback:** xóa `PmsIntegration:ApiKey` để tắt API tích hợp; hoàn tác code hai repository. Bản ghi audit PMS giữ lại.

## Change Impact Record

- Changed intent (v3.5.0): theo REVISE nghiệm thu của Human 2026-12-07. Downstream: `TASKS.md` T080; kiểm chứng E9.

- Changed intent (v3.3.0): thêm §19 theo SPEC 3.3.0; retry outbound và client contract đề xuất bị thay thế. Downstream: `TASKS.md` Nhóm 11; follow-up: Migration Gate.

- Changed intent, requirement, architecture, or task assumption: đồng bộ Plan với SPEC 3.2.0 — trang chi tiết booking hai cột (REQ-182), bốn lựa chọn tình trạng phòng nguồn (REQ-166, REQ-167, REQ-161), thanh bên thu gọn (REQ-183). Thay phần giao diện §18.2 và vai trò ngăn trượt của `BookingDetailDrawer`.
- Feature Lock boundary affected: mở rộng giao diện có kiểm soát (thêm route, không thêm menu); BL-01, BL-02 giữ `BLOCKED`.
- Material state-change classification: UI contract. Không có schema, public API, room state transition hay business-data mutation mới.
- Downstream artifacts invalidated: `TASKS.md` (T059/T060 và Execution Record A2 đã cập nhật); code/test giao diện §18.10 (đã triển khai theo yêu cầu trực tiếp của Human trước khi Plan được cập nhật); `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`.
- Required trace, test, and sync actions: `npm run typecheck`, `lint`, `test`, `build`, `test:e2e` (DB cô lập) tại `web/`; `/sdd-trace` cho REQ-166, REQ-167, REQ-182..REQ-184; `/sdd-sync`; bổ sung test AC-119, AC-120 hoặc nghiệm thu thủ công.
- Review follow-up: Human Final Review của `SPEC.md` v3.2.0 trước, rồi `PLAN.md` v3.2.0.

## 15. AI Agent Recommendation

- **Status:** PENDING HUMAN REVIEW
- **Scope:** `PLAN.md` v3.2.0 — thêm §18.10 cho SPEC v3.2.0 `DRAFT`.
- **Recommendation:** Phê duyệt Plan v3.2.0 sau khi SPEC v3.2.0 được duyệt.
- **Evidence:** source đã đổi và kiểm chứng: `BookingDetailPage.tsx`, `BookingDetailDrawer.tsx`, `BookingsPage.tsx`, `RoomBoardPage.tsx`, `App.tsx`, `AppLayout.tsx`, `labels.ts`; typecheck, lint (0 lỗi), 61 test, build PASS; E2E 8/8 PASS trước thay đổi bố cục hai cột và thanh bên.
- **Risks and assumptions:** R23; AS-29..AS-32 của SPEC; AC-119, AC-120 chưa có test tự động; thứ tự SDD bị đảo (code trước Plan) theo yêu cầu Human.
- **Alternatives considered:** giữ ngăn trượt và nới rộng (không chọn theo HD-v32-01); đổi tên file `BookingDetailDrawer.tsx` (hoãn để giảm churn).
- **Required human decision:** Phê duyệt SPEC v3.2.0, rồi Plan v3.2.0.

## Human Final Review
- Status: APPROVED
- Decision: Duyệt phạm vi PLAN v3.3.0 §19 theo điều kiện trong `hotelops-integration-delta.md`; không dừng duyệt từng tài liệu nếu không đổi phạm vi. Chưa duyệt Migration Gate.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-07
- Follow-up: Triển khai TASKS Nhóm 11; dừng tại Migration Gate và trước khi ghi lên database HotelOps dev; không commit hoặc push
- Lịch sử: v3.2.0 APPROVED lúc 2026-12-07T12:39:27+07:00; v3.1.0 APPROVED bởi tranc (Project Owner) lúc 2026-12-06T19:22:33+07:00 (bản chụp `history/PLAN-v3.1.0-approved.md`); v3.0.0 APPROVED bởi tranc (Project Owner) lúc 2026-12-06T10:32:01+07:00; v2.0.0 APPROVED lúc 2026-12-06T09:02:04+07:00; v1.0.1 APPROVED lúc 2026-12-06T02:12:51+07:00; v1.0.0 APPROVED lúc 2026-12-05T23:59:36+07:00. Các bản duyệt đó không áp dụng cho v3.1.0.
