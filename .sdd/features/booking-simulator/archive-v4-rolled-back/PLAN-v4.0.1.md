# PLAN — Booking Simulator

| Trường | Giá trị |
| :--- | :--- |
| Feature | `booking-simulator` |
| Artifact | `PLAN.md` |
| Version | `4.0.1` |
| Status | `APPROVED` |
| Spec nguồn | `.sdd/features/booking-simulator/SPEC.md` v4.0.1 `APPROVED & LOCKED` (tranc (Project Owner), 2026-12-06T15:00:00+07:00; baseline v3.0.1; HD-08, HD-09) |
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
**Changelog v4.0.0 (2026-12-06):** major, theo SPEC 4.0.0 (REQ-144..REQ-250). Mục 1–17 giữ nguyên làm baseline v3; §18 là delta (bốn chiều trạng thái, Room Move 5 nhánh, Guest Support, lịch sử, mô phỏng v4, schema 1.2 đề xuất + `CONTRACT_INCOMPATIBLE`, migration cộng thêm). Bản v3.0.0 lưu ở `history/PLAN-v3.0.0.md`. Q14–Q19 chờ Human. Sau rà soát: §18.2 thay drawer/trang Support/sidebar bằng trang chi tiết + modal đúng SPEC FR-21; bỏ endpoint thao tác khai thác không có trong SPEC; §18.6 thêm ma trận và bất biến hợp đồng; §18.7 thêm bước 0 bảo toàn baseline v3.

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

## 18. Delta v4.0.0 (SPEC 4.0.1 — Trạng thái đa chiều, Guest Support, Lịch sử, UI/UX)

Mục 1–17 giữ nguyên làm baseline v3 (T001–T042 DONE, không làm lại). §18 là delta; nơi mâu thuẫn, §18 thắng. Phạm vi: REQ-144..REQ-252, NFR-020..NFR-025, AC-092..AC-138 (AC `[IN]` BLOCKED). **HD-09 (PLAN 4.0.1):** AS-26 REVISED — phòng `OCCUPIED` nhận cập nhật vệ sinh/bảo trì hợp lệ như chiều độc lập (không module quản lý); R27 REVISED — liên kết lịch sử tường minh ghi lúc phát sinh. Cấu trúc thư mục giữ nguyên Clean Architecture; không thêm package, framework hay controller ngoài danh sách dưới đây.

### 18.1 Backend components

| Lớp | Thành phần | Thay đổi | REQ |
| :--- | :--- | :--- | :--- |
| Domain | `Room` | Thêm `OccupancyState`, `CleaningState?`, `MaintenanceState`, `IsOutOfService`, `HasOpenIssue`, `CleaningUpdatedAt?`, `MaintenanceUpdatedAt?`. Mọi chuyển trạng thái đi qua method miền (`Reserve`, `Occupy`, `Release`, `StartCleaning`, `SubmitInspection`, `PassInspection`, `FailInspection`, `RequireMaintenance`, `StartMaintenance`, `CompleteMaintenance`, `TakeOutOfService`, `ApplyMoveOutcome`). `Status` không còn là nguồn ghi: thành property tính (projection REQ-146), cột `Status` giữ để tương thích | 144–156 |
| Domain | `RoomReadiness` (static, thuần) | Hàm `IsReady` (REQ-147), `Project` (REQ-146), `OpenObligationCount` (đếm nghĩa vụ mở cho quy tắc 1.1) | 146, 147, 247 |
| Domain | `Enums/OccupancyState`, `CleaningState`, `MaintenanceState`, `MoveCondition` (5 nhánh), `SupportStatus` (6), `SupportCategory`, `HistoryGroup` | Mới. `RoomStatus` giữ, chỉ đọc | 144, 164, 174 |
| Domain | `GuestSupportRequest`, `RoomHistoryEvent` | Entity mới; `RoomHistoryEvent` append-only (không có setter/xóa) | 174–203 |
| Domain | `DeliveryStatus` | Thêm `CONTRACT_INCOMPATIBLE` (thay `NOT_SENT` trong bản nháp SPEC); `BookingEventType` thêm `GUEST_SUPPORT_REQUESTED`, `GUEST_SUPPORT_CANCELLED` | 227–240, 249 |
| UseCase | `RoomBoardQuery`, `RoomAvailabilityQuery` | Đọc bốn chiều; lọc nhiều chiều (AND giữa chiều, OR trong chiều); thống kê theo chiều (REQ-160: nhóm lưu trú chia hết tổng, vệ sinh/bảo trì có thể chồng, tổng đếm một lần); khả dụng dùng `IsReady` | 157–163, 147 |
| UseCase | `RoomMoveHandler` | 5 nhánh `MoveCondition`; lý do bắt buộc ở cả 5 (≤500); `UNUSED_CONFIRMED` theo mode (Standalone chưa block → `CLEAN`; Integrated hoặc block → `INSPECTION`); `MAINTENANCE_REQUIRED` giữ `IN_PROGRESS` nếu có, vệ sinh `INSPECTION`; không nhánh nào xóa nghĩa vụ mở; ghi `RoomMoveHistory` mở rộng và `RoomHistoryEvent` | 164–173 |
| UseCase | `CheckOutHandler`, `CancelBookingHandler`, `CheckInHandler`, `WalkInHandler`, `CreateReservationHandler` | Đặt `OccupancyState`/`CleaningState` theo chiều; check-out → `VACANT` + `DIRTY` (không xóa bảo trì/sự cố); `Room` có phương thức riêng cho từng chiều (`ReportDirty`, `StartCleaning`, `SubmitInspection`, `PassInspection`, `FailInspection`, `ReportMaintenance`, `StartMaintenance`, `CompleteMaintenance`) áp dụng được cả khi `OCCUPIED`: `PassInspection` khi `OCCUPIED` đưa vệ sinh về rỗng thay vì `CLEAN`; không phương thức nào đổi `OccupancyState`, `CurrentBookingId`, `TurnoverNo` hay làm phòng `READY` (REQ-251); tạo yêu cầu hỗ trợ không gọi phương thức vệ sinh/bảo trì; không đụng Guest Support (REQ-188); chặn tạo yêu cầu mới khi booking không `IN_HOUSE` | 148–156, 188–190 |
| UseCase | `Support/CreateSupportRequestHandler`, `UpdateSupportStatusHandler`, `CancelSupportRequestHandler`, `SupportQuery` | Máy trạng thái 6 trạng thái; lý do bắt buộc khi từ chối/hủy; `Idempotency-Key`; danh mục vật tư từ cấu hình (không quản lý kho — REQ-250); `roomId` bất biến | 174–193, 250 |
| UseCase | `History/HistoryQuery`, `History/HistoryLinker` | Một dòng thời gian chỉ đọc hợp nhất `BookingEvents` (đã có `TurnoverNo`), `RoomMoveHistories` và `RoomHistoryEvents` — không sao chép (REQ-196). Lịch sử phòng lọc theo `RoomId` + `turnoverNo`. **Liên kết ghi lúc phát sinh (REQ-252)**: `HistoryLinker` gán `bookingId` cho sự kiện chiều theo `CurrentBookingId` khi đang lưu trú; sự kiện tiếp theo của cùng phòng, cùng chiều, cùng `turnoverNo` (vệ sinh phòng nguồn sau Room Move/Check-out, bảo trì hoàn thành sau Check-out) kế thừa `bookingId`/`roomMoveId` từ sự kiện mở trước đó nếu có, ngược lại để rỗng; yêu cầu hỗ trợ giữ `bookingId` và `supportRequestId` gốc; trùng `eventId`/sai thứ tự không ghi thêm bản ghi hay liên kết. **Lịch sử booking = sự kiện có liên kết tới booking** (`bookingId`, `supportRequestId`, `roomMoveId`) kể cả hoàn thành sau Room Move/Check-out; khoảng `IN_HOUSE` chỉ là điều kiện hỗ trợ; không suy diễn theo phòng, không gồm lịch sử khách sau, không liên kết giả cho dữ liệu cũ (REQ-197, REQ-201). Lọc nhóm/khoảng thời gian/`turnoverNo`/nguồn, phân trang, mới nhất trước; không dữ liệu cá nhân trong `note` | 194–203, 252 |
| UseCase | `SimulateRoomStatusHandler` (hiện ở `SimulationController`, `POST api/simulation/room-status`) | Thay bằng bảng §5.5a: hành động theo chiều, từ chối mọi chuyển ngoài bảng (REQ-220); phòng `OCCUPIED` nhận mô phỏng vệ sinh/bảo trì hợp lệ (thêm hành động "Báo cần dọn dẹp" rỗng → `DIRTY`), chỉ `ROOM_STATE_CONFLICT` khi vi phạm bất biến lưu trú (đưa vào ngừng khai thác, làm `READY`); Integrated `SIMULATION_NOT_ALLOWED`, nguồn `SIMULATED`; thêm mô phỏng vòng đời yêu cầu hỗ trợ (REQ-184). Mô phỏng dùng tại chỗ, không cần HotelOps thật. `ApplyInboundRoomStatusHandler` cùng quy tắc: `DIRTY/CLEANING/INSPECTION/MAINTENANCE` áp dụng cho phòng `OCCUPIED`; `READY` hợp lệ chỉ kết thúc công việc; `OUT_OF_SERVICE` → `ROOM_STATE_CONFLICT` (REQ-093) | 217–226, 184, 251 |
| UseCase | `OutboundEventFactory` + `ContractCompatibility` (mới, thuần) | Dựng payload 1.2 đầy đủ; `ContractCompatibility` quyết định biểu diễn được bằng 1.1 theo SPEC §10.5.5 (≤1 nghĩa vụ mở trong {ngừng khai thác, bảo trì mở, vệ sinh mở}, không nghĩa vụ khi `RESERVED`/`OCCUPIED`). Đạt → gửi 1.1; không đạt → `CONTRACT_INCOMPATIBLE`, lưu **nguyên payload 1.2** trong `payloadJson`, `lastError` mang mã lý do + phiên bản yêu cầu, không gửi payload bị cắt, không rollback | 227–240, 249 |
| UseCase | `DeliverOutboundEventHandler`, `RetryOutboundEventHandler` | Chỉ `ACKNOWLEDGED` sau phản hồi thành công của HotelOps. Repo không có retry nền nên không có tự retry; `CONTRACT_INCOMPATIBLE` chỉ gửi lại **thủ công**, cùng `eventId`/`Idempotency-Key`, khi cấu hình hiện tại biểu diễn đầy đủ được và đang `INTEGRATED` (mở rộng `CanRetry`); nếu chưa biểu diễn được thì từ chối `DELIVERY_STATE_INVALID` và giữ nguyên bản ghi. Standalone không gửi (REQ-249, REQ-078) | 238, 249 |
| UseCase | `ApplyInboundRoomStatusHandler` | Ánh xạ 1.0/1.1/1.2 theo chiều (ma trận SPEC §10.5.5); 1.1 không xóa nghĩa vụ chiều khác (REQ-231); `InboundReceipt` thêm `schemaVersion`, `resultByDimension`, `requestCode?`; chuyển `CLEAN` chỉ từ HotelOps; phản hồi cũ theo `TurnoverNo` giữ nguyên | 227–240 |
| UseCase | `Integration/ApplyGuestSupportStatusHandler` | Nhận `POST api/integration/guest-support-status` (đề xuất 1.2); idempotent theo `requestCode` | 232, 238 |
| UseCase | `ResetSimulationHandler` + `SeedData` | Seed bốn chiều; xóa thêm `GuestSupportRequests`, `RoomHistoryEvents` (chỉ DB mô phỏng, theo REQ cũ) | 144, 246 |
| Interface | `RoomsController` | `GET api/rooms` (+ bộ lọc, thống kê theo chiều), `GET api/rooms/{code}` (Room Detail), `GET api/rooms/{code}/history`, `GET api/rooms/{code}/support-requests`; giữ `catalog`/`availability`. Không thêm endpoint khóa/mở khóa/sự cố: `IsBlocked` từ dữ liệu nền, `HasOpenIssue` chỉ do HotelOps (REQ-235, C-12) | 157–163, 194–216 |
| Interface | `BookingsController` | `GET api/bookings/{code}/history`; `GET/POST api/bookings/{code}/support-requests`; `POST api/bookings/{code}/support-requests/{requestCode}/status` (Standalone mô phỏng) và `.../cancel` (có lý do); `POST api/bookings/{code}/room-move` nhận một `sourceRoomCondition` + `reason` | 164–193 |
| Interface | `IntegrationController` | Thêm `POST api/integration/guest-support-status` (đề xuất 1.2); `room-status` chấp nhận `schemaVersion` 1.0/1.1/1.2; danh sách/chi tiết sự kiện trả `schemaVersion`, `incompatibleReasonCode`, `requiredSchemaVersion`, kết quả theo chiều | 227–240 |
| Interface | Contracts | Room Board/Detail DTO bốn chiều + `projectedStatus`; Support, History, Move DTO; mã lỗi mới ở `Shared/Errors/ErrorCodes.cs`; validator giữ không echo dữ liệu cá nhân | 144–250 |
| Infra | `RoomConfiguration`, `GuestSupportRequestConfiguration`, `RoomHistoryEventConfiguration`, `RoomMoveHistoryConfiguration`, `InboundReceiptConfiguration` | Cột/bảng §5.9; chỉ mục theo `RoomId, OccurredAt`, `BookingId`, `RequestCode` (unique), `IdempotencyKey` (unique lọc), `RowVersion` | 241–248 |
| Infra | `SupportCatalogOptions` + `appsettings.json` | Danh mục vật tư (10 mã, SPEC §5.9) trả qua API; frontend không hard-code | 174–176 |
| Infra | Repositories | `GuestSupportRepository`, `RoomHistoryRepository`; port tương ứng ở `UseCase/Ports/` | — |

Mọi method nghiệp vụ mới/sửa mang `@ears .sdd/features/booking-simulator/SPEC.md#REQ-XXX`. Mọi ghi nhiều bảng chạy trong `ExecuteSerializableAsync` như v3; lịch sử được ghi cùng transaction với thay đổi nguồn (NFR-022).

### 18.2 Frontend components (`web/src/`)

Thực thi bằng `ak:frontend-design` khi sang TASKS; React + Tailwind sẵn có, không thêm package, **không thêm mục sidebar, không thêm module quản lý nội bộ** (REQ-204, REQ-215). Danh sách yêu cầu hỗ trợ chỉ nằm ở tab "Hỗ trợ" của booking và Room Detail (REQ-187), không có trang Support toàn cục.

| Thành phần | Thay đổi | REQ |
| :--- | :--- | :--- |
| `lib/labels.ts` | Một module nhãn dùng chung theo SPEC §5.1b ("Cần dọn dẹp", không "Phòng bẩn"); thêm nhãn lý do `CONTRACT_INCOMPATIBLE` bằng tiếng Việt; mã nghiệp vụ tiếng Anh giữ ở payload | 157, 158, 212 |
| `components/StatusBadge.tsx` | Biến thể cần thiết; đa nhãn trên một thẻ; "Sẵn sàng" chỉ khi `IsReady`; hai huy hiệu riêng cho trạng thái xử lý và trạng thái gửi (REQ-216); không dùng màu làm tín hiệu duy nhất | 157–159, 216 |
| `pages/RoomBoardPage.tsx` | Bộ lọc nhiều chiều lưu trong URL query, thống kê theo chiều (REQ-160), thẻ đa nhãn (phòng `OCCUPIED` có công việc mở hiển thị "Đang có khách + Đang dọn dẹp/Cần bảo trì/Đang bảo trì"; hết việc chỉ "Đang có khách", không nhãn "đã hoàn thành" dư thừa — REQ-158), chỉ báo số yêu cầu chưa kết thúc (REQ-189), nút "Hỗ trợ" trên thẻ `OCCUPIED`, mở Simulation modal và điều hướng tới Room Detail | 157–163, 189 |
| `pages/BookingDetailPage.tsx` (mới, thay `BookingDetailDrawer.tsx`) | Trang `/bookings/:bookingCode`: breadcrumb, "Quay lại danh sách", ba tab Thông tin / Lịch sử / Hỗ trợ, vùng thao tác cố định phía trên (Nhận phòng, Chuyển phòng, Trả phòng, Hủy, Hỗ trợ), trạng thái đang tải/rỗng/lỗi riêng từng tab, "Không tìm thấy đặt phòng" | 204–207, 214 |
| `pages/BookingsPage.tsx` | Bộ lọc, từ khóa, trang, vị trí cuộn lưu trong URL query; mở trang chi tiết thay cho drawer | 205 |
| `pages/RoomDetailPage.tsx` (mới) | Trang `/rooms/:roomCode`: bốn chiều, nhãn, booking hiện tại, yêu cầu hỗ trợ chưa kết thúc, tab Lịch sử có lọc, quay lại Room Board giữ bộ lọc | 210 |
| `components/HistoryTimeline.tsx` (mới) | Dòng thời gian dùng chung cho booking và phòng; lọc nhóm/thời gian/`turnoverNo`/nguồn; phân trang; thông báo "Không có lịch sử trước phiên bản 4.0.0" | 194–203 |
| `components/RoomMoveDialog.tsx` (mới, modal) | **Một nhóm radio duy nhất, đúng năm lựa chọn** tình trạng phòng nguồn, mặc định "Cần kiểm tra lại"; một ô "Lý do chuyển phòng / Mô tả sự cố" bắt buộc ≤500; ô xác nhận chỉ cho "chưa sử dụng"; xem trước trạng thái phòng nguồn, không mặc định `CLEAN` cho bảo trì | 164–173 |
| `components/SupportRequestDialog.tsx` (mới, modal), `components/SupportRequestList.tsx` (mới) | Tạo yêu cầu (danh mục từ API), hủy/từ chối có lý do, mô phỏng tiếp nhận/xử lý/hoàn thành ở Standalone; danh sách dùng cho tab Hỗ trợ và Room Detail; ẩn "Hỗ trợ" khi booking không `IN_HOUSE` | 174–193 |
| `components/SimulationDialog.tsx` (mới, modal) | Chỉ hành động hợp lệ theo trạng thái phòng; vô hiệu hóa kèm lý do ở Integrated | 217–226 |
| Modal hiện có (`Modal.tsx`, `BookingFormModal`, `GuestIdDialog`, `ConfirmDialog`, `SettingsPanel`) | Thống nhất: tiêu đề, nút đóng, Esc, khóa cuộn nền, giữ tiêu điểm, chặn gửi trùng; Check-out, Cancellation, Settings cũng là modal giữa màn hình | 208 |
| `pages/IntegrationDataPage.tsx` + `pages/IntegrationEventPage.tsx` (mới, `/integration/:eventId`) | Mở rộng cột/lọc `requestCode`, `schemaVersion`, kết quả theo chiều; chi tiết ≤40 dòng là modal, dài hơn là trang riêng; hiển thị lý do `CONTRACT_INCOMPATIBLE` bằng tiếng Việt (§18.6) | 209, 238, 249 |
| `App.tsx`, `AppLayout.tsx` | Thêm hai route chi tiết (`/bookings/:bookingCode`, `/rooms/:roomCode`) và `/integration/:eventId`; **sidebar không đổi**; đường dẫn lạ về `/` | 215 |
| `lib/api-client.ts`, `lib/use-resource.ts` | Kiểu và hàm gọi API mới; phân trang | — |
| Responsive/truy cập | Desktop 1440, mobile 390; modal ≤ chiều cao màn hình, không cuộn ngang; mục tiêu chạm ≥44 px; `dialog` có tên, lỗi gắn trường, tab bằng bàn phím, tương phản AA | 211, 213 |

### 18.3 Data model (thực thi SPEC §5.8–§5.10)

- `Rooms`: thêm `OccupancyState` (không null), `CleaningState` (null được), `MaintenanceState` (không null, mặc định `NONE`), `IsOutOfService`, `HasOpenIssue`, `CleaningUpdatedAt`, `MaintenanceUpdatedAt`. Cột `Status` giữ, được cập nhật từ projection mỗi lần ghi để client/DB đọc cũ không vỡ.
- Bảng mới `GuestSupportRequests`, `RoomHistoryEvents` (append-only, không FK cascade xóa).
- `RoomMoveHistory`: thêm `SourceTurnoverNo?`, `SourceCleaningAfter?`, `SourceMaintenanceAfter?`; `InboundReceipts`: thêm `SchemaVersion`, `ResultByDimension`, `RequestCode?`.
- `BookingEvents`: chỉ thêm giá trị enum (lưu chuỗi → không đổi cột; kiểm tra độ dài cột `DeliveryStatus` đủ chứa `CONTRACT_INCOMPATIBLE`, nếu không mở rộng trong migration).
- Backfill trong `Up` theo bảng §5.8; không đụng migration đã áp dụng.

### 18.4 Data flow

1. **Room Board**: query đọc bốn chiều, tính `IsReady` và projection ở UseCase; Interface chỉ ánh xạ DTO.
2. **Room Move**: validate lý do → khóa phòng nguồn/đích theo thứ tự `RoomId` → áp `MoveCondition` lên nguồn → đích `OCCUPIED` → ghi `RoomMoveHistory` + `RoomHistoryEvent` → dựng sự kiện outbound; nếu không biểu diễn được 1.1 thì đánh dấu `CONTRACT_INCOMPATIBLE`, không gửi, giao dịch không rollback.
3. **Guest Support**: tạo (kiểm tra `IN_HOUSE` ở backend, idempotency 24 giờ) → lịch sử `SUPPORT` → bản ghi trao đổi (Integrated gửi theo ma trận §10.5.5; Standalone không gửi) → trạng thái đổi bằng mô phỏng Standalone hoặc inbound HotelOps; Room Move/Check-out không đụng yêu cầu (`roomId`/`roomCode` bất biến); booking không `IN_HOUSE` vẫn hủy được và nhận kết quả, không tạo mới. Yêu cầu không đổi bất kỳ chiều phòng nào (REQ-183).
4. **Inbound room-status**: kiểm tra API key, `TurnoverNo`, schema → ánh xạ theo chiều → ghi `InboundReceipt.resultByDimension` → lịch sử nguồn `HOTELOPS`.
5. **Mô phỏng**: chỉ Standalone dùng bảng §5.5a; Integrated chặn `CLEAN` và các chuyển thuộc HotelOps.
6. **Reset**: seed lại bốn chiều trên DB mô phỏng; không chạm database HotelOps.

### 18.5 State-change classification

| Thay đổi | Phân loại | Kiểm soát |
| :--- | :--- | :--- |
| Cột/bảng mới, backfill `Rooms` | persistence schema, business-data migration | Human Migration Gate 7 bước, backup `COPY_ONLY, CHECKSUM`, `RESTORE VERIFYONLY` |
| API Room/Booking/Move thay đổi | public API contract (breaking) | Frontend/E2E cập nhật cùng bản; client cũ đọc `Status` projection vẫn chạy |
| Payload 1.2, `CONTRACT_INCOMPATIBLE` | shared integration contract | Mặc định giữ 1.1; 1.2 chỉ PROPOSED, chờ HotelOps xác nhận; không hạ cấp khi mất thông tin |
| Guest Support, lịch sử | business state, personal data | Không lưu tên khách vào yêu cầu; không log nội dung nhạy cảm |

### 18.6 Shared-contract impact và ma trận tương thích

Nguyên tắc (SPEC §10.5.5, REQ-227..REQ-240, REQ-249): mặc định outbound `1.1`; sự kiện không biểu diễn đầy đủ được thì không gửi payload bị cắt mà đặt `CONTRACT_INCOMPATIBLE`. Ma trận theo loại sự kiện:

| Sự kiện | `1.1` | `1.2` |
| :--- | :--- | :--- |
| `RESERVATION`, `CHECK_IN`, `CANCELLATION`, `CHECK_OUT` không có nghĩa vụ thứ hai | Gửi như v3 | Gửi + field chiều |
| `CHECK_OUT` khi phòng còn bảo trì mở hoặc ngừng khai thác | `CONTRACT_INCOMPATIBLE` | Gửi |
| `ROOM_MOVE` `UNUSED_CONFIRMED`/`INSPECTION_REQUIRED`/`USED`, nguồn không có nghĩa vụ khác | Gửi như v3 | Gửi |
| `ROOM_MOVE` `MAINTENANCE_REQUIRED`, `CLEANING_AND_MAINTENANCE_REQUIRED` | `CONTRACT_INCOMPATIBLE` | Gửi |
| `GUEST_SUPPORT_REQUESTED`, `GUEST_SUPPORT_CANCELLED` | `CONTRACT_INCOMPATIBLE` | Gửi |
| Inbound `room-status` | Nhận, ánh xạ từng chiều, không xóa nghĩa vụ chiều khác | Nhận, áp từng chiều có mặt |
| Inbound `guest-support-status` | Không áp dụng | Nhận |

Đảm bảo hành vi (mỗi mục có test ở §18.8):

- Giữ nguyên payload 1.2 đầy đủ trong `payloadJson`; không bao giờ gửi bản đã bỏ nghĩa vụ vệ sinh/bảo trì.
- `CONTRACT_INCOMPATIBLE` không bao giờ thành `SENT`/`ACKNOWLEDGED`; `ACKNOWLEDGED` chỉ sau phản hồi thành công; nghiệp vụ booking/phòng đã hoàn thành không rollback.
- Không tự retry (repo không có retry nền); gửi lại chỉ thủ công, cùng `eventId`/`Idempotency-Key`, khi cấu hình biểu diễn được, `INTEGRATED`, và vẫn đáp ứng điều kiện gửi. Đổi cấu hình sang `1.2` không tự gửi hàng loạt.
- Standalone không gọi HotelOps; mô phỏng, tạo/hủy yêu cầu hỗ trợ cục bộ không phụ thuộc kết quả gửi hay việc HotelOps hỗ trợ 1.2 (REQ-236).
- Không CCCD/hộ chiếu, điện thoại, email, tên khách, tài chính trong payload 1.2 (REQ-240).
- Integration Data hiển thị lý do bằng tiếng Việt từ `incompatibleReasonCode`, không chỉ mã. Mẫu: "Chưa gửi: HotelOps chưa hỗ trợ phiên bản dữ liệu cần thiết cho nghiệp vụ này." kèm dòng chi tiết theo mã (ví dụ "Phòng còn nghĩa vụ bảo trì cần schema 1.2", "Sự kiện hỗ trợ khách cần schema 1.2"), phiên bản hiện dùng và phiên bản cần. Cảnh báo "Schema 1.2 chưa được HotelOps xác nhận" khi cấu hình `1.2` (REQ-239).
- Mọi AC `[IN]` giữ `BLOCKED`; không báo tích hợp thật là PASS khi chưa kiểm thử với HotelOps thật. Không sửa `D:\FULearning\HotelOps2`, không ghi trực tiếp vào DB HotelOps.

### 18.7 Baseline v3, migration và rollback (thực thi SPEC §5.10)

**Bước 0 — bảo toàn baseline v3 (task đầu tiên, trước mọi sửa code v4; repository chưa có commit nên không dùng Git để rollback, và không tự commit):**

1. Sao chép nguyên trạng mã nguồn v3 hiện tại (`src`, `tests`, `web` trừ `node_modules`/`bin`/`obj`/`dist`, `docs`, `.sdd`, `BookingSimulator.slnx`, `dotnet-tools.json`, `package*.json`) sang thư mục **ngoài repository do Human chỉ định** **`D:\FULearning\Booking-v3-baseline\` (Human đã duyệt, Q19)**, kèm file cấu hình không chứa bí mật (`appsettings*.json` chỉ giữ placeholder, không chép user secret, API key hay chuỗi kết nối có mật khẩu) và manifest dependency (`package-lock.json`, `dotnet-tools.json`, `*.csproj`); ghi manifest SHA-256 từng tệp và danh sách migration (mới nhất `BookingInformation`). **Không ghi đè baseline đã kiểm chứng**: nếu manifest hiện có khớp và đã có evidence PASS thì chỉ xác minh lại băm, không chép lại; không đặt baseline hoặc bản sao lưu vào Git. Baseline phải khôi phục được cùng bản sao lưu DB: viết `RESTORE.md` trong thư mục baseline (không có bí mật) mô tả restore `.bak` rồi `dotnet publish`/chạy build v3, và không giả định có commit Git.
2. Chứng minh baseline chạy được: từ bản sao, chạy backend/frontend test v3 trên DB cô lập (kỳ vọng 255 backend, 58 frontend) và `dotnet publish` ra thư mục build v3 riêng. Chỉ dùng DB cô lập; không ghi `BookingSimulatorDB`.
3. Xác nhận tương thích schema: migration v3 trong bản sao khớp lịch sử migration của `BookingSimulatorDB` (chỉ đọc `__EFMigrationsHistory` nếu Human cho phép; nếu không, so với snapshot EF của v3).
4. Ghi evidence vào `plans/reports/` và nêu đường dẫn baseline trong báo cáo Migration Gate. Thiếu bước này thì **không** bắt đầu sửa code v4.

**Migration:**

5. Sinh migration `MultiDimensionalRoomStatus` bằng `dotnet tool run dotnet-ef migrations add` (sinh code, không phải verification command); backfill `UPDATE` theo §5.8 trong `Up`; không sửa migration đã áp dụng; không `Down` phá dữ liệu.
6. Diễn tập trên DB cô lập `BookingSimulatorDB_Test_<guid>` (xUnit): migrate tới `BookingInformation`, chèn đủ tám trạng thái `RoomStatus` và booking giả, migrate tới bản mới, đối chiếu số dòng, bốn chiều từng dòng, projection = trạng thái cũ (REQ-244), chạy lại idempotent.
7. Sinh script SQL idempotent (`dotnet tool run dotnet-ef migrations script --idempotent`) lưu `plans/reports/`.
8. **Dừng ở Human Migration Gate**: dừng API cổng 5220; báo cáo schema, tác động dữ liệu, evidence diễn tập và đường dẫn baseline; chờ Human duyệt. Không áp migration thật ở giai đoạn PLAN.
9. Sau duyệt: `BACKUP DATABASE ... COPY_ONLY, CHECKSUM` (`sqlcmd`) → `RESTORE VERIFYONLY ... CHECKSUM` → áp bằng `dotnet tool run dotnet-ef database update` (API không tự migrate) → đếm bảng trước/sau → ghi `.sdd/reviews/migration-gate-*`.
10. Rollback: dừng API → restore bản sao lưu bước 9 → chạy build/mã nguồn v3 từ baseline bước 0. Không reset `BookingSimulatorDB`, không migration xuống.

### 18.8 Testing và Consistency Map

| Nhóm | Component | Exact command | Evidence |
| :--- | :--- | :--- | :--- |
| REQ-144..156 | `Room`, `RoomReadiness`, handler vòng đời | `dotnet test BookingSimulator.slnx -c Debug --nologo` | AC-092..AC-099 |
| REQ-157..163 | `RoomBoardQuery`, `RoomAvailabilityQuery` | như trên | AC-092..AC-095 |
| REQ-164..173 | `RoomMoveHandler` 5 nhánh | như trên | AC-100..AC-102 và bảng §7.4c |
| REQ-174..193, 250 | Support handlers, query, danh mục | như trên | AC §7.4c |
| REQ-194..203 | `RoomHistoryQuery`, tính append-only | như trên | AC §7.4c |
| REQ-251 (AS-26) | `Room` theo chiều, `SimulateRoomStatusHandler`, `ApplyInboundRoomStatusHandler`, nhãn thẻ | như trên; `npm run test` | AC-132, AC-133: phòng `OCCUPIED` dọn/bảo trì nhưng giữ lưu trú, booking, `turnoverNo`; không `READY`; yêu cầu hỗ trợ không đổi vệ sinh/bảo trì; vi phạm bất biến → `ROOM_STATE_CONFLICT` |
| REQ-201, REQ-252 (R27) | `HistoryLinker`, `HistoryQuery` | như trên | AC-134..AC-138: Room Move rồi vệ sinh phòng nguồn xong; Check-out rồi bảo trì xong; hỗ trợ hoàn thành sau chuyển/trả phòng; hai booking liên tiếp trên một phòng; sự kiện trùng/sai thứ tự; phòng `OCCUPIED` dọn/bảo trì vẫn giữ lưu trú |
| REQ-217..226 | `SimulateRoomStatusHandler` | như trên | AC §7.4c |
| REQ-227..240, 249 | Factory, inbound, `CONTRACT_INCOMPATIBLE`, ma trận §10.5.5 | như trên | AC §7.4c |
| REQ-241..248 | Migration trên SQL Server cô lập | như trên | AC §7.4c |
| REQ-204..216, NFR-023 | Frontend | `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build` (tại `web`) | AC §7.4c |
| Toàn luồng `[SA]` | E2E DB cô lập, workers=1 | `npm run test:e2e` | Cập nhật kịch bản bốn chiều, Room Move, Guest Support |
| Bất biến §18.6 | `ContractCompatibility`, factory, retry | `dotnet test BookingSimulator.slnx -c Debug --nologo` | Test: không gửi payload cắt, không `ACKNOWLEDGED` khi chưa gửi, không rollback, không tự retry, cùng `eventId`, Standalone không gửi |
| AC `[IN]` | — | — | **BLOCKED** |

Final verification: chín exact command của Architecture Profile; evidence `plans/reports/`; screenshot desktop 1440 và mobile 390 (Room Board, Booking Detail, Room Detail, popup Room Move, popup Guest Support, lịch sử, Integration Data) bằng dữ liệu giả trên DB cô lập; không dữ liệu nhạy cảm trong log/ảnh. Cập nhật `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`.

### 18.9 Thứ tự

0. **Baseline v3 (§18.7 bước 0).** 1. Domain (enum, `Room`, `RoomReadiness`, entity mới) + cấu hình EF + migration + diễn tập DB cô lập. 2. UseCase: vòng đời, Room Move, Support, History, Simulate, Integration. 3. Interface (controller, contract, lỗi). 4. Test backend. **Human Migration Gate** (song song với frontend vì chưa áp lên DB thật). 5. Frontend (`ak:frontend-design`) + test. 6. E2E, screenshot, docs. 7. `/sdd-trace` REQ-144..250, post-code review, Human Final Review.

### 18.10 Risks

| # | Rủi ro | Mitigation |
| :--- | :--- | :--- |
| R18 | Backfill sai bốn chiều từ tám trạng thái cũ | Bảng §5.8 làm nguồn; test từng dòng; diễn tập + script idempotent |
| R19 | Mất nghĩa vụ mở khi Room Move/check-out | Test bất biến "không nhánh nào xóa nghĩa vụ"; REQ-148..156 |
| R20 | Sự kiện bị `CONTRACT_INCOMPATIBLE` hàng loạt khi HotelOps chưa xác nhận 1.2 | Hiển thị rõ ở Integration Data; retry khi biểu diễn được; Q15 |
| R21 | Lệch projection `Status` và bốn chiều | `Status` chỉ ghi từ projection; test bất biến sau mỗi handler |
| R22 | Lịch sử và nguồn lệch khi lỗi giữa chừng | Cùng transaction (NFR-022); test rollback |
| R23 | Rò dữ liệu cá nhân vào yêu cầu/lịch sử/log/ảnh | Không lưu tên khách; validator không echo; ảnh dùng dữ liệu giả |
| R24 | Frontend/E2E v3 vỡ do đổi contract | Cập nhật cùng bản; giữ `Status` projection |
| R25 | `RoomBoardPage` phình quá lớn | Tách `RoomMoveDialog`, `SupportRequestDialog`, `SimulationDialog`, `HistoryTimeline` |
| R26 | Baseline v3 không dùng được khi rollback (repo chưa có commit) | Bước 0 §18.7: sao chép ngoài repo + manifest SHA-256 + chạy test v3 + publish build v3 trước khi sửa code |
| R27 | Lịch sử booking lẫn sự kiện chiều của khách khác, hoặc bỏ sót kết quả hoàn thành sau Room Move/Check-out | Liên kết tường minh ghi lúc phát sinh (`HistoryLinker`, REQ-252): kế thừa chỉ từ sự kiện mở cùng phòng/chiều/`turnoverNo`; khoảng `IN_HOUSE` chỉ hỗ trợ; không suy diễn, không liên kết giả cho dữ liệu cũ; test AC-134..AC-138 |
| R28 | Cập nhật vệ sinh/bảo trì khi `OCCUPIED` bị hiểu thành làm phòng sẵn sàng hoặc ghi đè lưu trú | Phương thức `Room` theo chiều không đụng `OccupancyState`/`CurrentBookingId`/`TurnoverNo`; `PassInspection` khi `OCCUPIED` → vệ sinh rỗng; `READY` luôn tính theo REQ-147 (cần `VACANT`); test AC-132, AC-133 |

### 18.11 Quyết định thiết kế cần Human xác nhận khi duyệt PLAN

- **Q14 — Cột `Status`:** giữ cột `Status` làm projection ghi theo bốn chiều (không bỏ cột) để client/DB đọc cũ không vỡ. Xác nhận?
- **Q15 — Mặc định schema:** outbound mặc định 1.1; sự kiện không biểu diễn được → `CONTRACT_INCOMPATIBLE` cho đến khi HotelOps xác nhận 1.2; Simulator không tự bật 1.2. Xác nhận (kèm hệ quả ở §18.6)?
- **Q16 — Controller:** không thêm controller; Room Detail/lịch sử/yêu cầu hỗ trợ theo phòng trong `RoomsController`, yêu cầu hỗ trợ và lịch sử theo booking trong `BookingsController`, mô phỏng giữ ở `SimulationController`. Xác nhận?
- **Q17 — Trang/component:** thêm trang `BookingDetailPage`, `RoomDetailPage`, `IntegrationEventPage` và modal `RoomMoveDialog`, `SupportRequestDialog`, `SimulationDialog`; bỏ `BookingDetailDrawer`; không thêm sidebar/trang quản lý nội bộ, không thêm package. Xác nhận?
- **Q18 — Danh mục vật tư:** cấu hình trong `appsettings.json` (`SupportCatalog`), 10 mã theo SPEC §5.9, trả qua API. Xác nhận?
- **Q19 — Baseline/rollback (đã duyệt, HD-09):** thư mục ngoài repo `D:\FULearning\Booking-v3-baseline\`; task đầu của TASKS tạo, băm SHA-256 và kiểm chứng baseline (không ghi đè bản đã kiểm chứng, không vào Git, không bí mật) trước khi sửa code v4.

**Changelog v4.0.1 (2026-12-06):** patch theo HD-09 / SPEC 4.0.1: §18.1 (domain method theo chiều, `HistoryLinker`, mô phỏng và inbound cho `OCCUPIED`), §18.2 (nhãn thẻ), §18.7 bước 0, §18.8 (test REQ-251/252), §18.10 (R27 sửa, thêm R28), Q19. PLAN v4.0.0 lưu tại `history/PLAN-v4.0.0.md`.

**Changelog:** v3.0.0 (2026-12-06) — major, theo SPEC 3.0.0. Mục 1–16 giữ nguyên; §17 là delta. Cùng ngày, theo HD-06 (SPEC 3.0.1): §17.1 `CheckInHandler`, `BookingContracts` và §17.2 `GuestIdDialog`, `RoomBoardPage` mở rộng để bổ sung số điện thoại còn thiếu khi nhận phòng; không đổi component, file hay migration.

---

## Change Impact Record

- Changed intent, requirement, architecture, or task assumption: **PLAN 4.0.1 (HD-09)**: phòng `OCCUPIED` nhận cập nhật vệ sinh/bảo trì hợp lệ (REQ-251), liên kết lịch sử tường minh ghi lúc phát sinh (REQ-252, `HistoryLinker`), bước 0 baseline chi tiết hơn (thư mục đã duyệt, không ghi đè, manifest, `RESTORE.md`), thêm R28, test AC-132..AC-138. Plan bám SPEC 4.0.1 — mô hình bốn chiều (lưu trú, vệ sinh, bảo trì, cờ khai thác) thay cho trạng thái đơn; `RoomStatus` thành projection chỉ đọc; Room Move 5 nhánh bảo toàn nghĩa vụ mở; Guest Support 6 trạng thái; lịch sử append-only; mô phỏng Standalone theo chiều; schema 1.2 đề xuất, mặc định 1.1, `CONTRACT_INCOMPATIBLE` khi không biểu diễn được; thống kê theo chiều; migration cộng thêm.
- Feature Lock boundary affected: locked scope v4.0.0 của SPEC §12; không thêm deferred scope (không module kho, REQ-250).
- Material state-change classification: persistence schema, business-data migration (Human Migration Gate + backup), public API contract (breaking), shared integration contract (PROPOSED 1.2), personal data.
- Downstream artifacts invalidated: `TASKS.md` (thêm task từ T043; T001–T042 giữ DONE); code/test theo §18.1/§18.2; E2E; `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`.
- Required trace, test, and sync actions: chín exact command; Playwright workers=1 trên DB cô lập; `/sdd-trace` cho REQ-144..REQ-252 sau implement; `@ears` cho method mới/sửa.
- Review follow-up: Human Final Review của `PLAN.md` v4.0.1, rồi `/sdd-update --feature=booking-simulator --artifact=tasks --reason="Add T043+ for SPEC 4.0.1 / PLAN 4.0.1"`.

## 15. AI Agent Recommendation

- **Status:** PENDING HUMAN REVIEW (đã được ghi nhận APPROVED tại Human Final Review bên dưới)
- **Scope:** `PLAN.md` v4.0.1 — delta §18 cho SPEC v4.0.1 `APPROVED & LOCKED` (patch từ v4.0.0 theo HD-09).
- **Recommendation:** Phê duyệt Plan v4.0.1; Q14–Q19 đã được Human xác nhận (HD-09).
- **Evidence:** SPEC v4.0.1 Human Final Review 2026-12-06T15:00:00+07:00; mã nguồn hiện tại (`Room.cs` chỉ có `Status`/`IsBlocked`; `OutboundEventFactory.SchemaVersion = "1.1"`; `DeliveryStatus` chưa có `CONTRACT_INCOMPATIBLE`; chưa có entity Guest Support/History; migration mới nhất `BookingInformation`); REQ-144..REQ-252 ánh xạ vào §18.1/§18.2/§18.8.
- **Risks and assumptions:** R18–R28; Q14–Q19 đã xác nhận; AC `[IN]` BLOCKED; với outbound 1.1, Room Move có bảo trì và sự kiện hỗ trợ khách sẽ `CONTRACT_INCOMPATIBLE` đến khi HotelOps xác nhận 1.2.
- **Alternatives considered:** (1) bỏ cột `Status` — không chọn vì phá client/DB đọc cũ; (2) bật 1.2 mặc định — không chọn vì HotelOps chưa xác nhận; (3) nhét Guest Support vào `BookingsController` — không chọn vì yêu cầu là tài nguyên độc lập có danh sách toàn khách sạn; (4) module kho vật tư — loại theo REQ-250.
- **Required human decision:** Ghi nhận phê duyệt Plan v4.0.1 (Human đã ủy quyền ghi nhận qua `/sdd-review` nếu lint đạt).

## Human Final Review
- Status: APPROVED
- Decision: Phê duyệt PLAN v4.0.1 (SPEC 4.0.1): đồng ý AS-27, Q14–Q19, giảm nhẹ R18–R26; baseline v3 tại D:\FULearning\Booking-v3-baseline; HD-08 giữ nguyên; AS-26 và R27 điều chỉnh như HD-09 (HistoryLinker, phòng OCCUPIED nhận dọn dẹp/bảo trì hợp lệ)
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T15:10:00+07:00
- Follow-up: /sdd-update --feature=booking-simulator --artifact=tasks --reason="Add T043+ for SPEC 4.0.1 / PLAN 4.0.1"
- Lịch sử: v4.0.0 PENDING (thay bởi v4.0.1); v3.0.0 APPROVED bởi tranc (Project Owner) lúc 2026-12-06T10:32:01+07:00; v2.0.0 lúc 2026-12-06T09:02:04+07:00; v1.0.1 lúc 2026-12-06T02:12:51+07:00; v1.0.0 lúc 2026-12-05T23:59:36+07:00. Các bản duyệt đó không áp dụng cho v4.0.1.
