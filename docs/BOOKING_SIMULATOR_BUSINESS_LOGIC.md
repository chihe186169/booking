# Booking Simulator — Tài liệu nghiệp vụ (Business Logic)

> **Nguồn chuẩn:** source code hiện tại trong `src/BookingSimulator.Api/` và `web/src/`. Tài liệu đã đối chiếu với `.sdd/features/booking-simulator/SPEC.md` (v3.0.1), PLAN 3.0.0, TASKS (T001–T042) và test trong `tests/BookingSimulator.Api.Tests/`.
> **Cập nhật:** 2026-12-06 theo source cuối cùng sau T042 (SPEC 3.0.1: thông tin booking đầy đủ — khách, nguồn đặt, số người lớn/trẻ em, tài chính mô phỏng; catalog/availability; GuestIdDialog; migration `BookingInformation`). Trước đó: RoomStatus V2 (bỏ `AVAILABLE`, thêm `MAINTENANCE`), Room Move 4 nhánh, outbound schema `1.1` (không đổi ở v3).
> **Ngày lập:** 2026-12-06.
> **Phạm vi:** tài liệu chỉ mô tả hành vi **đã có trong code**. Chỗ SPEC, code, giao diện và test chưa khớp nhau được ghi riêng ở [Mục 11](#11-điểm-không-nhất-quán-chỉ-ghi-nhận-không-sửa); mục đó cũng ghi điểm nào đã được T025–T030 xử lý.
> **Bảo mật:** tài liệu không chứa connection string hay API key; chỉ nêu **tên** khóa cấu hình.

## 0. Tích hợp HotelOps (SPEC 4.0.0)

Mục này mô tả chế độ `INTEGRATED` hiện tại và **thay thế** mọi đoạn phía dưới nói về gửi sự kiện outbound, nút Gửi lại (Retry) và callback inbound (các mục 1.4, 2.3, 2.9, 4.3, 5.10–5.12, 7.7, 7.8, 7.10, 8.4, 9.1, 9.4). Phần mô tả `STANDALONE` còn lại vẫn đúng, trừ việc không còn Retry. Yêu cầu chuẩn: FR-18 trong [SPEC.md](../.sdd/features/booking-simulator/SPEC.md).

### 0.1. Nghiệp vụ

- HotelOps là hệ thống chủ đạo về chi nhánh, tầng, phòng, loại phòng, sức chứa và trạng thái. Simulator gọi API tích hợp `/api/v2/pms` bằng khóa hệ thống, đọc trạng thái phòng mỗi 5 giây (`Integration:HotelOps:PollIntervalSeconds`), ánh xạ phòng theo ID HotelOps. Phòng Standalone cũ được giữ lại và ẩn.
- Simulator không có đăng nhập, tài khoản nhân viên hay phân ca, và không phụ thuộc lễ tân nào đang trực. HotelOps ghi lịch sử thao tác với nguồn "Booking Simulator (PMS)".
- Booking chỉ đổi khi HotelOps chấp nhận lệnh. Mất kết nối: báo lỗi, vẫn ở `INTEGRATED`, không tự chuyển sang `STANDALONE`.
- Không còn màn hình Integration Data (SPEC 3.5.0). Trạng thái kết nối, đồng bộ và thao tác dở dang nằm trong hộp cài đặt (bấm trạng thái kết nối ở thanh trên); log và lịch sử vẫn lưu ở backend.
- Lệnh không rõ kết quả không tự gửi lại. Hộp cài đặt có "Kiểm tra và hoàn tất" (dùng lại khóa thao tác cũ) và "Bỏ theo dõi".
- Trả/chuyển phòng bị từ chối nếu HotelOps đã trả phòng đó sau lần booking này vào ở, để không tác động khách sau.
- Chuyển phòng cần lý do tối thiểu 10 ký tự và chỉ nhận tình trạng phòng nguồn mà HotelOps hỗ trợ. Không sửa ngày đặt phòng.
- Đơn giá `DEMO-STD` 500.000 và `DEMO-SUITE` 1.000.000 VNĐ/đêm là giá mô phỏng (cấu hình `RoomRates`), không gửi sang HotelOps.
- Yêu cầu hỗ trợ khách chưa tích hợp.

**Đối soát:** nếu phòng đã được trả trực tiếp trên HotelOps, booking ở Simulator vẫn là đang lưu trú và có cảnh báo trong hộp cài đặt. Mở booking, chọn **Đóng booking đã trả trên HotelOps**: Simulator đọc lại HotelOps, chỉ đóng khi lần ở đã kết thúc, không gửi lệnh và không đổi trạng thái phòng.

### 0.2. Thiết lập một lần

1. **Database:** database đã có dữ liệu không tự nâng schema. Backup trước, rồi chạy một lần với `Database__AutoMigrate=true`. Chưa áp migration `HotelOpsIntegration` thì bản API mới không đọc được database cũ.
2. **Khóa tích hợp:** `start-integrated.ps1` tự gọi `scripts/set-hotelops-integration.ps1`. Script ghi `Integration:HotelOps:ApiKey` và `Integration:HotelOps:BaseUrl` (mặc định `http://127.0.0.1:5081`) vào User Secrets của Simulator, ghi `PmsIntegration:ApiKey` vào User Secrets của HotelOps, và bật `VITE_PMS_INTEGRATED` trong `frontend/.env.development.local` của HotelOps. Khóa không được in ra. Khóa đã có được dùng lại; hai khóa khác nhau thì dừng và không ghi gì; `-Rotate` đổi khóa cho cả hai.
3. **Khởi động:** nhấp đúp `START.bat` (`STOP.bat`, `RESTART.bat`) hoặc chạy `pwsh -File scripts/start-integrated.ps1` (repository HotelOps nằm cạnh repository này, hoặc truyền `-HotelOpsRoot`). Script kiểm tra công cụ và SQL Server, cài dependencies còn thiếu, chuẩn bị database còn thiếu (README, mục "Chạy Booking Simulator cùng HotelOps trên máy mới"), rồi mở cả hai hệ thống (Booking http://localhost:5174, HotelOps http://localhost:5173); `-Restart` sau khi đổi code backend, `-Stop` để dừng. Script tắt tác vụ nền (tự kết ca, nhắc quá hạn, lịch bảo trì), email và AI của HotelOps. User Secrets chỉ nạp ở môi trường `Development`; môi trường khác đặt hai khóa bằng biến môi trường hoặc kho bí mật.
4. **Chế độ:** có địa chỉ và khóa thì API tự chuyển sang `INTEGRATED` lúc khởi động. Mất kết nối không đổi chế độ. Còn cấu hình thì chế độ độc lập chọn bằng tay chỉ giữ đến lần khởi động sau.
5. **Bảo mật:** ai có khóa đều đổi được trạng thái lưu trú của mọi chi nhánh. HTTP chỉ dùng cho loopback; qua mạng phải dùng HTTPS và không tắt kiểm tra chứng chỉ.
6. **Sửa dữ liệu bằng `sqlcmd`:** sau migration, ghi vào bảng `Rooms` phải thêm cờ `-I` (index lọc yêu cầu `QUOTED_IDENTIFIER ON`), nếu không gặp lỗi `Msg 1934`.

---

## Cách đọc nhanh

| Bạn muốn biết | Xem mục |
| :--- | :--- |
| Hệ thống làm gì, chạy được gì khi không có HotelOps | Mục 1 |
| Ý nghĩa từng trạng thái phòng và booking | Mục 2 |
| Phòng đang ở trạng thái X thì làm được thao tác gì | Mục 3 |
| Trạng thái đổi sang trạng thái nào | Mục 4 |
| Chi tiết từng thao tác, lỗi trả về và ví dụ | Mục 5 |
| Câu hỏi nghiệp vụ hay gặp | Mục 6 |
| Sơ đồ luồng | Mục 7 |
| Màn hình và nút bấm | Mục 8 |
| API và bảng dữ liệu | Mục 9 |
| Bảng thống kê | Mục 10 |
| Điểm không nhất quán | Mục 11 |

**Ký hiệu:** ✅ cho phép · ❌ từ chối · ⚠️ có điều kiện · — không áp dụng (N/A).

---

## 1. Tổng quan

### 1.1. Mục đích

Booking Simulator là website nhỏ, độc lập, **mô phỏng phần đặt phòng của khách sạn** để kiểm thử luồng tích hợp với hệ thống **HotelOps** (bên ngoài). Simulator:

- Quản lý danh sách phòng (Room Board), booking, nhận phòng, trả phòng, chuyển phòng và hủy booking.
- Khi có sự kiện booking, **gửi sự kiện sang HotelOps** (outbound). Ví dụ: khách trả phòng thì báo HotelOps rằng phòng cần dọn.
- **Nhận trạng thái phòng từ HotelOps** (inbound), ví dụ "đang dọn", "chờ kiểm tra", "sẵn sàng", để biết phòng đã đón khách được chưa.
- Khi không có HotelOps thật, cho phép **tự mô phỏng** vòng dọn phòng (Simulation) và **reset dữ liệu**.

**Ngoài phạm vi:** nghiệp vụ Housekeeping nội bộ của HotelOps (phân công dọn, kiểm tra phòng…). Simulator chỉ nhận kết quả cuối cùng.

### 1.2. Hai chế độ vận hành (Integration Mode)

| Chế độ | Nhãn UI | Ý nghĩa |
| :--- | :--- | :--- |
| `STANDALONE` | "Chạy độc lập" | Không gọi HotelOps. Sự kiện outbound được lưu với trạng thái `PENDING` (chờ gửi). Được phép mô phỏng trạng thái phòng và reset. |
| `INTEGRATED` | "Tích hợp HotelOps" | Sau mỗi thao tác booking, gửi sự kiện sang HotelOps thật. Mô phỏng và reset bị từ chối. |

Giá trị khởi tạo (seed) là `STANDALONE`, URL `http://localhost:5300`, tên khóa `HOTELOPS_API_KEY` (`Infra/Persistence/SeedData.cs`).

### 1.3. Số lượng tổng hợp

Cách đếm chi tiết ở [Mục 10](#10-bảng-thống-kê-cuối).

| Hạng mục | Số lượng |
| :--- | :--- |
| Nhóm chức năng (theo SPEC FR-01..FR-15) | 15 |
| Thao tác ghi dữ liệu | 12: 6 nghiệp vụ booking, 3 tích hợp, 3 mô phỏng/quản trị |
| Thao tác chỉ đọc | 8 |
| Trạng thái phòng (`RoomStatus`) | 8 |
| Trạng thái booking (`BookingStatus`) | 4 |
| Trạng thái gửi/nhận sự kiện (`DeliveryStatus`) | 5 (3 outbound + 2 inbound) |
| Loại sự kiện (`BookingEventType`) | 6 (5 outbound + 1 inbound) |
| Màn hình chính / lớp phủ (modal, drawer) | 3 trang + 1 modal Settings / 4 loại lớp phủ |
| API endpoint | 20 |
| Bảng database | 6 |

### 1.4. Chạy độc lập và cần HotelOps thật

| Chức năng | Chạy được khi STANDALONE (không cần HotelOps) | Cần HotelOps thật |
| :--- | :--- | :--- |
| Room Board, danh sách và chi tiết booking | ✅ | — |
| Đặt phòng, nhận phòng, walk-in, trả phòng, chuyển phòng, hủy | ✅ (sự kiện ở `PENDING`) | — |
| Xem Integration Data, payload | ✅ | — |
| Mô phỏng vòng dọn phòng (Simulation) | ✅ | — (bị từ chối khi INTEGRATED) |
| Reset dữ liệu | ✅ | — (bị từ chối khi INTEGRATED) |
| Gửi sự kiện sang HotelOps và nhận `ACKNOWLEDGED` | ❌ | ✅ **Chưa có bằng chứng chạy với HotelOps thật** |
| Gửi lại (Retry) sự kiện `FAILED` | ❌ (bị từ chối khi STANDALONE) | ✅ |
| HotelOps đẩy trạng thái phòng (inbound) | Endpoint luôn hoạt động, nhưng cần cấu hình inbound key (KI-05) | ✅ **Chưa có bằng chứng** |

> **Lưu ý quan trọng:** hai test tích hợp thật (`Real_hotelops_acknowledges_outbound_event`, `Real_hotelops_pushes_room_status_to_simulator`) đang **SKIP**, trạng thái `[IN]` là **BLOCKED** (`plans/reports/report-261206-0208-bug-fix-final-verification.md`). Phần tích hợp mới được kiểm chứng bằng unit test và fake HTTP client phía Simulator. Tài liệu này **không khẳng định** tích hợp với HotelOps thật đã chạy được.

---

## 2. Trạng thái (enum) và thuộc tính boolean

Nguồn: `src/BookingSimulator.Api/Domain/Enums/*.cs`. Nhãn tiếng Việt lấy từ `web/src/lib/labels.ts`.

Các nhóm được tách rõ thành **trạng thái nghiệp vụ** (2.1–2.3), **phân loại / nguồn** (2.4–2.8), **chế độ hệ thống** (2.9), **thuộc tính boolean** (2.10) và **enum phục vụ giao diện** (2.11).

### 2.1. `RoomStatus` — trạng thái phòng (8)

| STT | Mã | Tên tiếng Việt | Ý nghĩa | Khi nào xuất hiện | Điều kiện thay đổi |
| :-: | :--- | :--- | :--- | :--- | :--- |
| 1 | `READY` | Sẵn sàng | Đã dọn và kiểm tra, **đón khách được** nếu không bị khóa | Seed (102, 104, 201, 301); mô phỏng; inbound đủ điều kiện; hủy booking đang giữ phòng; phòng nguồn nhánh `UNUSED_CONFIRMED` (STANDALONE, không khóa) | → RESERVED (đặt cùng ngày); → OCCUPIED (check-in, walk-in, phòng đích khi chuyển); → MAINTENANCE (mô phỏng); → trạng thái khác qua inbound |
| 2 | `RESERVED` | Đã đặt | Phòng READY đang được **giữ** cho một booking đến hạn hôm nay (`CurrentBookingId` = booking đó) | Đặt phòng với ngày nhận = hôm nay trên phòng READY, chưa ai giữ, không khóa | → OCCUPIED khi chính booking đó nhận phòng; → READY khi hủy booking giữ phòng (kể cả khi phòng đang khóa, cờ khóa giữ nguyên); → MAINTENANCE (mô phỏng) hoặc trạng thái khác READY qua inbound: **nhả giữ**, booking vẫn RESERVED |
| 3 | `OCCUPIED` | Có khách | Có khách đang lưu trú | Check-in, walk-in, chuyển phòng (phòng đích) | → DIRTY khi trả phòng; khi chuyển đi, phòng nguồn theo nhánh (READY / INSPECTION / DIRTY / MAINTENANCE). **Được bảo vệ:** HotelOps không ghi đè (`ROOM_STATE_CONFLICT`), mô phỏng không đổi được |
| 4 | `DIRTY` | Bẩn | Phòng cần dọn | Trả phòng; phòng nguồn nhánh `USED`; seed (101, 103, 202, 302); phòng mới; migration đổi `AVAILABLE` cũ thành DIRTY; inbound; mô phỏng từ INSPECTION/MAINTENANCE | → CLEANING / INSPECTION / READY / MAINTENANCE qua mô phỏng; → trạng thái khác qua inbound |
| 5 | `CLEANING` | Đang dọn | Đang dọn | Mô phỏng; inbound | → CLEANING / INSPECTION / READY / MAINTENANCE (mô phỏng); → trạng thái khác (inbound) |
| 6 | `INSPECTION` | Chờ kiểm tra | Chờ kiểm tra | Mô phỏng; inbound; phòng nguồn nhánh `INSPECTION_REQUIRED`, hoặc `UNUSED_CONFIRMED` khi INTEGRATED / phòng khóa | → CLEANING / INSPECTION / READY / DIRTY / MAINTENANCE (mô phỏng); → trạng thái khác (inbound) |
| 7 | `MAINTENANCE` | Đang bảo trì | Phòng có sự cố kỹ thuật, **không bán, không đón khách, không làm phòng đích** | Seed (203); phòng nguồn nhánh `MAINTENANCE_REQUIRED`; mô phỏng; inbound HotelOps | → DIRTY / CLEANING / INSPECTION / OUT_OF_SERVICE (mô phỏng); → READY chỉ khi mô phỏng có `maintenanceResolved = true`; → trạng thái khác qua inbound |
| 8 | `OUT_OF_SERVICE` | Ngưng sử dụng | Không bán, không đón khách | Seed (204); inbound; mô phỏng từ MAINTENANCE | Chỉ inbound HotelOps hoặc reset mới đổi được (không có luồng OUT_OF_SERVICE mới trong Simulator) |

`IsBlocked` là cờ **độc lập** với trạng thái: phòng MAINTENANCE không tự bị khóa và phòng khóa không tự thành MAINTENANCE. `AVAILABLE` đã bị bỏ: migration `RoomStatusV2` đổi mọi dòng `AVAILABLE` thành `DIRTY` (không đổi booking, turnover, khóa).

**Tổng: 8 trạng thái phòng.**

### 2.2. `BookingStatus` — trạng thái booking (4)

| STT | Mã | Tên tiếng Việt | Ý nghĩa | Khi nào xuất hiện | Điều kiện thay đổi |
| :-: | :--- | :--- | :--- | :--- | :--- |
| 1 | `RESERVED` | Đã đặt | Đã đặt trước, khách chưa đến | `Booking.Create` (luôn tạo ở trạng thái này) | → IN_HOUSE (check-in); → CANCELLED (hủy) |
| 2 | `IN_HOUSE` | Đang lưu trú | Khách đang ở | Check-in; walk-in | → CHECKED_OUT (trả phòng). Chuyển phòng giữ nguyên IN_HOUSE |
| 3 | `CHECKED_OUT` | Đã trả phòng | Kết thúc lưu trú | Check-out | Trạng thái cuối |
| 4 | `CANCELLED` | Đã hủy | Bị hủy trước khi nhận phòng | Cancel | Trạng thái cuối |

**Tổng: 4.** Booking "đang hoạt động" (`Booking.IsActive`) là `RESERVED` hoặc `IN_HOUSE`; chỉ booking đang hoạt động mới được tính khi kiểm tra trùng lịch.

### 2.3. `DeliveryStatus` — trạng thái gửi/nhận sự kiện (5)

| STT | Mã | Tên tiếng Việt | Hướng | Ý nghĩa | Khi nào xuất hiện | Điều kiện thay đổi |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `PENDING` | Chờ gửi | OUTBOUND | Sự kiện đã lưu, chưa gửi | `BookingEvent.CreateOutbound`. Ở STANDALONE sự kiện **giữ nguyên** PENDING | → ACKNOWLEDGED / FAILED sau lần gửi (chỉ ở INTEGRATED) |
| 2 | `ACKNOWLEDGED` | HotelOps đã nhận | OUTBOUND | HotelOps trả 202, hoặc 200 với `{"duplicate":true}` | Sau khi gửi hoặc gửi lại | Trạng thái cuối |
| 3 | `FAILED` | Gửi lỗi | OUTBOUND | Gửi thất bại (mã HTTP khác, timeout, lỗi kết nối, thiếu key, URL sai) | Sau khi gửi hoặc gửi lại | → ACKNOWLEDGED / FAILED khi Retry (chỉ ở INTEGRATED) |
| 4 | `RECEIVED` | Đã nhận | INBOUND | Trạng thái phòng từ HotelOps (hoặc từ mô phỏng) đã được chấp nhận | Inbound hợp lệ; mô phỏng | Trạng thái cuối |
| 5 | `REJECTED` | Từ chối | INBOUND | Inbound bị từ chối do vi phạm quy tắc; `LastError` = "MÃ: thông điệp" | Inbound sai quy tắc | → RECEIVED nếu HotelOps gửi lại **cùng eventId** và lần này hợp lệ (cập nhật bản ghi cũ, `Attempts` + 1) |

**Tổng: 5** (3 outbound + 2 inbound).

### 2.4. `BookingSource` — nguồn booking (2)

| STT | Mã | Tên tiếng Việt | Ý nghĩa | Khi nào xuất hiện | Thay đổi |
| :-: | :--- | :--- | :--- | :--- | :--- |
| 1 | `RESERVATION` | Đặt trước | Tạo bằng form đặt phòng | `CreateReservationHandler` | Không đổi |
| 2 | `WALK_IN` | Walk-in | Khách đến trực tiếp, nhận phòng ngay | `WalkInHandler` | Không đổi |

**Tổng: 2.**

### 2.5. `BookingEventType` — loại sự kiện (6)

| STT | Mã | Tên tiếng Việt | Hướng | Phát sinh bởi | `roomStatus` trong payload |
| :-: | :--- | :--- | :--- | :--- | :--- |
| 1 | `RESERVATION` | Đặt phòng | OUTBOUND | Đặt phòng | Trạng thái phòng sau thao tác |
| 2 | `CHECK_IN` | Nhận phòng | OUTBOUND | Check-in **và walk-in** (không có loại WALK_IN riêng) | `OCCUPIED` |
| 3 | `CHECK_OUT` | Trả phòng | OUTBOUND | Check-out | `DIRTY` (turnover mới) |
| 4 | `ROOM_MOVE` | Chuyển phòng | OUTBOUND | Chuyển phòng | Trạng thái **phòng nguồn** sau chuyển theo nhánh (READY / INSPECTION / DIRTY / MAINTENANCE), turnover mới |
| 5 | `CANCELLATION` | Hủy booking | OUTBOUND | Hủy | Trạng thái phòng sau thao tác |
| 6 | `ROOM_STATUS` | Trạng thái phòng | INBOUND | HotelOps gửi trạng thái, hoặc mô phỏng | Trạng thái nhận được |

**Tổng: 6** (5 outbound + 1 inbound).

### 2.6. `EventDirection` — hướng sự kiện (2)

| STT | Mã | Nhãn UI | Ý nghĩa |
| :-: | :--- | :--- | :--- |
| 1 | `OUTBOUND` | "Gửi đi" / "Gửi HotelOps" | Simulator → HotelOps |
| 2 | `INBOUND` | "Nhận về" / "Nhận từ HotelOps" | HotelOps (hoặc mô phỏng) → Simulator |

**Tổng: 2.** Khóa duy nhất của sự kiện là cặp `(EventId, Direction)`.

### 2.7. `InspectionResult` — kết quả kiểm tra phòng (3)

| STT | Mã | Ý nghĩa | Vai trò |
| :-: | :--- | :--- | :--- |
| 1 | `PASSED` | Đạt kiểm tra | **Bắt buộc** khi HotelOps gửi `READY` |
| 2 | `FAILED` | Không đạt | READY bị từ chối; được phép gửi để báo cần làm lại (rework) |
| 3 | `NOT_APPLICABLE` | Không áp dụng | Dùng cho trạng thái chưa đến bước kiểm tra |

**Tổng: 3.** Chỉ có trong payload inbound và `InboundReceipt.Inspection`.

### 2.8. `StatusSource` — nguồn của trạng thái phòng hiện tại (4)

| STT | Mã | Nhãn UI | Ý nghĩa | Gán bởi |
| :-: | :--- | :--- | :--- | :--- |
| 1 | `SEED` | "Dữ liệu mẫu" | Trạng thái lấy từ seed | Seed, `Room.ResetFrom` |
| 2 | `SIMULATOR` | "Simulator" | Do thao tác booking đổi | `Reserve`, `Occupy`, `ReleaseDirty`, `ReleaseReservation`, `ReleaseAfterMove` |
| 3 | `SIMULATED` | (mã gốc) | Do mô phỏng vòng dọn | `ApplySimulatedStatus` |
| 4 | `HOTELOPS` | (mã gốc) | Do HotelOps gửi inbound | `ApplyHotelOpsStatus` |

**Tổng: 4.** Reset **giữ nguyên** phòng có nguồn `HOTELOPS`.

### 2.9. `IntegrationMode` — chế độ hệ thống (2)

| STT | Mã | Nhãn UI | Ý nghĩa | Đổi bằng |
| :-: | :--- | :--- | :--- | :--- |
| 1 | `STANDALONE` | "Chạy độc lập" | Không gọi HotelOps; cho phép mô phỏng và reset | `PUT /api/simulation/mode` |
| 2 | `INTEGRATED` | "Tích hợp HotelOps" | Gửi sự kiện thật; cho phép retry | `PUT /api/simulation/mode` |

**Tổng: 2.** Đây là **chế độ hệ thống**, không phải trạng thái nghiệp vụ.

### 2.10. Thuộc tính boolean

| STT | Thuộc tính | Loại | Nơi định nghĩa | Ý nghĩa | Điều kiện đúng (`true`) / thay đổi |
| :-: | :--- | :--- | :--- | :--- | :--- |
| 1 | `Room.IsBlocked` | Lưu DB | `Domain/Entities/Room.cs` | Phòng bị khóa (sự cố, chặn bán) | Seed (104 = true). Chỉ đổi bởi inbound HotelOps (`blocked`) hoặc reset về seed |
| 2 | `Room.IsSellable` | Tính toán | `Room.cs` | Được bán (đặt phòng) | `!IsBlocked && Status != OUT_OF_SERVICE` |
| 3 | `Room.CanBeHeld` | Tính toán | `Room.cs` | Có thể giữ cho booking cùng ngày | `Status == READY && !IsBlocked && CurrentBookingId == null` |
| 4 | `Room.IsHeldBy(id)` | Tính toán (hàm) | `Room.cs` | Phòng đang giữ cho booking `id` | `Status == RESERVED && CurrentBookingId == id` |
| 5 | `Room.CanHost(n)` | Tính toán (hàm) | `Room.cs` | Chứa đủ `n` khách | `n <= Capacity` |
| 6 | `IsReadyForGuest` | Trả về API | `UseCase/Rooms/RoomBoardQuery.cs` | "Đón khách được" trên Room Board | `!IsBlocked && Status == READY` |
| 7 | `Booking.IsActive` | Tính toán | `Booking.cs` | Booking còn hiệu lực | `Status` là `RESERVED` hoặc `IN_HOUSE` |
| 8 | `BookingEvent.CanRetry` | Tính toán | `BookingEvent.cs` | Gửi lại được | `Direction == OUTBOUND && Status == FAILED` |
| 9 | `cleaningCompleted` | Payload inbound | `Interface/Contracts/IntegrationContracts.cs` | HotelOps báo đã dọn xong | Bắt buộc `true` để READY được chấp nhận |
| 10 | `blocked` | Payload inbound | như trên | HotelOps báo phòng bị khóa | Được đồng bộ vào `Room.IsBlocked`; READY + `blocked=true` bị từ chối |
| 11 | `hasOpenIssue` | Payload inbound | như trên | Còn sự cố mở | READY + `hasOpenIssue=true` bị từ chối |
| 12 | `idempotent` | Trả về API | `BookingActionResult` | Thao tác đã thực hiện trước đó, không làm lại | `true` khi check-in/check-out/chuyển phòng lặp lại |
| 13 | `apiKeyConfigured` | Trả về API | `SimulationModeService` | Đã cấu hình khóa outbound | Có giá trị cho tên khóa `ApiKeyRef` (không trả giá trị khóa) |
| 14 | `accepted` / `applied` / `duplicate` | Trả về API | `ApplyInboundRoomStatusHandler` | Kết quả inbound | Xem Mục 5.13 |
| 15 | `confirm` | Body request | Reset | Xác nhận reset | Bắt buộc `true` |
| 15a | `unusedConfirmed` | Body request | Room Move | Xác nhận phòng nguồn chưa sử dụng | Bắt buộc `true` với nhánh `UNUSED_CONFIRMED` |
| 15b | `maintenanceResolved` | Body request | Simulation | Xác nhận sự cố bảo trì đã xử lý | Bắt buộc `true` khi mô phỏng MAINTENANCE → READY |
| 16 | `simulated` | Payload sự kiện mô phỏng | `SimulateRoomStatusHandler` | Đánh dấu sự kiện do mô phỏng | Luôn `true` |

**Tổng: 18 boolean**, gồm 1 lưu trong DB (`IsBlocked`), 7 tính toán hoặc dạng hàm (2–8), 3 cờ trong payload inbound (9–11), 3 nhóm trong response (12–14), 3 cờ trong request (15, 15a, 15b) và 1 cờ trong payload mô phỏng (16). Dòng 14 gồm 3 cờ nhưng chỉ đếm là 1 nhóm.

### 2.11. Enum phục vụ giao diện / phân loại (không phải trạng thái nghiệp vụ)

| Enum | Giá trị | Số lượng | Nguồn |
| :--- | :--- | :-: | :--- |
| `RoomAction` | `RESERVE`, `CHECK_IN`, `CHECK_OUT`, `WALK_IN`, `MOVE`, `CANCEL` | 6 | `UseCase/Rooms/RoomBoardQuery.cs` |
| `FieldClass` | `VERIFIED_FROM_REPORT`, `SIMULATOR_PROPOSED`, `NEW_INTEGRATION_CONTRACT` | 3 | `PayloadFieldClassification` (Integration Data) |
| `SourceRoomCondition` | `UNUSED_CONFIRMED` ("Chưa sử dụng (đã xác nhận)"), `INSPECTION_REQUIRED` ("Cần kiểm tra"), `USED` ("Đã sử dụng"), `MAINTENANCE_REQUIRED` ("Cần bảo trì") | 4 | `Domain/Enums/SourceRoomCondition.cs`; tình trạng phòng nguồn khi chuyển phòng |

**Tổng: 3 enum, 13 giá trị.**

---

## 3. Ma trận Room Status × Thao tác

Nguồn: các handler trong `src/BookingSimulator.Api/UseCase/`. Mỗi ô ghi kết quả **theo trạng thái phòng**, với giả định các điều kiện khác (ngày, sức chứa, trùng lịch) đều hợp lệ.

### 3.1. Ma trận chính

| Room Status ↓ / Thao tác → | Reservation | Check-in | Walk-in | Check-out | Room Move In (phòng đích) | Room Move Out (phòng nguồn) | Cancellation | Simulation (phòng nguồn) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `READY` | ⚠️ (1) | ⚠️ (3) | ⚠️ (8) | — (2) | ⚠️ (8) | — (2) | ⚠️ (6) | ⚠️ (7) chỉ → MAINTENANCE |
| `RESERVED` | ⚠️ (1) | ⚠️ (3) | ❌ `ROOM_NOT_READY` | — (2) | ❌ `ROOM_NOT_READY` | — (2) | ⚠️ (6) | ⚠️ (7) chỉ → MAINTENANCE, nhả giữ |
| `OCCUPIED` | ⚠️ (1) | ❌ `ROOM_NOT_READY` | ❌ `ROOM_NOT_READY` | ✅ (4) | ❌ `ROOM_NOT_READY` | ✅ (5) | ⚠️ (6) | ❌ `VALIDATION_ERROR` |
| `DIRTY` | ⚠️ (1) | ❌ `ROOM_NOT_READY` | ❌ `ROOM_NOT_READY` | — (2) | ❌ `ROOM_NOT_READY` | — (2) | ⚠️ (6) | ✅ (7) |
| `CLEANING` | ⚠️ (1) | ❌ `ROOM_NOT_READY` | ❌ `ROOM_NOT_READY` | — (2) | ❌ `ROOM_NOT_READY` | — (2) | ⚠️ (6) | ✅ (7) |
| `INSPECTION` | ⚠️ (1) | ❌ `ROOM_NOT_READY` | ❌ `ROOM_NOT_READY` | — (2) | ❌ `ROOM_NOT_READY` | — (2) | ⚠️ (6) | ✅ (7) |
| `MAINTENANCE` | ❌ `ROOM_BLOCKED` | ❌ `ROOM_NOT_READY` | ❌ `ROOM_NOT_READY` | — (2) | ❌ `ROOM_NOT_READY` | — (2) | ⚠️ (6) | ✅ (7); → READY cần `maintenanceResolved` |
| `OUT_OF_SERVICE` | ❌ `ROOM_BLOCKED` | ❌ `ROOM_NOT_READY` | ❌ `ROOM_NOT_READY` | — (2) | ❌ `ROOM_NOT_READY` | — (2) | ⚠️ (6) | ❌ `VALIDATION_ERROR` |

Ngoài ra, **inbound từ HotelOps** theo trạng thái phòng hiện tại:

| Room Status hiện tại | Inbound HotelOps |
| :--- | :--- |
| `OCCUPIED` | ❌ `ROOM_STATE_CONFLICT`. Không ghi đè; sự kiện lưu `REJECTED` |
| `RESERVED` (đang giữ) + READY | ✅ Giữ nguyên RESERVED, cập nhật turnover/blocked |
| `RESERVED` (đang giữ) + trạng thái khác (kể cả MAINTENANCE) | ✅ Nhả giữ phòng (booking vẫn RESERVED), áp trạng thái mới |
| Các trạng thái còn lại | ✅ Áp trạng thái mới trong {DIRTY, CLEANING, INSPECTION, READY, OUT_OF_SERVICE, MAINTENANCE} (READY phải đủ điều kiện, xem 5.12) |

### 3.2. Giải thích điều kiện

| Ký hiệu | Điều kiện |
| :-: | :--- |
| (1) | **Reservation** bị từ chối `ROOM_BLOCKED` khi phòng `MAINTENANCE` hoặc không `IsSellable` (khóa, `OUT_OF_SERVICE`); các trạng thái khác được đặt. Phải hợp lệ về ngày (nhận ≥ hôm nay, trả > nhận), sức chứa và **không trùng lịch** với booking RESERVED/IN_HOUSE khác của phòng. Nếu ngày nhận = hôm nay **và** phòng `CanBeHeld` (READY, không khóa, chưa giữ) thì phòng chuyển sang `RESERVED`. Các trường hợp còn lại giữ nguyên trạng thái phòng. |
| (2) | Check-out và Move Out không kiểm tra trạng thái phòng mà kiểm tra **booking phải IN_HOUSE**. Trong thực tế booking IN_HOUSE luôn ở phòng `OCCUPIED`, vì HotelOps không ghi đè được OCCUPIED, nên các ô khác là N/A. |
| (3) | **Check-in:** booking phải `RESERVED`; hôm nay trong khoảng `[CheckInDate, CheckOutDate)`; phòng không khóa; phòng `READY` và chưa giữ cho ai (`CurrentBookingId` rỗng), **hoặc** phòng `RESERVED` giữ cho chính booking này. Nếu phòng RESERVED giữ cho booking khác thì `ROOM_NOT_READY`. Không trùng lịch với booking khác. |
| (4) | **Check-out:** booking `IN_HOUSE`. Phòng → `DIRTY`, `TurnoverNo` + 1, nhả `CurrentBookingId`. |
| (5) | **Move Out:** phòng nguồn theo `sourceRoomCondition`: `UNUSED_CONFIRMED` → READY (chỉ khi STANDALONE và phòng nguồn không khóa, ngược lại INSPECTION); `INSPECTION_REQUIRED` → INSPECTION; `USED` → DIRTY; `MAINTENANCE_REQUIRED` → MAINTENANCE. Turnover phòng nguồn + 1 ở mọi nhánh. |
| (6) | **Cancellation** không phụ thuộc trạng thái phòng; booking phải `RESERVED`. Phòng **chỉ** về `READY` nếu đang `RESERVED` **giữ cho chính booking này** (kể cả khi phòng khóa; cờ khóa giữ nguyên); các trường hợp khác phòng giữ nguyên. Không bao giờ thành DIRTY và không đổi turnover. |
| (7) | **Simulation:** chế độ phải `STANDALONE`; chuyển đổi phải nằm trong bảng ở 5.14; đích = `READY` thì phòng không được khóa; MAINTENANCE → READY cần `maintenanceResolved = true`. **Không** bắt buộc thứ tự (DIRTY → READY trực tiếp được phép). |
| (8) | **Walk-in / Move In:** phòng `READY` và không khóa (`MAINTENANCE` bị chặn riêng với thông báo "đang bảo trì"); đủ sức chứa; không trùng lịch (walk-in: từ hôm nay đến ngày trả; move: phần lưu trú của booking, trừ chính nó). |

### 3.3. Ảnh hưởng của `IsBlocked`, `CurrentBookingId` và trùng lịch

| Yếu tố | Reservation | Check-in | Walk-in | Move In | Check-out | Cancel | Simulation → READY | Inbound READY |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `IsBlocked = true` | ❌ `ROOM_BLOCKED` | ❌ `ROOM_BLOCKED` | ❌ `ROOM_BLOCKED` | ❌ `ROOM_BLOCKED` | Không ảnh hưởng (nhánh `UNUSED_CONFIRMED` → INSPECTION) | Phòng giữ cho booking này vẫn về READY, cờ khóa giữ nguyên | ❌ `READY_CONDITION_NOT_MET` | ❌ `READY_CONDITION_NOT_MET` |
| `CurrentBookingId` là booking khác | Không ảnh hưởng (chỉ không giữ phòng) | ❌ `ROOM_NOT_READY` | ❌ (phòng RESERVED) | ❌ (phòng RESERVED) | — | Không nhả giữ | — | READY giữ nguyên hold |
| Trùng lịch | ❌ `BOOKING_OVERLAP` | ❌ `BOOKING_OVERLAP` | ❌ `BOOKING_OVERLAP` | ❌ `BOOKING_OVERLAP` | Không kiểm tra | Không kiểm tra | — | — |
| Sức chứa vượt | ❌ `GUEST_COUNT_EXCEEDS_CAPACITY` | Không kiểm tra lại | ❌ | ❌ | — | — | — | — |

**Quy tắc trùng lịch** (`Infra/Persistence/Repositories/BookingRepository.HasOverlapAsync`): cùng phòng, booking `RESERVED` hoặc `IN_HOUSE`, và `existing.CheckIn < new.CheckOut && existing.CheckOut > new.CheckIn`. Hai booking **nối tiếp** (ngày trả của booking trước = ngày nhận của booking sau) **được phép**. Booking đã hủy hoặc đã trả phòng không chiếm lịch.

---

## 4. Chuyển trạng thái

Chỉ liệt kê các chuyển đổi **đã được hiện thực trong code**.

### 4.1. Chuyển trạng thái phòng

| # | Từ | Sang | Thao tác | Phương thức (`Room.cs`) | Điều kiện chính | Turnover | Nguồn |
| :-: | :--- | :--- | :--- | :--- | :--- | :-: | :--- |
| R1 | READY | RESERVED | Đặt phòng cùng ngày | `Reserve` | `CanBeHeld`, ngày nhận = hôm nay | = | SIMULATOR |
| R2 | READY | OCCUPIED | Check-in (không giữ) / walk-in / Move In | `Occupy` | Không khóa, đủ điều kiện ngày | = | SIMULATOR |
| R3 | RESERVED | OCCUPIED | Check-in của booking giữ phòng | `Occupy` | `IsHeldBy(booking)` | = | SIMULATOR |
| R4 | RESERVED | READY | Hủy booking giữ phòng | `ReleaseReservation` | `IsHeldBy` (khóa không chặn; cờ khóa giữ nguyên) | = | SIMULATOR |
| R5 | OCCUPIED | DIRTY | Check-out | `ReleaseDirty` | Booking IN_HOUSE | **+1** | SIMULATOR |
| R5b | OCCUPIED | READY / INSPECTION / DIRTY / MAINTENANCE | Move Out (theo `sourceRoomCondition`) | `ReleaseAfterMove` | Booking IN_HOUSE, phòng đích hợp lệ | **+1** | SIMULATOR |
| R6 | Theo bảng 5.14 (DIRTY, CLEANING, INSPECTION, MAINTENANCE, READY, RESERVED) | Theo bảng 5.14 | Mô phỏng | `ApplySimulatedStatus` | STANDALONE; READY cần không khóa; MAINTENANCE → READY cần `maintenanceResolved`; rời RESERVED thì nhả giữ | = | SIMULATED |
| R7 | Mọi trạng thái trừ OCCUPIED | DIRTY / CLEANING / INSPECTION / READY / OUT_OF_SERVICE / MAINTENANCE | Inbound HotelOps | `ApplyHotelOpsStatus` | Không stale; READY đủ điều kiện | = max(cũ, nhận) | HOTELOPS |
| R8 | RESERVED (đang giữ) | RESERVED (giữ nguyên) | Inbound READY | (chỉ cập nhật turnover/blocked) | READY đủ điều kiện | = max | (giữ nguồn cũ) |
| R9 | RESERVED (đang giữ) | Trạng thái nhận được | Inbound khác READY | `DetachBooking` + `ApplyHotelOpsStatus` | — | = max | HOTELOPS |
| R10 | Bất kỳ (nguồn ≠ HOTELOPS) | Trạng thái seed | Reset | `ResetFrom` | STANDALONE, `confirm=true` | = seed | SEED |

> `AVAILABLE` và `Room.ReleaseAvailable` đã bị xóa khỏi code (grep không còn kết quả ngoài migration).

```mermaid
stateDiagram-v2
    [*] --> READY: seed
    [*] --> DIRTY: seed / phòng mới
    [*] --> MAINTENANCE: seed
    [*] --> OUT_OF_SERVICE: seed
    READY --> RESERVED: Đặt phòng hôm nay (R1)
    READY --> OCCUPIED: Check-in / Walk-in / Move In (R2)
    RESERVED --> OCCUPIED: Check-in booking giữ phòng (R3)
    RESERVED --> READY: Hủy booking giữ phòng (R4)
    OCCUPIED --> DIRTY: Check-out / Move Out USED, turnover+1
    OCCUPIED --> INSPECTION: Move Out INSPECTION_REQUIRED (hoặc UNUSED khi INTEGRATED/khóa)
    OCCUPIED --> READY: Move Out UNUSED_CONFIRMED (STANDALONE, không khóa)
    OCCUPIED --> MAINTENANCE: Move Out MAINTENANCE_REQUIRED
    DIRTY --> CLEANING: Mô phỏng / Inbound
    DIRTY --> READY: Mô phỏng / Inbound
    CLEANING --> INSPECTION: Mô phỏng / Inbound
    INSPECTION --> READY: Mô phỏng / Inbound
    INSPECTION --> DIRTY: Mô phỏng / Inbound
    READY --> MAINTENANCE: Mô phỏng / Inbound
    RESERVED --> MAINTENANCE: Mô phỏng / Inbound, nhả giữ
    MAINTENANCE --> READY: Mô phỏng (maintenanceResolved) / Inbound đủ điều kiện
    MAINTENANCE --> DIRTY: Mô phỏng / Inbound
    MAINTENANCE --> OUT_OF_SERVICE: Mô phỏng / Inbound
    OUT_OF_SERVICE --> DIRTY: Inbound HotelOps
```

*Sơ đồ rút gọn:* inbound HotelOps có thể đưa mọi trạng thái (trừ OCCUPIED) sang DIRTY, CLEANING, INSPECTION, READY, OUT_OF_SERVICE hoặc MAINTENANCE. Sơ đồ chỉ vẽ một số cạnh tiêu biểu để dễ đọc.

### 4.2. Chuyển trạng thái booking

| # | Từ | Sang | Thao tác | Phương thức (`Booking.cs`) | Điều kiện |
| :-: | :--- | :--- | :--- | :--- | :--- |
| B1 | (mới) | RESERVED | Đặt phòng | `Booking.Create` | Xem 5.1 |
| B2 | (mới) | IN_HOUSE | Walk-in | `Create` rồi `CheckIn` | Xem 5.3 |
| B3 | RESERVED | IN_HOUSE | Check-in | `CheckIn(now)` | Xem 5.2 |
| B4 | RESERVED | CANCELLED | Hủy | `Cancel(now)` | Booking RESERVED |
| B5 | IN_HOUSE | CHECKED_OUT | Check-out | `CheckOut(now)` | Booking IN_HOUSE |
| B6 | IN_HOUSE | IN_HOUSE (đổi `RoomId`) | Chuyển phòng | `MoveTo(roomId, now)` | Xem 5.5 |

```mermaid
stateDiagram-v2
    [*] --> RESERVED: Đặt phòng (B1)
    [*] --> IN_HOUSE: Walk-in (B2)
    RESERVED --> IN_HOUSE: Check-in (B3)
    RESERVED --> CANCELLED: Hủy (B4)
    IN_HOUSE --> IN_HOUSE: Chuyển phòng (B6)
    IN_HOUSE --> CHECKED_OUT: Check-out (B5)
    CHECKED_OUT --> [*]
    CANCELLED --> [*]
```

Không có chuyển đổi nào khác: không hủy được booking IN_HOUSE, không có no-show và không gia hạn.

### 4.3. Chuyển trạng thái gửi sự kiện (Delivery)

| # | Từ | Sang | Khi nào | Nơi xử lý |
| :-: | :--- | :--- | :--- | :--- |
| D1 | (mới) | PENDING | Thao tác booking thành công (outbound) | `BookingEvent.CreateOutbound` |
| D2 | PENDING | ACKNOWLEDGED | INTEGRATED, HotelOps trả 202 hoặc 200 `{"duplicate":true}` | `DeliverOutboundEventHandler.DeliverAsync` |
| D3 | PENDING | FAILED | INTEGRATED, gửi lỗi | như trên |
| D4 | FAILED | ACKNOWLEDGED / FAILED | Retry ở INTEGRATED | `RetryOutboundEventHandler` |
| D5 | (mới) | RECEIVED | Inbound hợp lệ, hoặc mô phỏng | `BookingEvent.CreateInbound` |
| D6 | (mới) | REJECTED | Inbound vi phạm quy tắc | như trên |
| D7 | REJECTED | RECEIVED / REJECTED | HotelOps gửi lại cùng `eventId` | `RecordInboundResult` |

PENDING ở chế độ STANDALONE **không bao giờ tự gửi**, kể cả sau khi chuyển sang INTEGRATED (Retry chỉ nhận FAILED).

```mermaid
stateDiagram-v2
    [*] --> PENDING: Outbound tạo trong transaction
    PENDING --> ACKNOWLEDGED: INTEGRATED, 202 hoặc 200 duplicate
    PENDING --> FAILED: INTEGRATED, lỗi
    FAILED --> ACKNOWLEDGED: Retry thành công
    FAILED --> FAILED: Retry lỗi
    [*] --> RECEIVED: Inbound hợp lệ / mô phỏng
    [*] --> REJECTED: Inbound sai quy tắc
    REJECTED --> RECEIVED: Gửi lại cùng eventId, hợp lệ
```

### 4.4. Các nhóm khác

| Đối tượng | Từ | Sang | Khi nào |
| :--- | :--- | :--- | :--- |
| `Room.TurnoverNo` | n | n + 1 | Check-out (`ReleaseDirty`), Move Out (`ReleaseAfterMove`, mọi nhánh); phòng đích không đổi |
| `Room.TurnoverNo` | n | max(n, m) | Inbound với turnover m ≥ n |
| `Room.TurnoverNo` | n | seed (1) | Reset (phòng không phải nguồn HOTELOPS) |
| `Room.IsBlocked` | x | giá trị `blocked` nhận được | Inbound được chấp nhận |
| `Room.IsBlocked` | x | seed | Reset (phòng không phải nguồn HOTELOPS) |
| `Room.CurrentBookingId` | null | bookingId | `Reserve`, `Occupy` |
| `Room.CurrentBookingId` | bookingId | null | `ReleaseDirty`, `ReleaseAfterMove`, `ReleaseReservation`, `DetachBooking`, mô phỏng rời RESERVED, reset |
| `IntegrationSetting.Mode` | STANDALONE ↔ INTEGRATED | | `PUT /api/simulation/mode` |

---

## 5. Chi tiết từng thao tác

Mọi thao tác ghi đều chạy trong `IUnitOfWork.ExecuteSerializableAsync` (`Infra/Persistence/UnitOfWork.cs`). Transaction **Serializable** được thử lại tối đa 3 lần khi gặp deadlock (SQL 1205, 3960) hoặc `DbUpdateConcurrencyException`. Hết lượt thì trả `CONCURRENCY_CONFLICT` (409). Lỗi khi commit không được thử lại.

"Hôm nay" (business date) = `LocalTime.TodayLocal`, tức ngày theo múi giờ **Asia/Ho_Chi_Minh**. Thời điểm (timestamp) lưu ở UTC. Chi nhánh mặc định là `HotelDefaults.BranchCode = "HCM"`.

Các lỗi chung không lặp lại ở từng mục:

| Mã | Khi nào |
| :--- | :--- |
| `VALIDATION_ERROR` (400) | Body sai kiểu, thiếu trường bắt buộc, vượt độ dài, hoặc enum gửi dạng số |
| `CONCURRENCY_CONFLICT` (409) | Hết 3 lần thử lại |
| `INTERNAL_ERROR` (500) | Lỗi không lường trước |

### 5.0. Thông tin booking v3 (FR-15, áp dụng cho 5.1–5.3 và 5.8)

Từ SPEC 3.0.x, Reservation và Walk-in nhận thêm thông tin khách/đặt phòng; backend chuẩn hóa bằng `BookingInputValidator` (`UseCase/Bookings/BookingGuestInfo.cs`) và **không bao giờ đưa giá trị khách nhập vào thông báo lỗi** (NFR-018).

| Trường | Reservation | Walk-in | Quy tắc |
| :--- | :-: | :-: | :--- |
| `guestName` | Bắt buộc | Bắt buộc | 1..120 ký tự |
| `guestPhone` | Bắt buộc | Bắt buộc | 7..15 chữ số, ≤ 20 ký tự, chỉ gồm số, `+ - . ( )` và khoảng trắng |
| `guestEmail` | Tùy chọn | Tùy chọn | ≤ 254 ký tự, đúng định dạng email |
| `guestIdNumber` (CCCD/hộ chiếu) | Tùy chọn | **Bắt buộc** (`GUEST_ID_REQUIRED`) | 6..30 ký tự chữ-số; Reservation thiếu thì phải bổ sung khi nhận phòng (5.2) |
| `bookingChannel` | Chọn từ danh sách | Luôn `DIRECT_WALK_IN` | `WALK_UP_HOTLINE`, `BOOKING_COM`, `AGODA`, `COMPANY`, `ZALO_FACEBOOK`, `OTHER`, `DIRECT_WALK_IN` |
| `otaReference` | Chỉ với `BOOKING_COM`/`AGODA` | — | ≤ 50 ký tự; kênh khác mà có giá trị → `VALIDATION_ERROR` |
| `adultCount` / `childCount` | ≥ 1 / ≥ 0 | ≥ 1 / ≥ 0 | `guestCount = adultCount + childCount` (gửi `guestCount` lệch → `VALIDATION_ERROR`); tổng ≤ sức chứa |
| `expectedArrivalTime` | Tùy chọn (mặc định 14:00) | Không được gửi | Dạng `HH:mm` |
| `expectedDepartureTime` | Tùy chọn (mặc định 12:00) | Tùy chọn (mặc định 12:00) | Dạng `HH:mm` |
| `depositAmount` | Tùy chọn | Tùy chọn | 0..tổng dự kiến |
| `note` | Tùy chọn | Tùy chọn | ≤ 500 ký tự |

**Tài chính mô phỏng (REQ-125..128):** client **không gửi** đơn giá, tổng tiền hay số đêm; backend tự tính từ cấu hình giá mô phỏng: STD 500.000, SUP 750.000, DLX 1.000.000 mỗi đêm. `expectedTotal = đơn giá × số đêm`; `depositAmount` không vượt `expectedTotal`. Loại phòng chưa có giá → `ROOM_RATE_NOT_CONFIGURED` (422). Giao diện gắn nhãn "mô phỏng"; đây không phải giao dịch thật.

**Booking cũ (tạo trước v3.0.0):** migration `BookingInformation` thêm 13 cột vào `Bookings`, điền `AdultCount = GuestCount`, `ChildCount = 0`; các cột còn lại **để NULL, không tạo dữ liệu giả**. Giao diện hiện "Chưa có thông tin" cho trường thiếu; thiếu điện thoại/giấy tờ thì phải bổ sung khi nhận phòng.

**Giấy tờ khi trả về:** API và giao diện chỉ trả/hiện dạng che (`guestIdMasked`, ví dụ `******56`) cùng cờ `hasGuestId`; số đầy đủ không xuất hiện trong response chi tiết, log hay payload gửi HotelOps (schema outbound vẫn `1.1`).

### 5.1. Reservation (Đặt phòng)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Tạo booking đặt trước cho một phòng trong khoảng ngày |
| 2 | Actor | Nhân viên lễ tân (người dùng Simulator) |
| 3 | Input | `POST /api/bookings`: `roomCode` (bắt buộc, ≤ 20), `branchCode` (≤ 20, mặc định HCM), `checkInDate`, `checkOutDate`, cùng các trường ở 5.0: `guestName`, `guestPhone` (bắt buộc), `guestEmail`, `guestIdNumber`, `bookingChannel`, `otaReference`, `adultCount`, `childCount`, `expectedArrivalTime`, `expectedDepartureTime`, `depositAmount`, `note` |
| 4 | Tiền điều kiện | Phòng tồn tại |
| 5 | Điều kiện cho phép | `checkOutDate > checkInDate`; `checkInDate ≥ hôm nay`; `adultCount ≥ 1` và `adultCount + childCount ≤ Capacity`; thông tin khách hợp lệ (5.0); đặt cọc ≤ tổng dự kiến; loại phòng có giá; phòng không MAINTENANCE và `IsSellable`; không trùng lịch |
| 6 | Điều kiện từ chối | Phòng không tồn tại; ngày sai; khách < 1 hoặc vượt sức chứa; phòng MAINTENANCE ("đang bảo trì, không nhận reservation"), khóa hoặc OUT_OF_SERVICE; trùng lịch |
| 7 | Luồng chính | (1) tìm phòng → (2) kiểm tra ngày → (3) kiểm tra số khách → (4) kiểm tra MAINTENANCE và `IsSellable` → (5) kiểm tra trùng lịch → (6) sinh mã `BK-{năm}-{6 ký tự hex}` → (7) tạo booking RESERVED, nguồn RESERVATION → (8) nếu ngày nhận = hôm nay **và** `CanBeHeld` thì `Room.Reserve` → (9) tạo sự kiện RESERVATION (PENDING) → commit → (10) gửi sự kiện (nếu INTEGRATED) |
| 8 | Luồng thay thế | Đặt cho tương lai, hoặc cùng ngày trên phòng **chưa READY** (DIRTY, CLEANING, INSPECTION…): tạo booking nhưng **không giữ phòng**; trạng thái phòng không đổi |
| 9 | Luồng ngoại lệ | Gửi HotelOps lỗi: booking **vẫn được tạo**, sự kiện FAILED, response có `outboundStatus=FAILED` và `outboundError`. Sinh mã trùng 5 lần: `VALIDATION_ERROR` |
| 10 | Trạng thái trước → sau | Booking: (mới) → RESERVED. Phòng: READY → RESERVED (nếu cùng ngày và giữ được), các trường hợp khác giữ nguyên |
| 11 | Thay đổi DB | INSERT `Bookings`; UPDATE `Rooms` (nếu giữ phòng); INSERT `BookingEvents` |
| 12 | Sự kiện | `RESERVATION` (OUTBOUND) |
| 13 | Mã lỗi | `ROOM_NOT_FOUND` (404), `INVALID_DATE_RANGE` (400), `VALIDATION_ERROR` (400), `GUEST_COUNT_EXCEEDS_CAPACITY` (400), `ROOM_BLOCKED` (409), `BOOKING_OVERLAP` (409), `ROOM_RATE_NOT_CONFIGURED` (422) |
| 14 | Ví dụ | Hôm nay 06/12. Đặt phòng 102 (READY, sức chứa 2) cho "Nguyen Van A", 1 khách, 06/12 → 08/12. Kết quả: booking RESERVED, phòng 102 → RESERVED. Đặt thêm phòng 102 cho 07/12 → 09/12 → `BOOKING_OVERLAP`. Đặt 08/12 → 10/12 → thành công (nối tiếp) |
| 15 | Source / Test | `UseCase/Bookings/CreateReservationHandler.cs`, `BookingCodeGenerator.cs`. Test `Bookings/ReservationAndWalkInTests.cs`: `Reservation_for_today_holds_room_and_records_pending_outbound_event`, `Future_reservation_does_not_change_room_status`, `Reservation_rejects_*`, `Overlapping_reservation_is_rejected_but_back_to_back_is_allowed`, `Cancelled_booking_frees_its_date_range`; `Persistence/SqlServerIsolatedDbTests.Parallel_reservations_on_same_room_create_exactly_one_booking`. REQ-008..014, REQ-086..089, REQ-099, REQ-114, REQ-117..130, REQ-134 |

### 5.2. Check-in (Nhận phòng)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Khách đã đặt đến nhận phòng |
| 2 | Actor | Lễ tân |
| 3 | Input | `POST /api/bookings/{code}/check-in`; body tùy chọn `{guestIdNumber, guestPhone}` để bổ sung thông tin còn thiếu |
| 4 | Tiền điều kiện | Booking và phòng tồn tại |
| 5 | Điều kiện cho phép | Booking RESERVED; `CheckInDate ≤ hôm nay < CheckOutDate`; phòng không khóa; phòng không MAINTENANCE; phòng READY chưa giữ cho ai, **hoặc** RESERVED giữ cho chính booking này; không trùng lịch (trừ chính nó); booking đã có số giấy tờ (và điện thoại) hoặc được bổ sung trong body |
| 6 | Điều kiện từ chối | Booking không ở RESERVED (và không ở IN_HOUSE); chưa đến ngày hoặc đã quá ngày trả; phòng khóa; phòng chưa READY hoặc đang giữ cho booking khác; trùng lịch; thiếu giấy tờ mà không bổ sung (`GUEST_ID_REQUIRED`) |
| 7 | Luồng chính | Tìm booking → tìm phòng → kiểm tra trạng thái booking → kiểm tra ngày → kiểm tra khóa → kiểm tra MAINTENANCE (`ROOM_NOT_READY`) → kiểm tra phòng sẵn sàng/giữ → kiểm tra trùng lịch → `Booking.CheckIn` → `Room.Occupy` → sự kiện CHECK_IN → commit → gửi |
| 8 | Luồng thay thế | Booking **đã** IN_HOUSE: trả kết quả `idempotent=true` cùng sự kiện cũ, không tạo sự kiện mới |
| 9 | Luồng ngoại lệ | Gửi HotelOps lỗi: check-in vẫn thành công, sự kiện FAILED |
| 10 | Trạng thái trước → sau | Booking RESERVED → IN_HOUSE. Phòng READY hoặc RESERVED (giữ) → OCCUPIED |
| 11 | Thay đổi DB | UPDATE `Bookings`, `Rooms`; INSERT `BookingEvents` |
| 12 | Sự kiện | `CHECK_IN` (roomStatus OCCUPIED) |
| 13 | Mã lỗi | `BOOKING_NOT_FOUND` (404), `ROOM_NOT_FOUND` (404), `BOOKING_STATUS_INVALID` (409), `CHECK_IN_DATE_INVALID` (409), `ROOM_BLOCKED` (409), `ROOM_NOT_READY` (409), `BOOKING_OVERLAP` (409), `GUEST_ID_REQUIRED` (400) |
| 14 | Ví dụ | Booking BK-2026-ABC123, phòng 102 RESERVED (giữ cho booking này), hôm nay = ngày nhận → check-in OK, phòng 102 OCCUPIED. Nếu đặt cho 07/12 mà check-in ngày 06/12 → `CHECK_IN_DATE_INVALID`. Booking thiếu giấy tờ: giao diện mở **GuestIdDialog** ("Bổ sung thông tin nhận phòng") chỉ hỏi trường còn thiếu rồi gửi lại check-in. Khi nhận phòng ghi `ActualCheckInAt` |
| 15 | Source / Test | `UseCase/Bookings/CheckInHandler.cs`. Test `Bookings/BookingLifecycleTests.cs`: `Check_in_requires_ready_room`, `Same_day_reservation_holds_ready_room_and_checks_in_from_reserved`, `Check_in_rejects_room_held_by_another_booking`, `Check_in_before_check_in_date_is_rejected`, `Check_in_on_or_after_check_out_date_is_rejected`, `Business_date_uses_vietnam_day_boundary`, `Check_in_moves_booking_in_house_and_room_occupied`, `Repeated_check_in_is_idempotent_and_keeps_first_event`, `Check_in_rejects_blocked_room_unknown_booking_and_wrong_status`. REQ-015..020, REQ-090, REQ-091, REQ-131 |

### 5.3. Walk-in (Khách vãng lai)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Khách đến không đặt trước, nhận phòng ngay |
| 2 | Actor | Lễ tân |
| 3 | Input | `POST /api/bookings/walk-in`: `roomCode`, `branchCode`, `checkOutDate` và các trường ở 5.0 (`guestName`, `guestPhone`, `guestIdNumber` **bắt buộc**, `adultCount`, `childCount`, `guestEmail`, `expectedDepartureTime`, `depositAmount`, `note`). **Không có ngày nhận**; luôn là hôm nay; kênh luôn `DIRECT_WALK_IN` |
| 4 | Tiền điều kiện | Phòng tồn tại |
| 5 | Điều kiện cho phép | `adultCount ≥ 1`; có số giấy tờ; `checkOutDate > hôm nay`; đủ sức chứa; không khóa; phòng READY; không trùng lịch [hôm nay, checkOutDate) |
| 6 | Điều kiện từ chối | Phòng không READY (kể cả RESERVED giữ cho booking khác, MAINTENANCE "đang bảo trì"); phòng khóa; trùng với reservation tương lai |
| 7 | Luồng chính | Kiểm tra theo thứ tự: phòng → số khách → ngày → sức chứa → khóa → READY → trùng lịch. Sau đó tạo booking (nguồn WALK_IN) → `CheckIn` (IN_HOUSE) → `Room.Occupy` → sự kiện **CHECK_IN** → commit → gửi |
| 8 | Luồng thay thế | Không có |
| 9 | Luồng ngoại lệ | Bất kỳ kiểm tra nào thất bại thì **không tạo booking và không tạo sự kiện**. Gửi HotelOps lỗi: walk-in vẫn thành công |
| 10 | Trạng thái trước → sau | Booking (mới) → IN_HOUSE. Phòng READY → OCCUPIED |
| 11 | Thay đổi DB | INSERT `Bookings`; UPDATE `Rooms`; INSERT `BookingEvents` |
| 12 | Sự kiện | `CHECK_IN` (không có loại WALK_IN riêng) |
| 13 | Mã lỗi | `ROOM_NOT_FOUND`, `VALIDATION_ERROR`, `GUEST_ID_REQUIRED`, `INVALID_DATE_RANGE`, `GUEST_COUNT_EXCEEDS_CAPACITY`, `ROOM_BLOCKED`, `ROOM_NOT_READY`, `BOOKING_OVERLAP`, `ROOM_RATE_NOT_CONFIGURED` |
| 14 | Ví dụ | Phòng 201 READY, sức chứa 3. Walk-in 2 khách, trả phòng ngày mai → booking IN_HOUSE, phòng OCCUPIED. Nếu phòng 201 có reservation từ ngày mai mà walk-in trả ngày kia → `BOOKING_OVERLAP` |
| 15 | Source / Test | `UseCase/Bookings/WalkInHandler.cs`. Test: `Walk_in_creates_in_house_booking_and_occupies_ready_room`, `Walk_in_failure_creates_no_booking_and_no_event`, `Walk_in_is_rejected_when_dates_overlap_a_future_reservation`, `Walk_in_is_rejected_on_room_held_for_another_booking`. REQ-021..023, REQ-129, REQ-130, REQ-134 |

### 5.4. Check-out (Trả phòng)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Khách rời phòng; phòng cần dọn |
| 2 | Actor | Lễ tân |
| 3 | Input | `POST /api/bookings/{code}/check-out` |
| 4 | Tiền điều kiện | Booking và phòng tồn tại |
| 5 | Điều kiện cho phép | Booking IN_HOUSE. **Không** kiểm tra ngày (trả sớm dùng chung luồng) và **không** kiểm tra trạng thái phòng |
| 6 | Điều kiện từ chối | Booking RESERVED hoặc CANCELLED |
| 7 | Luồng chính | `Booking.CheckOut` → `Room.ReleaseDirty` (DIRTY, nhả giữ, `TurnoverNo` + 1) → sự kiện CHECK_OUT (roomStatus DIRTY, turnover mới) → commit → gửi |
| 8 | Luồng thay thế | Booking đã CHECKED_OUT: `idempotent=true`, không tăng turnover lần nữa |
| 9 | Luồng ngoại lệ | Gửi lỗi: trả phòng vẫn thành công. Nhiều request song song: chỉ 1 thành công, turnover chỉ tăng 1 lần |
| 10 | Trạng thái trước → sau | Booking IN_HOUSE → CHECKED_OUT. Phòng OCCUPIED → DIRTY |
| 11 | Thay đổi DB | UPDATE `Bookings`, `Rooms`; INSERT `BookingEvents` |
| 12 | Sự kiện | `CHECK_OUT` |
| 13 | Mã lỗi | `BOOKING_NOT_FOUND`, `ROOM_NOT_FOUND`, `BOOKING_STATUS_INVALID` |
| 14 | Ví dụ | Phòng 102 turnover 1, OCCUPIED → check-out → DIRTY, turnover 2; payload `{"eventType":"CHECK_OUT","roomCode":"102","roomStatus":"DIRTY","turnoverNo":2,...}` |
| 15 | Source / Test | `UseCase/Bookings/CheckOutHandler.cs`. Test: `Check_out_marks_room_dirty_and_increments_turnover_once`, `Early_check_out_uses_the_same_flow`, `Check_out_rejects_reserved_booking`, `Parallel_check_outs_increment_turnover_once_and_emit_one_event`. REQ-024..030 |

### 5.5. Room Move (Chuyển phòng)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Chuyển khách đang ở sang phòng khác và ghi tình trạng phòng nguồn |
| 2 | Actor | Lễ tân |
| 3 | Input | `POST /api/bookings/{code}/room-move`, body `{ "targetRoomCode", "sourceRoomCondition", "unusedConfirmed", "reason" }`. `sourceRoomCondition` **bắt buộc**; `reason` ≤ 500 ký tự |
| 4 | Tiền điều kiện | Booking tồn tại; phòng đích tồn tại **trong cùng chi nhánh** với phòng nguồn |
| 5 | Điều kiện cho phép | Body hợp lệ: `UNUSED_CONFIRMED` cần `unusedConfirmed = true`; `MAINTENANCE_REQUIRED` cần `reason` không rỗng. Booking IN_HOUSE. Phòng đích (theo thứ tự kiểm tra): đủ sức chứa → không khóa → không MAINTENANCE → READY → không trùng lịch (trừ chính booking) |
| 6 | Điều kiện từ chối | Thiếu/sai `sourceRoomCondition`, thiếu xác nhận, thiếu lý do bảo trì, lý do > 500 (`VALIDATION_ERROR`); booking RESERVED; phòng đích không đạt điều kiện |
| 7 | Luồng chính | Phòng nguồn `ReleaseAfterMove(trạng thái theo nhánh)` (nhả booking, turnover + 1) → `Booking.MoveTo` → phòng đích `Occupy` (turnover **giữ nguyên**) → ghi `RoomMoveHistories` (condition, sourceStatusAfter, reason) → **một** sự kiện ROOM_MOVE (roomCode = phòng nguồn, roomStatus = trạng thái nguồn sau chuyển, turnover mới, `sourceRoomCode`, `targetRoomCode`, `sourceRoomCondition`, `reason`) → commit → gửi |
| 8 | Luồng thay thế | Phòng đích = phòng hiện tại: `idempotent=true`, không đổi gì |
| 9 | Luồng ngoại lệ | Phòng đích hoặc body không hợp lệ: không có thay đổi nào |
| 10 | Trạng thái trước → sau | Booking IN_HOUSE (giữ nguyên, đổi phòng). Phòng đích READY → OCCUPIED. Phòng nguồn OCCUPIED → theo bảng dưới |
| 11 | Thay đổi DB | UPDATE `Bookings`, 2 dòng `Rooms`; INSERT `RoomMoveHistories`, `BookingEvents` |
| 12 | Sự kiện | `ROOM_MOVE` (đúng một sự kiện mỗi lần chuyển) |
| 13 | Mã lỗi | `VALIDATION_ERROR`, `BOOKING_NOT_FOUND`, `ROOM_NOT_FOUND`, `BOOKING_STATUS_INVALID`, `GUEST_COUNT_EXCEEDS_CAPACITY`, `ROOM_BLOCKED`, `ROOM_NOT_READY`, `BOOKING_OVERLAP` |
| 14 | Ví dụ | Khách phòng 102 (turnover 2) chuyển sang 301 (READY, turnover 1) với `USED`: 102 → DIRTY turnover 3, 301 → OCCUPIED turnover 1, lịch sử "102 → 301, Đã sử dụng" |
| 15 | Source / Test | `UseCase/Bookings/RoomMoveHandler.cs`, `Domain/Entities/Room.cs` (`ReleaseAfterMove`). Test `Bookings/BookingLifecycleTests.cs` và test Room Move 4 nhánh; E2E `room-turnover-loop.spec.ts` (nhánh USED). REQ-031..039, REQ-100..106 |

**Bốn nhánh phòng nguồn** (`sourceRoomCondition`):

| Nhánh | Nhãn UI | Điều kiện bổ sung | Phòng nguồn sau chuyển | Turnover nguồn | Phòng đích |
| :--- | :--- | :--- | :--- | :-: | :--- |
| `UNUSED_CONFIRMED` | Chưa sử dụng (đã xác nhận) | `unusedConfirmed = true` | READY nếu STANDALONE **và** phòng nguồn không khóa; ngược lại INSPECTION | +1 | OCCUPIED, turnover giữ nguyên |
| `INSPECTION_REQUIRED` | Cần kiểm tra (mặc định trên UI) | — | INSPECTION | +1 | như trên |
| `USED` | Đã sử dụng | — | DIRTY | +1 | như trên |
| `MAINTENANCE_REQUIRED` | Cần bảo trì | `reason` bắt buộc | MAINTENANCE | +1 | như trên |

Bằng chứng chạy thật trên DB test cô lập (T031): cả 4 nhánh PASS qua giao diện (`plans/reports/screenshots-261206-t031/`).

### 5.6. Cancellation (Hủy booking)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Hủy booking chưa nhận phòng |
| 2 | Actor | Lễ tân |
| 3 | Input | `POST /api/bookings/{code}/cancel` |
| 4 | Tiền điều kiện | Booking tồn tại |
| 5 | Điều kiện cho phép | Booking RESERVED |
| 6 | Điều kiện từ chối | IN_HOUSE, CHECKED_OUT, hoặc đã CANCELLED (**hủy lần hai trả 409**, không idempotent) |
| 7 | Luồng chính | `Booking.Cancel` → `Room.ReleaseReservation(bookingId)`: chỉ khi phòng RESERVED **giữ cho chính booking này** thì phòng → READY, nhả giữ (phòng khóa vẫn về READY, cờ khóa giữ nguyên nên vẫn không bán được) → sự kiện CANCELLATION → commit → gửi |
| 8 | Luồng thay thế | Booking tương lai, hoặc phòng không giữ cho booking này (kể cả phòng đã MAINTENANCE và đã nhả giữ): phòng **giữ nguyên** |
| 9 | Luồng ngoại lệ | Gửi lỗi: hủy vẫn thành công |
| 10 | Trạng thái trước → sau | Booking RESERVED → CANCELLED. Phòng RESERVED (giữ cho booking này) → READY; các trường hợp khác giữ nguyên. Không bao giờ thành DIRTY; turnover không đổi |
| 11 | Thay đổi DB | UPDATE `Bookings`, có thể UPDATE `Rooms`; INSERT `BookingEvents` |
| 12 | Sự kiện | `CANCELLATION` |
| 13 | Mã lỗi | `BOOKING_NOT_FOUND`, `ROOM_NOT_FOUND`, `BOOKING_STATUS_INVALID` |
| 14 | Ví dụ | Đặt phòng 102 hôm nay (phòng RESERVED) → hủy → phòng 102 READY, turnover giữ nguyên. Đặt phòng 103 (DIRTY) hôm nay → hủy → phòng 103 vẫn DIRTY |
| 15 | Source / Test | `UseCase/Bookings/CancelBookingHandler.cs`. Test: `Cancelling_due_reservation_returns_room_to_ready_without_turnover_change`, `Cancelling_future_reservation_leaves_room_status_untouched`, `Cancelling_same_day_reservation_on_unready_room_never_makes_it_ready`, `Cancelling_non_holder_keeps_hold_of_the_holder`, test hủy booking giữ phòng bị khóa (REQ-042, phòng về READY và giữ cờ khóa), `Only_reserved_bookings_can_be_cancelled`. REQ-040..043, REQ-092 |

### 5.7. Room Board (Bảng phòng)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Xem toàn bộ phòng, trạng thái, booking hiện tại/sắp tới và các thao tác hợp lệ |
| 2 | Actor | Lễ tân |
| 3 | Input | `GET /api/rooms?search&branch&floor&type&status` |
| 4 | Tiền điều kiện | Không |
| 5 | Điều kiện cho phép | Luôn được |
| 6 | Điều kiện từ chối | Tham số enum sai → `VALIDATION_ERROR` |
| 7 | Luồng chính | Đọc tất cả phòng và booking; với mỗi phòng tính `currentBooking` (IN_HOUSE), `upcomingBooking` (RESERVED có ngày nhận sớm nhất), `isReadyForGuest`, `availableActions`; lọc theo mã (một phần, không phân biệt hoa thường), chi nhánh, tầng, loại, trạng thái; sắp xếp theo chi nhánh → tầng → mã. `totalRooms` = tổng số phòng chưa lọc |
| 8 | Luồng thay thế | Không có phòng khớp: danh sách rỗng |
| 9 | Luồng ngoại lệ | — |
| 10 | Trạng thái | Chỉ đọc |
| 11 | Thay đổi DB | Không |
| 12 | Sự kiện | Không |
| 13 | Mã lỗi | `VALIDATION_ERROR` |
| 14 | Ví dụ | Phòng 102 READY, không có booking → actions `[RESERVE, WALK_IN]`. Phòng 104 READY nhưng khóa → `[]`. Phòng 203 MAINTENANCE → `[]` |
| 15 | Source / Test | `UseCase/Rooms/RoomBoardQuery.cs`. Test `Rooms/RoomBoardQueryTests.cs` (7 test). REQ-001..007, REQ-090, REQ-091, REQ-098, REQ-114 |

**Bộ đếm** (`counts`): một số cho từng trạng thái trong 8 trạng thái; "Phòng trống" = phòng không OCCUPIED/RESERVED; "Sẵn sàng đón khách" = READY, không khóa, không giữ cho booking nào (REQ-098).

**Quy tắc `availableActions`** (`RoomBoardQuery.BuildItem`):

| Action | Điều kiện hiển thị |
| :--- | :--- |
| `RESERVE` | `room.IsSellable` và phòng không MAINTENANCE |
| `CHECK_IN` | Có upcoming, `upcoming.CheckInDate ≤ hôm nay < upcoming.CheckOutDate`, phòng không khóa, và (phòng READY chưa giữ, hoặc phòng giữ cho upcoming) |
| `CHECK_OUT`, `MOVE` | Có booking IN_HOUSE |
| `WALK_IN` | `isReadyForGuest` và không có booking IN_HOUSE. **Không xét** reservation tương lai, nên backend vẫn có thể từ chối `BOOKING_OVERLAP` |
| `CANCEL` | Có upcoming (RESERVED). Upcoming vẫn hiện sau khi phòng đã nhả giữ (ví dụ chuyển MAINTENANCE) |

### 5.8. Booking List / Detail (Danh sách và chi tiết booking)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Tra cứu booking và lịch sử sự kiện |
| 2 | Actor | Lễ tân |
| 3 | Input | `GET /api/bookings?search&status&roomCode`; `GET /api/bookings/{code}` |
| 4–6 | Điều kiện | Luôn được; chi tiết không tồn tại → `BOOKING_NOT_FOUND` |
| 7 | Luồng chính | Danh sách: lọc theo mã/tên khách (search), trạng thái, mã phòng. Chi tiết: thông tin booking chia **5 nhóm** (Thông tin khách, Nguồn đặt, Phòng và lưu trú, Tài chính (mô phỏng), Ghi chú) + **sự kiện có `BookingId` của booking** + lịch sử chuyển phòng. Giấy tờ chỉ trả dạng che; trường thiếu của booking cũ hiện "Chưa có thông tin" |
| 8 | Luồng thay thế | Không có kết quả: danh sách rỗng |
| 9 | Ngoại lệ | Sự kiện inbound không gắn `BookingId`, nên không xuất hiện trong lịch sử booking |
| 10–12 | Trạng thái / DB / sự kiện | Chỉ đọc |
| 13 | Mã lỗi | `BOOKING_NOT_FOUND` (404), `VALIDATION_ERROR` |
| 14 | Ví dụ | Tìm "Nguyen" → các booking có tên khách chứa "Nguyen" |
| 15 | Source / Test | `UseCase/Bookings/BookingQuery.cs`, `Interface/Controllers/BookingsController.cs`. Test: `Booking_list_filters_by_status_search_and_room`, `Booking_detail_includes_events_and_room_moves`. REQ-044..047, REQ-138 |

### 5.9. Integration Data (Dữ liệu trao đổi)

> Từ SPEC 3.5.0 không còn màn hình này trên giao diện; API và dữ liệu mô tả dưới đây vẫn còn ở backend.

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Xem mọi sự kiện gửi đi và nhận về, payload và nguồn gốc từng trường |
| 2 | Actor | Người kiểm thử tích hợp |
| 3 | Input | `GET /api/integration/events?direction&status`; `GET /api/integration/events/{eventId}?direction` |
| 4–6 | Điều kiện | Luôn được; chi tiết không tìm thấy → `VALIDATION_ERROR` (400) |
| 7 | Luồng chính | Danh sách: tối đa **200** sự kiện mới nhất, lọc theo hướng và trạng thái. Chi tiết: tìm OUTBOUND trước rồi INBOUND, trả payload và phân loại trường (`FieldClass`) |
| 8–12 | | Chỉ đọc |
| 13 | Mã lỗi | `VALIDATION_ERROR` |
| 14 | Ví dụ | Lọc OUTBOUND + FAILED → các sự kiện cần gửi lại |
| 15 | Source / Test | `UseCase/Integration/IntegrationDataQuery.cs`, `PayloadFieldClassification`. Test: `Integration_data_lists_both_directions_and_filters`. REQ-051, REQ-075, REQ-076 |

### 5.10. Outbound Event (Gửi sự kiện sang HotelOps)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Báo HotelOps các thay đổi booking/phòng |
| 2 | Actor | Hệ thống (tự động sau mỗi thao tác booking) |
| 3 | Input | Sự kiện PENDING vừa commit |
| 4 | Tiền điều kiện | Thao tác nghiệp vụ đã commit thành công |
| 5 | Điều kiện cho phép | Chế độ `INTEGRATED` |
| 6 | Điều kiện từ chối | `STANDALONE`: không gọi, sự kiện giữ PENDING |
| 7 | Luồng chính | Controller gọi `DeliverOutboundEventHandler.DeliverAsync` **sau commit** (ngoài transaction) → `HotelOpsApiClient` gửi `POST {HotelOpsBaseUrl}/api/integration/booking-events`, header `Authorization: ApiKey <giá trị khóa đọc từ cấu hình theo tên ApiKeyRef>` và `Idempotency-Key: <eventId>`, timeout 10 giây, body = payload đã lưu → ghi kết quả (`Attempts` + 1, `LastAttemptAt`) |
| 8 | Luồng thay thế | 200 với `{"duplicate":true}` cũng tính là ACKNOWLEDGED |
| 9 | Luồng ngoại lệ | 400 / 401 / 409 / 5xx / mã khác, timeout, lỗi kết nối, thiếu khóa, URL sai → FAILED, `LastError` ghi lý do (body cắt tối đa 500 ký tự). **Không rollback** thao tác nghiệp vụ; response nghiệp vụ vẫn 200/201 kèm `outboundStatus=FAILED` |
| 10 | Trạng thái | PENDING → ACKNOWLEDGED hoặc FAILED |
| 11 | Thay đổi DB | UPDATE `BookingEvents` |
| 12 | Sự kiện | 5 loại outbound |
| 13 | Mã lỗi | Không ném lỗi ra API. `HOTELOPS_UNREACHABLE` và `HOTELOPS_REJECTED` có định nghĩa nhưng **không dùng** |
| 14 | Ví dụ payload | Xem 9.4 (schema `1.1`) |
| 15 | Source / Test | `UseCase/Integration/DeliverOutboundEventHandler.cs`, `OutboundEventFactory.cs`, `Infra/External/HotelOpsApiClient.cs`. Test: `Standalone_mode_never_calls_hotelops_and_keeps_event_pending`, `Integrated_delivery_sends_stored_payload_with_same_event_id`, `Failed_delivery_is_recorded_without_rolling_back_the_booking`, `Reservation_payload_follows_integration_contract`; `Real_hotelops_acknowledges_outbound_event` (**SKIP**). REQ-048..053, REQ-062..064, REQ-105 |

### 5.11. Retry Event (Gửi lại sự kiện)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Gửi lại sự kiện outbound bị lỗi |
| 2 | Actor | Người kiểm thử tích hợp |
| 3 | Input | `POST /api/integration/events/{eventId}/retry` |
| 4 | Tiền điều kiện | Sự kiện tồn tại |
| 5 | Điều kiện cho phép | OUTBOUND, FAILED, chế độ INTEGRATED |
| 6 | Điều kiện từ chối | Không tìm thấy; không phải FAILED (PENDING, ACKNOWLEDGED); chế độ STANDALONE |
| 7 | Luồng chính | Gửi lại **cùng `eventId`** và cùng payload → ACKNOWLEDGED hoặc FAILED |
| 8 | Luồng thay thế | Lặp lại cho đến khi ACKNOWLEDGED |
| 9 | Luồng ngoại lệ | Vẫn lỗi: FAILED, `Attempts` tăng |
| 10 | Trạng thái | FAILED → ACKNOWLEDGED / FAILED |
| 11 | Thay đổi DB | UPDATE `BookingEvents` |
| 12 | Sự kiện | Không tạo sự kiện mới |
| 13 | Mã lỗi | `VALIDATION_ERROR` (400, không tìm thấy), `DELIVERY_STATE_INVALID` (409) |
| 14 | Ví dụ | Sự kiện CHECK_OUT FAILED do HotelOps trả 503 → retry khi HotelOps chạy lại → ACKNOWLEDGED |
| 15 | Source / Test | `UseCase/Integration/RetryOutboundEventHandler.cs`. Test: `Retry_resends_failed_event_with_same_event_id_until_acknowledged`, `Retry_is_rejected_for_events_that_are_not_failed`, `Retry_is_rejected_in_standalone_mode`. REQ-065, REQ-077, REQ-078 |

### 5.12. Inbound Room Status (HotelOps gửi trạng thái phòng)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Nhận kết quả dọn/kiểm tra phòng từ HotelOps |
| 2 | Actor | Hệ thống HotelOps |
| 3 | Input | `POST /api/integration/room-status`, header `X-Api-Key`. Body: `schemaVersion` (`"1.0"` hoặc `"1.1"`), `eventId` (1–64), `occurredAt`, `branchCode` (1–20), `roomCode` (1–20), `roomStatus`, `turnoverNo` (≥ 1), `cleaningCompleted`, `inspectionResult`, `blocked`, `hasOpenIssue` |
| 4 | Tiền điều kiện | Khóa inbound được cấu hình (`Integration:InboundApiKey` hoặc biến môi trường `BOOKING_SIMULATOR_INBOUND_API_KEY`) và header khớp (so sánh SHA256, `FixedTimeEquals`) |
| 5 | Điều kiện cho phép | `roomStatus` ∈ {DIRTY, CLEANING, INSPECTION, READY, OUT_OF_SERVICE, MAINTENANCE}; phòng tồn tại; `turnoverNo ≥ room.TurnoverNo`; `occurredAt` không cũ hơn sự kiện RECEIVED mới nhất cùng phòng và cùng turnover; phòng không OCCUPIED; nếu READY thì `cleaningCompleted=true`, `inspectionResult=PASSED`, `blocked=false`, `hasOpenIssue=false` |
| 6 | Điều kiện từ chối | Sai khóa; `schemaVersion` khác 1.0/1.1; trạng thái thuộc quyền booking (RESERVED, OCCUPIED); phòng/chi nhánh không tồn tại; turnover cũ; sự kiện cũ; phòng có khách; READY thiếu điều kiện |
| 7 | Luồng chính | (1) kiểm tra trạng thái được phép (trước transaction; sai thì không lưu gì) → (2) trong transaction: kiểm tra trùng (đã có receipt, hoặc sự kiện inbound RECEIVED cùng eventId) → (3) kiểm tra theo thứ tự: phòng → turnover → stale event → OCCUPIED → điều kiện READY → (4) áp dụng: phòng RESERVED giữ + READY thì giữ nguyên RESERVED, chỉ cập nhật turnover = max và blocked; trường hợp khác nhả giữ nếu RESERVED (booking vẫn RESERVED), rồi `ApplyHotelOpsStatus(status, max turnover, blocked)` → ghi `InboundReceipts` → (5) ghi sự kiện INBOUND RECEIVED → commit |
| 8 | Luồng thay thế | Trùng `eventId` đã áp dụng: 200 `{accepted:true, applied:false, duplicate:true}`, không làm gì. Sự kiện REJECTED trước đó gửi lại cùng `eventId`: cập nhật bản ghi cũ |
| 9 | Luồng ngoại lệ | Vi phạm quy tắc: ghi sự kiện REJECTED (`LastError` = "MÃ: thông điệp"), commit, **sau đó** trả lỗi. Phòng không đổi |
| 10 | Trạng thái | Phòng → trạng thái nhận được (nguồn HOTELOPS) |
| 11 | Thay đổi DB | UPDATE `Rooms`; INSERT `InboundReceipts`; INSERT/UPDATE `BookingEvents` |
| 12 | Sự kiện | `ROOM_STATUS` (INBOUND) |
| 13 | Mã lỗi | `UNAUTHORIZED` (401), `VALIDATION_ERROR` (400), `ROOM_NOT_FOUND` (404), `STALE_TURNOVER` (409), `STALE_EVENT` (409), `ROOM_STATE_CONFLICT` (409), `READY_CONDITION_NOT_MET` (422) |
| 14 | Ví dụ | Phòng 103 DIRTY turnover 1. HotelOps gửi `{roomStatus:"READY", turnoverNo:1, cleaningCompleted:true, inspectionResult:"PASSED", blocked:false, hasOpenIssue:false}` → phòng 103 READY, nguồn HOTELOPS. Gửi READY với `inspectionResult:"FAILED"` → 422, sự kiện REJECTED |
| 15 | Source / Test | `UseCase/Integration/ApplyInboundRoomStatusHandler.cs`, `Interface/Contracts/IntegrationContracts.cs`, middleware xác thực API key. Test `Integration/InboundRoomStatusTests.cs` (gồm 1 test SKIP `[IN]`), `Parallel_duplicate_inbound_event_is_applied_once`. REQ-054..061, REQ-066..068, REQ-093..096, REQ-107, REQ-115 |

### 5.13. Kết quả trả về của inbound

| Tình huống | HTTP | Body |
| :--- | :-: | :--- |
| Áp dụng thành công | 200 | `{accepted:true, applied:true}` |
| Trùng `eventId` đã áp dụng | 200 | `{accepted:true, applied:false, duplicate:true}` |
| Vi phạm quy tắc | 4xx | Error schema; sự kiện được lưu REJECTED |
| Sai/thiếu khóa | 401 | `UNAUTHORIZED` |

### 5.14. Simulation (Mô phỏng vòng dọn phòng)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Khi không có HotelOps, tự đưa phòng qua vòng dọn/bảo trì để khép vòng đặt → nhận → trả → đón khách tiếp |
| 2 | Actor | Người kiểm thử |
| 3 | Input | `POST /api/simulation/room-status`: `roomCode`, `roomStatus`, `maintenanceResolved` (mặc định `false`) |
| 4 | Tiền điều kiện | Chế độ STANDALONE |
| 5 | Điều kiện cho phép | Phòng (chi nhánh HCM) tồn tại; phòng không OCCUPIED; chuyển đổi có trong bảng dưới; đích READY thì phòng không khóa; MAINTENANCE → READY cần `maintenanceResolved = true` |
| 6 | Điều kiện từ chối | INTEGRATED (`DELIVERY_STATE_INVALID`); phòng không tồn tại; phòng OCCUPIED hoặc chuyển đổi không có trong bảng (`VALIDATION_ERROR`); READY trên phòng khóa hoặc MAINTENANCE → READY chưa xác nhận (`READY_CONDITION_NOT_MET`) |
| 7 | Luồng chính | `Room.ApplySimulatedStatus` (nguồn SIMULATED; rời RESERVED thì nhả giữ, booking vẫn RESERVED) → ghi sự kiện INBOUND `ROOM_STATUS`, nguồn SIMULATED, RECEIVED, payload schema `1.1`, `simulated:true`, `hasOpenIssue = (đích == MAINTENANCE)` |
| 8 | Luồng thay thế | Không có thứ tự bắt buộc: DIRTY → READY trực tiếp được |
| 9 | Luồng ngoại lệ | — |
| 10 | Trạng thái | Theo bảng dưới |
| 11 | Thay đổi DB | UPDATE `Rooms`; INSERT `BookingEvents`. **Không** ghi `InboundReceipts`, **không** đổi turnover |
| 12 | Sự kiện | `ROOM_STATUS` (INBOUND, SIMULATED) |
| 13 | Mã lỗi | `VALIDATION_ERROR`, `DELIVERY_STATE_INVALID`, `ROOM_NOT_FOUND`, `READY_CONDITION_NOT_MET` |
| 14 | Ví dụ | Phòng 103 DIRTY → CLEANING → INSPECTION → READY, mỗi bước một sự kiện SIMULATED. Phòng 203 MAINTENANCE → READY chỉ khi tick "đã xử lý xong" |
| 15 | Source / Test | `UseCase/Simulation/SimulateRoomStatusHandler.cs`. Test `Simulation/*` (chu trình dọn, từ chối ở INTEGRATED, bảng chuyển đổi, MAINTENANCE và `maintenanceResolved`, RESERVED → MAINTENANCE nhả giữ). REQ-070, REQ-073, REQ-074, REQ-079, REQ-108..111, REQ-115 |

**Bảng chuyển đổi mô phỏng** (`SimulateRoomStatusHandler`, cùng bảng ở frontend `SIMULATION_TRANSITIONS`):

| Từ | Được sang |
| :--- | :--- |
| DIRTY | CLEANING, INSPECTION, READY, MAINTENANCE |
| CLEANING | CLEANING, INSPECTION, READY, MAINTENANCE |
| INSPECTION | CLEANING, INSPECTION, READY, DIRTY, MAINTENANCE |
| MAINTENANCE | DIRTY, CLEANING, INSPECTION, READY (cần `maintenanceResolved`), OUT_OF_SERVICE |
| READY | MAINTENANCE |
| RESERVED | MAINTENANCE (nhả giữ) |
| OCCUPIED, OUT_OF_SERVICE | Không được mô phỏng |

### 5.15. Reset Simulation (Reset dữ liệu)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Xóa dữ liệu thử nghiệm, đưa phòng về seed |
| 2 | Actor | Người kiểm thử |
| 3 | Input | `GET /api/simulation/reset` (xem trước); `POST /api/simulation/reset` body `{confirm:true}` |
| 4 | Tiền điều kiện | Chế độ STANDALONE |
| 5 | Điều kiện cho phép | `confirm = true` |
| 6 | Điều kiện từ chối | INTEGRATED; thiếu xác nhận |
| 7 | Luồng chính | Xem trước: số booking, sự kiện, lịch sử chuyển phòng, receipt, cùng danh sách phòng nguồn HOTELOPS. Thực thi: phòng nguồn **khác HOTELOPS** → `ResetFrom` seed; phòng nguồn **HOTELOPS** giữ trạng thái, turnover, khóa, chỉ nhả booking; thêm lại phòng seed bị thiếu; xóa toàn bộ `RoomMoveHistories`, `BookingEvents`, `InboundReceipts`, `Bookings`; **giữ** `IntegrationSettings` |
| 8 | Luồng thay thế | — |
| 9 | Luồng ngoại lệ | Bị từ chối thì không đụng dữ liệu |
| 10 | Trạng thái | Phòng → seed (trừ phòng HOTELOPS); booking/sự kiện bị xóa |
| 11 | Thay đổi DB | DELETE 4 bảng; UPDATE/INSERT `Rooms` |
| 12 | Sự kiện | Không |
| 13 | Mã lỗi | `RESET_NOT_ALLOWED` (409), `RESET_CONFIRMATION_REQUIRED` (400) |
| 14 | Ví dụ | Sau kiểm thử: phòng 102 OCCUPIED, 103 CLEANING (do HotelOps). Reset → 102 READY (seed), 103 vẫn CLEANING nguồn HOTELOPS, không còn booking |
| 15 | Source / Test | `UseCase/Simulation/ResetSimulationHandler.cs`, `Infra/Persistence/SimulationResetStore.cs`. Test: `Reset_requires_explicit_confirmation_and_otherwise_touches_nothing`, `Confirmed_reset_delegates_to_the_simulator_store_only`, `Reset_is_not_allowed_in_integrated_mode`, `Reset_restores_seed_but_keeps_hotelops_rooms`, `Reset_in_integrated_mode_is_rejected_and_keeps_data`. REQ-081..085, REQ-097 |

### 5.16. Integration Mode (Chế độ tích hợp)

| # | Mục | Nội dung |
| :-: | :--- | :--- |
| 1 | Mục đích | Chuyển STANDALONE ↔ INTEGRATED, đổi URL HotelOps |
| 2 | Actor | Người kiểm thử |
| 3 | Input | `GET /api/simulation/mode`; `PUT /api/simulation/mode` body `{mode, hotelOpsBaseUrl}` |
| 4–5 | Điều kiện | URL tuyệt đối http/https |
| 6 | Từ chối | URL không hợp lệ |
| 7 | Luồng chính | Cập nhật mode và URL (bỏ dấu "/" cuối); **giữ nguyên** `ApiKeyRef`. Response có `apiKeyConfigured` (true/false), **không trả giá trị khóa** |
| 8 | Thay thế | — |
| 9 | Ngoại lệ | Thiếu bản ghi cài đặt → `INTERNAL_ERROR` |
| 10 | Trạng thái | Mode đổi |
| 11 | DB | UPDATE `IntegrationSettings` |
| 12 | Sự kiện | Không. Sự kiện PENDING cũ **không** tự gửi khi chuyển sang INTEGRATED |
| 13 | Mã lỗi | `VALIDATION_ERROR`, `INTERNAL_ERROR` |
| 14 | Ví dụ | `{mode:"INTEGRATED", hotelOpsBaseUrl:"http://localhost:5300/"}` → lưu `http://localhost:5300` |
| 15 | Source / Test | `UseCase/Simulation/SimulationModeService.cs`. Test: `Mode_update_changes_mode_and_url_but_keeps_api_key_reference`, `Mode_update_rejects_non_http_urls`. REQ-069..072 |

### 5.17. Thao tác khác tìm thấy trong code

| Thao tác | Mô tả | Nguồn |
| :--- | :--- | :--- |
| Sinh mã booking | `BK-{năm}-{6 hex}`, thử tối đa 5 lần nếu trùng | `UseCase/Bookings/BookingCodeGenerator.cs` |
| Kết quả idempotent | Trả sự kiện gần nhất của booking với `idempotent=true` | `BookingActionResult.IdempotentAsync` |
| Seed dữ liệu | Tạo 10 phòng và cài đặt mặc định khi DB trống | `Infra/Persistence/SeedData.EnsureSeededAsync` |
| Xuất JSON | Frontend tải danh sách hoặc payload thành file `.json` (không gọi API mới) | `web/src/pages/IntegrationDataPage.tsx` |

---

## 6. Trả lời các câu hỏi nghiệp vụ đặc biệt

| # | Câu hỏi | Trả lời (theo code) | Bằng chứng |
| :-: | :--- | :--- | :--- |
| 1 | Đặt phòng đang DIRTY được không? | **Được**, nếu không trùng lịch (phòng MAINTENANCE thì **không**: `ROOM_BLOCKED`). Phòng giữ nguyên DIRTY và không bị giữ, kể cả khi đặt cho hôm nay | `CreateReservationHandler`; test `Cancelling_same_day_reservation_on_unready_room_never_makes_it_ready` |
| 2 | Đặt phòng đang có khách (OCCUPIED) được không? | Được cho khoảng ngày **không trùng** với khách đang ở (ví dụ bắt đầu từ ngày trả của khách) | `HasOverlapAsync` |
| 3 | Đặt phòng OUT_OF_SERVICE hoặc bị khóa? | **Không**: `ROOM_BLOCKED` | `Room.IsSellable` |
| 4 | Đặt hôm nay phòng DIRTY rồi phòng sạch thì sao? | Booking RESERVED nhưng phòng **không** chuyển RESERVED. Khi phòng thành READY (mô phỏng/inbound), check-in được vì "READY chưa giữ" thỏa điều kiện | `CheckInHandler`; luồng 7.2 |
| 5 | Check-in sớm trước ngày nhận? | **Không**: `CHECK_IN_DATE_INVALID`. Early check-in nằm ngoài phạm vi SPEC §8 | `Check_in_before_check_in_date_is_rejected` |
| 6 | Check-in trễ (sau ngày nhận, trước ngày trả)? | **Được**. Từ ngày trả trở đi thì bị từ chối | `Check_in_on_or_after_check_out_date_is_rejected` |
| 7 | Trả phòng sớm? | **Được**, cùng luồng check-out, không có xử lý riêng | `Early_check_out_uses_the_same_flow` |
| 8 | Hủy booking đang ở (IN_HOUSE)? | **Không**: `BOOKING_STATUS_INVALID` | `Only_reserved_bookings_can_be_cancelled` |
| 9 | Hủy hai lần? | Lần hai trả **409** `BOOKING_STATUS_INVALID` (không idempotent) | `CancelBookingHandler` |
| 10 | Check-in/check-out/chuyển phòng hai lần? | Idempotent: trả kết quả cũ, `idempotent=true`, không tạo sự kiện mới | `Repeated_check_in_is_idempotent_and_keeps_first_event` |
| 11 | Chuyển phòng cho booking chưa nhận phòng? | **Không**: `BOOKING_STATUS_INVALID` (SPEC §8: ngoài phạm vi) | `RoomMoveHandler` |
| 12 | Chuyển phòng sang chi nhánh khác? | Không. Phòng đích được tìm trong chi nhánh của phòng nguồn, nên không thấy → `ROOM_NOT_FOUND` | `RoomMoveHandler` |
| 13 | Turnover tăng khi nào? | Chỉ khi phòng có khách rời đi: check-out và phòng nguồn khi chuyển (mọi nhánh). Phòng đích, hủy, mô phỏng và check-in không tăng. Inbound lấy max | `Room.ReleaseDirty`, `Room.ReleaseAfterMove` |
| 14 | HotelOps gửi trạng thái với turnover cũ? | Từ chối `STALE_TURNOVER`, lưu sự kiện REJECTED | `Stale_turnover_is_rejected_recorded_and_room_unchanged` |
| 15 | HotelOps gửi hai sự kiện khác nhau cùng turnover, đến không theo thứ tự? | Sự kiện có `occurredAt` cũ hơn sự kiện RECEIVED mới nhất bị từ chối `STALE_EVENT`. Bằng nhau thì áp dụng theo thứ tự đến | `Older_event_of_same_turnover_is_stale_and_does_not_overwrite`, `Different_events_with_equal_occurred_at_apply_in_arrival_order` |
| 16 | HotelOps gửi cùng `eventId` hai lần? | Lần hai: `duplicate:true`, không áp dụng lại | `Duplicate_event_id_is_not_applied_twice` |
| 17 | HotelOps ghi đè phòng đang có khách? | **Không**: `ROOM_STATE_CONFLICT`. Cờ `blocked` nhận được chỉ được ghi vào sự kiện như cảnh báo | `Occupied_room_is_never_overwritten_and_blocked_warning_is_recorded` |
| 18 | Phòng đang giữ cho booking, HotelOps báo DIRTY? | Nhả giữ (phòng DIRTY); booking **vẫn RESERVED**; khi phòng READY lại thì check-in được | `Unready_or_blocked_status_for_held_room_applies_and_releases_hold` |
| 19 | Phòng đang giữ, HotelOps báo READY? | Giữ nguyên RESERVED và giữ hold | `Ready_for_held_room_keeps_the_hold` |
| 20 | Gửi HotelOps thất bại thì booking có bị hủy? | **Không**. Booking giữ nguyên, sự kiện FAILED, gửi lại ở Integration Data | `Failed_delivery_is_recorded_without_rolling_back_the_booking` |
| 21 | Sự kiện tạo khi STANDALONE có được gửi khi chuyển INTEGRATED? | **Không**. Chúng giữ PENDING mãi; Retry chỉ nhận FAILED | `RetryOutboundEventHandler` |
| 22 | Hai người đặt cùng phòng cùng lúc? | Chỉ một thành công; người kia nhận `BOOKING_OVERLAP` hoặc `CONCURRENCY_CONFLICT` | `Parallel_reservations_on_same_room_create_exactly_one_booking` |
| 23 | Phòng AVAILABLE còn không? | **Không**. `AVAILABLE` đã bị bỏ; migration `RoomStatusV2` đổi các phòng AVAILABLE thành DIRTY, sau đó mô phỏng hoặc inbound đưa phòng về READY như phòng bẩn thông thường | Migration `RoomStatusV2`, I-01/I-02 (đã xử lý) |
| 23a | Phòng MAINTENANCE làm được gì? | Không đặt, không check-in, không walk-in, không làm phòng đích. Thoát bằng mô phỏng (READY cần `maintenanceResolved`) hoặc inbound | 3.1, 5.14 |
| 23b | Phòng đang giữ cho booking chuyển sang MAINTENANCE? | Nhả giữ (`CurrentBookingId` = null); booking **vẫn RESERVED** và vẫn hiện là upcoming | `ApplySimulatedStatus`; bằng chứng SQL T031 |
| 24 | Mô phỏng phải đi đúng thứ tự DIRTY → CLEANING → INSPECTION → READY? | **Không**. Được nhảy thẳng DIRTY → READY | `SimulateRoomStatusHandler` |
| 25 | Walk-in có ngày nhận không? | Không. Luôn là hôm nay theo giờ Việt Nam | `WalkInHandler` |
| 26 | "Hôm nay" tính theo múi giờ nào? | Asia/Ho_Chi_Minh ở cả backend và frontend (`todayIso` trong `lib/labels.ts`, REQ-113) | `Business_date_uses_vietnam_day_boundary` |
| 27 | Enum gửi dạng số (ví dụ `"roomStatus": 3`)? | Bị từ chối `VALIDATION_ERROR` | `Program.cs` (JSON options) |

---

## 7. Sơ đồ luồng (Mermaid)

Các luồng **7.1–7.6, 7.9 và 7.11** chạy được ở STANDALONE. Luồng **7.7, 7.8 và 7.10** cần HotelOps thật và **chưa có bằng chứng chạy end-to-end**.

### 7.1. Đặt phòng rồi nhận phòng (cùng ngày, phòng READY)

```mermaid
flowchart TD
    A[Lễ tân: Đặt phòng 102, nhận hôm nay] --> B{Phòng tồn tại, ngày hợp lệ,<br/>đủ chỗ, không khóa, không trùng?}
    B -- Không --> E[Lỗi 4xx, không tạo gì]
    B -- Có --> C[Booking RESERVED]
    C --> D{Phòng READY, không khóa, chưa giữ?}
    D -- Có --> F[Phòng → RESERVED<br/>CurrentBookingId = booking]
    D -- Không --> G[Phòng giữ nguyên]
    F --> H[Sự kiện RESERVATION PENDING]
    G --> H
    H --> I[Lễ tân bấm Nhận phòng]
    I --> J{Hôm nay trong khoảng ngày?<br/>Phòng giữ cho booking này<br/>hoặc READY chưa giữ?}
    J -- Không --> K[CHECK_IN_DATE_INVALID / ROOM_NOT_READY]
    J -- Có --> L[Booking IN_HOUSE, Phòng OCCUPIED<br/>Sự kiện CHECK_IN]
```

Đặt phòng cho hôm nay trên phòng sẵn sàng sẽ "giữ" phòng, để người khác không walk-in hay check-in vào. Khi khách đến, check-in chuyển phòng sang có khách.

### 7.2. Đặt phòng đang bẩn và chờ phòng sẵn sàng

```mermaid
flowchart TD
    A[Đặt phòng 103 DIRTY, nhận hôm nay] --> B[Booking RESERVED<br/>Phòng vẫn DIRTY, không giữ]
    B --> C{Room Board: có CHECK_IN?}
    C -- Không, phòng chưa READY --> D[Chờ dọn phòng]
    D --> E{Chế độ?}
    E -- STANDALONE --> F[Mô phỏng: DIRTY → CLEANING → INSPECTION → READY]
    E -- INTEGRATED --> G[HotelOps gửi inbound READY<br/>đủ điều kiện]
    F --> H[Phòng READY, chưa giữ]
    G --> H
    H --> I[Room Board hiện CHECK_IN]
    I --> J[Check-in: Booking IN_HOUSE, Phòng OCCUPIED]
```

Phòng bẩn vẫn đặt được nhưng chưa được giữ. Trong thời gian chờ, người khác có thể walk-in vào phòng khi nó READY nếu lịch không trùng. Thực tế walk-in sẽ bị `BOOKING_OVERLAP` vì booking đã chiếm lịch hôm nay.

### 7.3. Walk-in

```mermaid
flowchart TD
    A[Khách đến trực tiếp] --> B[Chọn phòng READY, không khóa]
    B --> C{Đủ chỗ? Ngày trả > hôm nay?<br/>Không trùng reservation?}
    C -- Không --> D[Lỗi, không tạo booking, không tạo sự kiện]
    C -- Có --> E[Booking IN_HOUSE, nguồn WALK_IN]
    E --> F[Phòng OCCUPIED]
    F --> G[Sự kiện CHECK_IN PENDING/gửi]
```

### 7.4. Trả phòng rồi đón khách tiếp theo

```mermaid
flowchart TD
    A[Booking IN_HOUSE phòng 102, turnover 1] --> B[Check-out]
    B --> C[Booking CHECKED_OUT<br/>Phòng DIRTY, turnover 2]
    C --> D[Sự kiện CHECK_OUT roomStatus DIRTY turnover 2]
    D --> E{Chế độ}
    E -- STANDALONE --> F[Mô phỏng tới READY]
    E -- INTEGRATED --> G[HotelOps dọn, gửi READY turnover 2]
    F --> H[Phòng READY]
    G --> H
    H --> I[Khách mới: Đặt phòng / Walk-in / Check-in]
```

`TurnoverNo` đánh số "lượt dọn". HotelOps phải gửi trạng thái với turnover ≥ 2; gửi turnover 1 sẽ bị `STALE_TURNOVER`.

### 7.5. Chuyển phòng

```mermaid
flowchart TD
    A[Booking IN_HOUSE ở phòng 102] --> B[Chọn phòng đích 301 + sourceRoomCondition]
    B --> V{Body hợp lệ? UNUSED cần xác nhận,<br/>MAINTENANCE_REQUIRED cần lý do}
    V -- Không --> D[VALIDATION_ERROR, không đổi gì]
    V -- Có --> C{Booking IN_HOUSE? Phòng đích cùng chi nhánh,<br/>đủ chỗ, không khóa, không MAINTENANCE, READY, không trùng?}
    C -- Không --> D2[Lỗi, không đổi gì]
    C -- Đích = phòng hiện tại --> I[idempotent, không đổi]
    C -- Có --> E{Nhánh}
    E -- UNUSED_CONFIRMED --> E1[102 → READY nếu STANDALONE và không khóa,<br/>ngược lại INSPECTION]
    E -- INSPECTION_REQUIRED --> E2[102 → INSPECTION]
    E -- USED --> E3[102 → DIRTY]
    E -- MAINTENANCE_REQUIRED --> E4[102 → MAINTENANCE]
    E1 & E2 & E3 & E4 --> F[Turnover 102 +1; Booking.RoomId = 301]
    F --> G[Phòng 301 → OCCUPIED, turnover giữ nguyên]
    G --> H[Ghi RoomMoveHistory 102→301 + condition, lý do<br/>Một sự kiện ROOM_MOVE roomCode=102]
```

### 7.6. Hủy booking

```mermaid
flowchart TD
    A[Hủy booking] --> B{Booking RESERVED?}
    B -- Không --> C[BOOKING_STATUS_INVALID 409]
    B -- Có --> D[Booking CANCELLED]
    D --> E{Phòng RESERVED giữ cho booking này?}
    E -- Có --> F[Phòng → READY, nhả giữ<br/>cờ khóa giữ nguyên]
    E -- Không --> G[Phòng giữ nguyên]
    F --> H[Sự kiện CANCELLATION]
    G --> H
```

### 7.7. Gửi sự kiện sang HotelOps (tích hợp thật)

```mermaid
sequenceDiagram
    participant UI as Frontend
    participant API as Simulator API
    participant DB as BookingSimulatorDB
    participant HO as HotelOps
    UI->>API: POST /api/bookings/{code}/check-out
    API->>DB: Transaction: cập nhật booking/phòng + sự kiện PENDING
    DB-->>API: Commit OK
    alt Mode = STANDALONE
        API-->>UI: 200, outboundStatus=PENDING
    else Mode = INTEGRATED
        API->>HO: POST /api/integration/booking-events<br/>Authorization: ApiKey [redacted]<br/>Idempotency-Key: eventId
        alt 202 hoặc 200 duplicate
            HO-->>API: Accepted
            API->>DB: ACKNOWLEDGED
        else Lỗi / timeout 10s
            HO-->>API: 4xx/5xx/không phản hồi
            API->>DB: FAILED + LastError
        end
        API-->>UI: 200, outboundStatus=ACKNOWLEDGED|FAILED
    end
```

> **Chưa có bằng chứng** phía HotelOps thật nhận sự kiện (test `[IN]` SKIP).

### 7.8. HotelOps gửi trạng thái phòng (callback inbound)

```mermaid
flowchart TD
    A[HotelOps POST /api/integration/room-status] --> B{X-Api-Key hợp lệ?}
    B -- Không --> Z1[401 UNAUTHORIZED]
    B -- Có --> C{schemaVersion 1.0/1.1 và roomStatus thuộc<br/>DIRTY/CLEANING/INSPECTION/READY/OUT_OF_SERVICE/MAINTENANCE?}
    C -- Không --> Z2[400 VALIDATION_ERROR, không lưu]
    C -- Có --> D{eventId đã áp dụng?}
    D -- Có --> Z3[200 duplicate:true]
    D -- Không --> E{Phòng tồn tại? turnover không cũ?<br/>occurredAt không cũ? Phòng không OCCUPIED?<br/>READY đủ điều kiện?}
    E -- Không --> F[Lưu sự kiện REJECTED → trả lỗi 4xx]
    E -- Có --> G{Phòng RESERVED giữ booking<br/>và status = READY?}
    G -- Có --> H[Giữ RESERVED, cập nhật turnover/blocked]
    G -- Không --> I[Nhả giữ nếu có, áp status<br/>nguồn HOTELOPS]
    H --> J[Lưu InboundReceipt + sự kiện RECEIVED]
    I --> J
    J --> K[200 accepted:true, applied:true]
```

> Endpoint cần khóa inbound đã cấu hình. Môi trường dev hiện **chưa cấu hình** (KI-05), nên mọi request đều 401.

### 7.9. Mô phỏng độc lập (không có HotelOps)

```mermaid
flowchart TD
    A[Hộp cài đặt: Simulation Panel] --> B{Mode = STANDALONE?}
    B -- Không --> Z[DELIVERY_STATE_INVALID; UI ẩn panel]
    B -- Có --> C[Chọn phòng có trong bảng chuyển đổi 5.14]
    C --> D[Chọn đích hợp lệ cho trạng thái hiện tại]
    D --> E{Đích READY và phòng khóa,<br/>hoặc MAINTENANCE → READY chưa xác nhận?}
    E -- Có --> Y[READY_CONDITION_NOT_MET]
    E -- Không --> F[Phòng → đích, nguồn SIMULATED<br/>rời RESERVED thì nhả giữ]
    F --> G[Sự kiện INBOUND ROOM_STATUS SIMULATED, RECEIVED<br/>Không receipt, turnover giữ nguyên]
```

Mô phỏng **khác** tích hợp thật: không qua API key, không ghi receipt, có nhãn `SIMULATED` ở payload và nguồn trạng thái.

### 7.10. Gửi lại (Retry)

```mermaid
flowchart TD
    A[Integration Data: nút Gửi lại] --> B{Sự kiện tồn tại?}
    B -- Không --> Z1[VALIDATION_ERROR 400]
    B -- Có --> C{OUTBOUND và FAILED?}
    C -- Không --> Z2[DELIVERY_STATE_INVALID]
    C -- Có --> D{Mode = INTEGRATED?}
    D -- Không --> Z2
    D -- Có --> E[Gửi lại cùng eventId, cùng payload]
    E --> F{HotelOps trả 202/200 duplicate?}
    F -- Có --> G[ACKNOWLEDGED]
    F -- Không --> H[FAILED, Attempts+1]
```

### 7.11. Reset

```mermaid
flowchart TD
    A[Settings: Reset dữ liệu] --> B[GET preview: số booking, sự kiện,<br/>lịch sử chuyển, receipt, phòng HOTELOPS]
    B --> C[Người dùng gõ RESET để xác nhận]
    C --> D{Mode = STANDALONE?}
    D -- Không --> Z1[RESET_NOT_ALLOWED]
    D -- Có --> E{confirm = true?}
    E -- Không --> Z2[RESET_CONFIRMATION_REQUIRED]
    E -- Có --> F[Phòng nguồn ≠ HOTELOPS → seed<br/>Phòng HOTELOPS giữ trạng thái, nhả booking]
    F --> G[Thêm phòng seed bị thiếu]
    G --> H[Xóa RoomMoveHistories, BookingEvents,<br/>InboundReceipts, Bookings]
    H --> I[Giữ IntegrationSettings]
```

---

## 8. Giao diện theo màn hình

Frontend: `web/src/`. Gọi API qua `web/src/lib/api-client.ts`. Routing trong `App.tsx`: `/` → Room Board, `/bookings` → Bookings; đường dẫn khác (kể cả `/integration`) chuyển về `/`.

### 8.1. Khung chung (`components/AppLayout.tsx`)

| Thành phần | Mô tả | API |
| :--- | :--- | :--- |
| Thanh điều hướng | Room Board, Bookings | — |
| Nút chỉ báo chế độ | "Tích hợp HotelOps" (xanh), "Chạy độc lập" (vàng), "Mất kết nối API" (đỏ, khi tải chế độ lỗi), "Đang tải…". Bấm vào mở Settings | `GET /api/simulation/mode` |
| Toast | Kết quả thao tác (`lib/command-result.ts`) | — |

**Nội dung toast sau thao tác booking** (`describeCommandResult`):

| Tình huống | Toast |
| :--- | :--- |
| `idempotent` | info: "{Thao tác}: đã thực hiện trước đó" |
| `outboundStatus = FAILED` | error: "{Thao tác} thành công, gửi HotelOps lỗi" + lỗi + "Bấm trạng thái kết nối HotelOps để kiểm tra." |
| `ACKNOWLEDGED` | success: "… HotelOps đã xác nhận." |
| `PENDING`, chế độ độc lập | success: "… Chạy độc lập, không gửi HotelOps." |
| `PENDING`, chế độ khác | info: "{Thao tác}: mới lưu ở Booking" (REQ-201) |

### 8.2. Room Board (`pages/RoomBoardPage.tsx`)

| Thành phần | Chi tiết | Hiện / ẩn / vô hiệu | API |
| :--- | :--- | :--- | :--- |
| Nút "Làm mới" | Tải lại | Luôn hiện | `GET /api/rooms` |
| Nút "Đặt phòng" | Mở form ở `/bookings?new=reservation` | Luôn hiện | — |
| Ô tìm mã phòng | Debounce 300 ms | — | `GET /api/rooms?search=` |
| Lọc chi nhánh / tầng / loại | Tùy chọn sinh từ tất cả phòng | — | `GET /api/rooms?...` |
| Lọc trạng thái | 8 trạng thái (gồm "Đang bảo trì") | — | |
| Bộ đếm | "x / tổng phòng"; link "Xóa bộ lọc"; vùng "Thống kê trạng thái phòng" với một số cho mỗi trạng thái, "Phòng trống", "Sẵn sàng đón khách" | Link hiện khi có lọc | — |
| Thẻ phòng | Mã, loại, tầng, sức chứa, chi nhánh, badge trạng thái, "Đón khách được"/"Chưa đón khách", badge "Khóa", turnover, badge nguồn, booking hiện tại/sắp tới (khách, số khách, ngày, mã) hoặc "Không có booking hiện tại hoặc sắp tới", thời điểm "Cập nhật trạng thái" | Badge "Khóa" khi `isBlocked` | — |
| Nút thao tác | Theo `availableActions` từ backend; nếu rỗng: "Không có thao tác khả dụng ở trạng thái này" | **Mọi nút vô hiệu** khi đang có thao tác chạy | xem dưới |

| Nút | Hành động | Xác nhận | API |
| :--- | :--- | :--- | :--- |
| RESERVE | Mở `/bookings?new=reservation&room=X` | — | — |
| WALK_IN | Mở `/bookings?new=walk-in&room=X` | — | — |
| MOVE | Mở `/bookings?booking=CODE&action=move` | — | — |
| CHECK_IN | Gọi ngay | **Không** có hộp xác nhận | `POST .../check-in` |
| CHECK_OUT | ConfirmDialog | Có | `POST .../check-out` |
| CANCEL | ConfirmDialog | Có | `POST .../cancel` |

Booking dùng cho nút: CHECK_OUT/MOVE dùng booking IN_HOUSE; các nút khác dùng booking RESERVED (upcoming).

| Trạng thái màn hình | Hiển thị |
| :--- | :--- |
| Loading | "Đang tải danh sách phòng…" |
| Empty | "Không có phòng khớp bộ lọc" |
| Error | ErrorState với nút thử lại |
| Success | Toast, sau đó tải lại toàn bộ. Lỗi hiện trong dialog hoặc toast |

**Frontend so với backend:** nút được quyết định hoàn toàn bởi `availableActions` của backend; frontend không tự tính.

### 8.3. Bookings (`pages/BookingsPage.tsx`)

| Thành phần | Chi tiết | API |
| :--- | :--- | :--- |
| Nút Làm mới / Walk-in / Đặt phòng | Walk-in và Đặt phòng mở `BookingFormModal` | `GET /api/bookings` |
| Lọc | Tìm mã hoặc tên khách (debounce), trạng thái (4), mã phòng (debounce) | `GET /api/bookings?search&status&roomCode` |
| Bộ đếm | "N booking" | — |
| Bảng | Booking (nút mã + nguồn), Khách, Phòng, Lưu trú, Trạng thái, Cập nhật, mũi tên mở | — |
| Empty | "Chưa có booking" (kèm nút Đặt phòng), hoặc "Không có booking khớp bộ lọc" | — |
| Tham số URL | `new` (reservation/walk-in), `room`, `booking`, `action=move` điều khiển modal/drawer | — |

#### 8.3.1. Form đặt phòng / walk-in (`components/BookingFormModal.tsx`)

| Trường | Reservation | Walk-in | Kiểm tra phía client |
| :--- | :--- | :--- | :--- |
| Phòng | Loại phòng bị khóa, MAINTENANCE và OUT_OF_SERVICE | Chỉ READY và không khóa | Bắt buộc |
| Tên khách (`#bf-guest`) | ✓ | ✓ | Bắt buộc, ≤ 120 |
| Điện thoại (`#bf-phone`) | ✓ | ✓ | Bắt buộc, 7..15 chữ số |
| Email (`#bf-email`) | ✓ | ✓ | Tùy chọn, đúng định dạng, ≤ 254 |
| CCCD/hộ chiếu (`#bf-id`) | Tùy chọn | **Bắt buộc** | 6..30 chữ-số |
| Nguồn đặt | Chọn kênh; ô mã OTA chỉ hiện với Booking.com/Agoda | Cố định "Walk-in trực tiếp" | OTA ≤ 50 |
| Người lớn / Trẻ em (`#bf-adults`, `#bf-children`) | ✓ | ✓ | ≥ 1 / ≥ 0; tổng ≤ sức chứa |
| Ngày nhận | Mặc định hôm nay | "Hôm nay (nhận ngay)" (cố định) | Reservation: bắt buộc, không ở quá khứ |
| Ngày trả | Mặc định ngày mai | Mặc định ngày mai | Bắt buộc, sau ngày nhận |
| Giờ đến / giờ đi dự kiến | ✓ / ✓ | — / ✓ | `HH:mm` |
| Đặt cọc (`#bf-deposit`) | ✓ | ✓ | 0..tổng dự kiến |
| Tài chính (mô phỏng) | Nhóm chỉ đọc: đơn giá, số đêm, tổng dự kiến (`booking-finance`) | như Reservation | Giá từ `GET /api/rooms/catalog` |
| Ghi chú | ✓ | ✓ | ≤ 500 |

- Form dùng `Modal` cỡ `xl`, chia nhóm; ở 390px các cột xếp một hàng. Popup và trang không cuộn ngang (E2E kiểm ở 1440px và 390px).
- Lỗi hiển thị sau lần bấm gửi đầu tiên.
- Phòng truyền sẵn từ URL luôn nằm trong danh sách; nếu không hợp lệ thì bị vô hiệu.
- Nút: "Đóng", "Tạo đặt phòng" / "Tạo walk-in".
- Phòng/giá lấy từ `GET /api/rooms/catalog`; phòng trống theo khoảng ngày từ `GET /api/rooms/availability`.
- Gửi → `POST /api/bookings` hoặc `/api/bookings/walk-in` → toast → làm mới → mở drawer chi tiết booking mới. Lỗi server hiển thị ngay trong form.

#### 8.3.2. Drawer chi tiết (`components/BookingDetailDrawer.tsx`)

| Nút | Hiện khi | Xác nhận | API |
| :--- | :--- | :--- | :--- |
| Nhận phòng | RESERVED và `checkInDate ≤ hôm nay < checkOutDate`, hôm nay theo **Asia/Ho_Chi_Minh** (`todayIso`) | Không | `POST .../check-in` |
| Trả phòng | IN_HOUSE | Có | `POST .../check-out` |
| Chuyển phòng | IN_HOUSE | Mở MovePanel | `POST .../room-move` |
| Hủy booking | RESERVED | Có | `POST .../cancel` |
| (không nút) | CHECKED_OUT / CANCELLED | "Booking đã kết thúc, không còn thao tác khả dụng." | — |

- **Nhận phòng thiếu thông tin:** nếu booking chưa có giấy tờ (hoặc điện thoại, với booking cũ), `GuestIdDialog` ("Bổ sung thông tin nhận phòng") chỉ hiện ô còn thiếu (`#gi-id`, `#gi-phone`), kiểm tra tại chỗ rồi gửi `check-in` kèm giá trị bổ sung.
- **Nhóm thông tin:** drawer hiện 5 nhóm như 5.8; CCCD/hộ chiếu chỉ hiện dạng che.
- **MovePanel:**
  - Tải phòng `GET /api/rooms?status=READY`, rồi lọc (`isMoveTarget`): READY, không khóa, khác phòng hiện tại, đủ chỗ, không có booking RESERVED/IN_HOUSE trùng khoảng [hôm nay, ngày trả).
  - Nếu không còn phòng: "Không có phòng Sẵn sàng, không khóa và đủ chỗ…".
  - 4 radio tình trạng phòng nguồn, mặc định "Cần kiểm tra"; "Chưa sử dụng (đã xác nhận)" cần tick checkbox xác nhận; "Cần bảo trì" cần nhập "Mô tả sự cố (bắt buộc)"; các nhánh khác có ô "Lý do (không bắt buộc)", tối đa 500 ký tự.
  - Xem trước (`previewMove`): trạng thái phòng nguồn sau chuyển theo nhánh, chế độ và cờ khóa; phòng đích → Có khách.
  - Lỗi form (`moveFormError`) hiện sau khi bấm gửi; server vẫn kiểm tra lại.
- **Lịch sử:** gộp sự kiện và lịch sử chuyển phòng theo thời gian.
  - Sự kiện: loại, badge trạng thái gửi, hướng ("Gửi HotelOps"/"Nhận từ HotelOps"), số lần thử, eventId, lỗi.
  - Chuyển phòng: "từ → đến", nhãn tình trạng phòng nguồn, trạng thái nguồn sau chuyển và lý do.
  - Rỗng: "Chưa có sự kiện."

**Frontend so với backend:** điều kiện nút Nhận phòng ở drawer tự tính ở frontend nhưng cùng múi giờ Asia/Ho_Chi_Minh với backend. Backend vẫn là lớp chặn cuối (`CHECK_IN_DATE_INVALID`).

### 8.4. Integration Data (đã bỏ khỏi giao diện)

> Trang `IntegrationDataPage.tsx` đã xóa theo SPEC 3.5.0. Mô phỏng nằm trong hộp cài đặt; bảng dưới đây chỉ còn giá trị tham chiếu API.

| Thành phần | Chi tiết | Hiện / vô hiệu | API |
| :--- | :--- | :--- | :--- |
| Làm mới | | | `GET /api/integration/events` |
| Xuất JSON | Tải danh sách hiện tại | Vô hiệu khi danh sách rỗng | — |
| SimulationPanel | Chọn phòng (trạng thái có trong `SIMULATION_TRANSITIONS`), chọn đích theo bảng 5.14, checkbox "Xác nhận sự cố bảo trì … đã được xử lý xong (maintenanceResolved)" khi MAINTENANCE → READY, nút "Mô phỏng" | Chỉ hiện khi STANDALONE; nút vô hiệu khi chưa chọn phòng/đích hoặc MAINTENANCE → READY chưa tick | `POST /api/simulation/room-status` |
| Thẻ INTEGRATED | Hiện URL HotelOps, ghi chú "mô phỏng chỉ dùng ở chế độ độc lập" | Chỉ hiện khi INTEGRATED | — |
| Lọc | Hướng (Gửi đi / Nhận về), trạng thái gửi (5) | | `?direction&status` |
| Bộ đếm | "N bản ghi" | | |
| Bảng | Thời điểm (`occurredAt`), Hướng, Sự kiện + badge nguồn, Phòng, Turnover, Trạng thái + số lần thử, Lỗi, thao tác | | |
| "Gửi lại" | ACKNOWLEDGED → toast thành công; khác → toast lỗi | Chỉ hiện khi `canRetry` | `POST .../retry` |
| "Payload" | Drawer: trạng thái, nguồn, số lần thử, lỗi, "Nguồn gốc trường dữ liệu" (badge `FieldClass`), JSON payload, "Tải JSON" | | `GET /api/integration/events/{id}?direction` |
| Empty | "Chưa có bản ghi trao đổi" / "Không có bản ghi khớp bộ lọc" | | |

Kết quả mô phỏng: "Phòng X → Y (SIMULATED, turnover N)".

### 8.5. Settings (modal, `components/SettingsPanel.tsx`)

| Phần | Thành phần | Điều kiện | API |
| :--- | :--- | :--- | :--- |
| Chế độ | 2 thẻ radio "Chạy độc lập" / "Tích hợp HotelOps"; ô URL; badge khóa "Đã cấu hình" / "Chưa cấu hình" kèm **tên** ApiKeyRef (không có giá trị khóa) | "Lưu cấu hình" vô hiệu khi chưa thay đổi hoặc URL rỗng | `GET`/`PUT /api/simulation/mode` |
| Reset | Số liệu xem trước (Booking, Bản ghi trao đổi, Lịch sử chuyển phòng, Biên nhận inbound); "Giữ nguyên phòng nguồn HotelOps: …" | Nút "Reset dữ liệu…" vô hiệu cho đến khi tải xong xem trước **và** khi INTEGRATED (hiện lý do); ConfirmDialog **bắt buộc gõ "RESET"** | `GET`/`POST /api/simulation/reset` |

**Frontend so với backend:** nút reset bị vô hiệu ở chế độ INTEGRATED; backend vẫn từ chối `RESET_NOT_ALLOWED` nếu bị gọi trực tiếp.

### 8.6. Tổng hợp điều kiện frontend so với backend

| Chỗ | Frontend | Backend | Khớp? |
| :--- | :--- | :--- | :--- |
| Nút Room Board | Lấy từ `availableActions` | Tính trong `RoomBoardQuery` | ✅ |
| Nút WALK_IN | Hiện khi phòng READY, không có khách | Còn kiểm tra trùng reservation tương lai | ⚠️ Có thể hiện nút nhưng bị từ chối |
| Form đặt phòng | Loại MAINTENANCE, OUT_OF_SERVICE, phòng khóa | `ROOM_BLOCKED` | ✅ |
| Nút Nhận phòng ở drawer | Giờ Asia/Ho_Chi_Minh | Giờ Việt Nam | ✅ |
| Danh sách phòng đích khi chuyển | READY, không khóa, đủ chỗ, không trùng booking đã biết trên board | Kiểm tra trùng lịch đầy đủ | ✅ (backend vẫn là lớp chặn cuối) |
| SimulationPanel | Ẩn khi INTEGRATED | `DELIVERY_STATE_INVALID` | ✅ |
| Reset | Vô hiệu khi INTEGRATED | `RESET_NOT_ALLOWED` | ✅ |
| Nút Gửi lại | `canRetry` | Còn kiểm tra chế độ INTEGRATED | ⚠️ Có thể hiện ở STANDALONE nếu có sự kiện FAILED cũ |

---

## 9. API và dữ liệu

### 9.1. Danh sách API (20 endpoint)

Schema lỗi chung: `{ "error_code", "message", "request_id", "timestamp" }`.

| # | Method | Endpoint | Mục đích | Gọi khi | Kết quả | Mã lỗi |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | GET | `/api/rooms` | Room Board | Mở Room Board, lọc, sau thao tác | 200 `{items, totalRooms, appliedFilter}` | `VALIDATION_ERROR` |
| 2 | GET | `/api/bookings` | Danh sách booking | Trang Bookings | 200 danh sách | `VALIDATION_ERROR` |
| 3 | GET | `/api/bookings/{code}` | Chi tiết + lịch sử | Mở drawer | 200 | `BOOKING_NOT_FOUND` |
| 4 | POST | `/api/bookings` | Đặt phòng (đủ trường 5.0) | Form đặt phòng | **201** kết quả lệnh | `ROOM_NOT_FOUND`, `INVALID_DATE_RANGE`, `VALIDATION_ERROR`, `GUEST_COUNT_EXCEEDS_CAPACITY`, `ROOM_BLOCKED`, `BOOKING_OVERLAP`, `ROOM_RATE_NOT_CONFIGURED`, `CONCURRENCY_CONFLICT` |
| 5 | POST | `/api/bookings/walk-in` | Walk-in | Form walk-in | **201** | như trên + `ROOM_NOT_READY`, `GUEST_ID_REQUIRED` |
| 6 | POST | `/api/bookings/{code}/check-in` | Nhận phòng (body tùy chọn `{guestIdNumber, guestPhone}`) | Nút Nhận phòng / GuestIdDialog | 200 | `BOOKING_NOT_FOUND`, `ROOM_NOT_FOUND`, `BOOKING_STATUS_INVALID`, `CHECK_IN_DATE_INVALID`, `ROOM_BLOCKED`, `ROOM_NOT_READY`, `BOOKING_OVERLAP`, `GUEST_ID_REQUIRED`, `VALIDATION_ERROR` |
| 7 | POST | `/api/bookings/{code}/check-out` | Trả phòng | Nút Trả phòng | 200 | `BOOKING_NOT_FOUND`, `ROOM_NOT_FOUND`, `BOOKING_STATUS_INVALID` |
| 8 | POST | `/api/bookings/{code}/room-move` | Chuyển phòng (`{targetRoomCode, sourceRoomCondition, unusedConfirmed, reason}`) | MovePanel | 200 | `VALIDATION_ERROR`, `BOOKING_NOT_FOUND`, `ROOM_NOT_FOUND`, `BOOKING_STATUS_INVALID`, `GUEST_COUNT_EXCEEDS_CAPACITY`, `ROOM_BLOCKED`, `ROOM_NOT_READY`, `BOOKING_OVERLAP` |
| 9 | POST | `/api/bookings/{code}/cancel` | Hủy | Nút Hủy | 200 | `BOOKING_NOT_FOUND`, `ROOM_NOT_FOUND`, `BOOKING_STATUS_INVALID` |
| 10 | GET | `/api/integration/events` | Danh sách sự kiện (≤ 200) | Integration Data | 200 | `VALIDATION_ERROR` |
| 11 | GET | `/api/integration/events/{eventId}` | Chi tiết + phân loại trường | Nút Payload | 200 | `VALIDATION_ERROR` (không tìm thấy) |
| 12 | POST | `/api/integration/events/{eventId}/retry` | Gửi lại | Nút Gửi lại | 200 | `VALIDATION_ERROR`, `DELIVERY_STATE_INVALID` |
| 13 | POST | `/api/integration/room-status` | Inbound từ HotelOps (header `X-Api-Key`) | HotelOps gọi | 200 `{accepted, applied, duplicate?}` | `UNAUTHORIZED`, `VALIDATION_ERROR`, `ROOM_NOT_FOUND`, `STALE_TURNOVER`, `STALE_EVENT`, `ROOM_STATE_CONFLICT`, `READY_CONDITION_NOT_MET` |
| 14 | GET | `/api/simulation/mode` | Đọc chế độ | Khởi động app, Settings | 200 `{mode, hotelOpsBaseUrl, apiKeyRef, apiKeyConfigured, ...}` | `INTERNAL_ERROR` |
| 15 | PUT | `/api/simulation/mode` | Đổi chế độ / URL | Lưu cấu hình | 200 | `VALIDATION_ERROR` |
| 16 | POST | `/api/simulation/room-status` | Mô phỏng (`{roomCode, roomStatus, maintenanceResolved}`) | Nút Mô phỏng | 200 | `VALIDATION_ERROR`, `DELIVERY_STATE_INVALID`, `ROOM_NOT_FOUND`, `READY_CONDITION_NOT_MET` |
| 17 | GET | `/api/simulation/reset` | Xem trước reset | Mở Settings | 200 số lượng | — |
| 18 | POST | `/api/simulation/reset` | Reset (`{confirm}`) | Xác nhận "RESET" | 200 | `RESET_NOT_ALLOWED`, `RESET_CONFIRMATION_REQUIRED` |
| 19 | GET | `/api/rooms/catalog` | Danh mục phòng, sức chứa, đơn giá mô phỏng | Mở form đặt phòng/walk-in | 200 | — |
| 20 | GET | `/api/rooms/availability?branchCode&roomTypeCode&checkInDate&checkOutDate` | Phòng trống theo khoảng ngày | Chọn ngày trong form | 200 | `VALIDATION_ERROR` |

Endpoint 1, 19 và 20 là truy vấn phòng. Các lệnh 4–9 trả kèm `outboundEventId`, `outboundStatus`, `outboundError`, `idempotent`.

### 9.2. Mã lỗi (25 mã trong `Shared/Errors/ErrorCodes.cs`)

| HTTP | Mã | Có được dùng? |
| :-: | :--- | :--- |
| 400 | `VALIDATION_ERROR`, `INVALID_DATE_RANGE`, `GUEST_COUNT_EXCEEDS_CAPACITY`, `RESET_CONFIRMATION_REQUIRED`, `GUEST_ID_REQUIRED` | ✅ |
| 401 | `UNAUTHORIZED` | ✅ |
| 404 | `BOOKING_NOT_FOUND`, `ROOM_NOT_FOUND` | ✅ |
| 409 | `BOOKING_OVERLAP`, `BOOKING_STATUS_INVALID`, `ROOM_NOT_READY`, `ROOM_BLOCKED`, `STALE_TURNOVER`, `DELIVERY_STATE_INVALID`, `CHECK_IN_DATE_INVALID`, `ROOM_STATE_CONFLICT`, `STALE_EVENT`, `RESET_NOT_ALLOWED`, `CONCURRENCY_CONFLICT` | ✅ |
| 422 | `READY_CONDITION_NOT_MET`, `ROOM_RATE_NOT_CONFIGURED` | ✅ |
| 500 | `INTERNAL_ERROR` | ✅ |
| 502 | `HOTELOPS_UNREACHABLE`, `HOTELOPS_REJECTED` | ❌ Định nghĩa nhưng không ném |
| (200) | `DUPLICATE_EVENT` | ❌ Định nghĩa nhưng không dùng; trùng inbound trả `duplicate:true` |

**Tổng: 25 mã, 22 được dùng.**

### 9.3. Bảng dữ liệu (6 bảng, DB `BookingSimulatorDB`)

| Bảng | Cột chính | Ghi chú |
| :--- | :--- | :--- |
| `Rooms` | RoomId (PK), RoomCode, BranchCode, Floor, RoomTypeCode, Capacity, Status (8 giá trị, không còn AVAILABLE), IsBlocked, CurrentBookingId?, TurnoverNo, LastStatusSource, LastStatusAt, RowVersion | `RowVersion` để phát hiện ghi đè đồng thời |
| `Bookings` | 12 cột cũ: BookingId (PK), BookingCode (**unique**), RoomId (FK → Rooms), GuestName, GuestCount, CheckInDate, CheckOutDate, Status, Source, Note, CreatedAt, UpdatedAt. **13 cột mới (migration `BookingInformation`, tổng 25):** AdultCount, ChildCount, 11 cột nullable (điện thoại, email, giấy tờ, kênh đặt, mã OTA, giờ đến/đi dự kiến, đơn giá, tổng dự kiến, tiền cọc, `ActualCheckInAt`) | Booking cũ: AdultCount = GuestCount, ChildCount = 0, 11 cột còn lại NULL. Chưa có thời điểm trả/hủy thực tế |
| `BookingEvents` | EventId, BookingId? (FK), EventType, Direction, RoomCode, TurnoverNo, OccurredAt, Source, Payload (JSON), Status, Attempts, CreatedAt, LastAttemptAt, LastError | **Unique (EventId, Direction)**. Inbound không có BookingId |
| `InboundReceipts` | EventId (PK), RoomCode, TurnoverNo, AppliedStatus, Inspection, ReceivedAt | Chỉ inbound thật được áp dụng; mô phỏng không ghi |
| `IntegrationSettings` | Mode, HotelOpsBaseUrl, ApiKeyRef, UpdatedAt | Một bản ghi; `ApiKeyRef` là **tên** khóa, không phải giá trị |
| `RoomMoveHistories` | BookingId (FK), FromRoomId, ToRoomId, MovedAt, SourceRoomCondition, SourceStatusAfter, Reason (≤ 500) | 3 cột mới từ T025–T030; dòng cũ để NULL |

```mermaid
erDiagram
    Rooms ||--o{ Bookings : "RoomId"
    Rooms |o--o| Bookings : "CurrentBookingId (giữ/đang ở)"
    Bookings ||--o{ BookingEvents : "BookingId (outbound)"
    Bookings ||--o{ RoomMoveHistories : "BookingId"
    Rooms ||--o{ RoomMoveHistories : "From/ToRoomId"
    Rooms ||..o{ InboundReceipts : "RoomCode (logic)"
    Rooms ||..o{ BookingEvents : "RoomCode (logic)"
```

**Dữ liệu seed** (10 phòng, chi nhánh HCM):

| Phòng | Loại / sức chứa | Trạng thái | Khóa |
| :--- | :--- | :--- | :-: |
| 101 | STD / 2 | DIRTY | |
| 102 | STD / 2 | READY | |
| 103 | STD / 2 | DIRTY | |
| 104 | STD / 2 | READY | ✔ |
| 201 | DLX / 3 | READY | |
| 202 | DLX / 3 | DIRTY | |
| 203 | DLX / 3 | MAINTENANCE | |
| 204 | DLX / 3 | OUT_OF_SERVICE | |
| 301 | SUP / 4 | READY | |
| 302 | SUP / 4 | DIRTY | |

### 9.4. Dữ liệu trao đổi với HotelOps

**Outbound** (`OutboundEventFactory`):

```json
{
  "schemaVersion": "1.1",
  "eventId": "<guid>",
  "eventType": "ROOM_MOVE",
  "occurredAt": "2026-12-06T03:15:00Z",
  "branchCode": "HCM",
  "bookingCode": "BK-2026-ABC123",
  "roomCode": "102",
  "sourceRoomCode": "102",
  "targetRoomCode": "301",
  "roomStatus": "MAINTENANCE",
  "turnoverNo": 3,
  "sourceRoomCondition": "MAINTENANCE_REQUIRED",
  "reason": "Điều hòa hỏng"
}
```

| Thông tin | Giá trị |
| :--- | :--- |
| Gửi tới | `POST {HotelOpsBaseUrl}/api/integration/booking-events` |
| Header | `Authorization: ApiKey [redacted]` (giá trị đọc từ cấu hình theo tên trong `ApiKeyRef`, mặc định `HOTELOPS_API_KEY`); `Idempotency-Key: <eventId>` |
| Timeout | 10 giây |
| Chuyển phòng | `sourceRoomCode`/`targetRoomCode`/`sourceRoomCondition` có giá trị, `roomCode` = phòng nguồn, `roomStatus` = trạng thái nguồn sau chuyển; `reason` có thể null. Loại sự kiện khác: 4 trường này null |
| Schema | Outbound luôn `1.1` (thêm `sourceRoomCondition`, `reason` so với 1.0) |

**Inbound** (HotelOps → Simulator):

```json
{
  "schemaVersion": "1.1",
  "eventId": "hk-0001",
  "occurredAt": "2026-12-06T04:00:00Z",
  "branchCode": "HCM",
  "roomCode": "102",
  "roomStatus": "READY",
  "turnoverNo": 2,
  "cleaningCompleted": true,
  "inspectionResult": "PASSED",
  "blocked": false,
  "hasOpenIssue": false
}
```

| Thông tin | Giá trị |
| :--- | :--- |
| Header | `X-Api-Key: [redacted]` |
| Schema | Chấp nhận `1.0` và `1.1`; `roomStatus` gồm cả `MAINTENANCE` |
| Cấu hình khóa | `Integration:InboundApiKey` hoặc biến môi trường `BOOKING_SIMULATOR_INBOUND_API_KEY`; chưa cấu hình thì luôn 401 |

---

## 10. Bảng thống kê cuối

| # | Hạng mục | Số lượng | Cách đếm (không đếm trùng) |
| :-: | :--- | :-: | :--- |
| 1 | Nhóm chức năng | 15 | FR-01..FR-15 trong SPEC §4 |
| 2 | Thao tác nghiệp vụ booking (ghi) | 6 | Reservation, Check-in, Walk-in, Check-out, Room Move, Cancellation |
| 3 | Thao tác tích hợp (ghi) | 3 | Outbound delivery, Retry, Inbound room status |
| 4 | Thao tác mô phỏng / quản trị (ghi) | 3 | Simulate, Reset, Update mode |
| 5 | Thao tác chỉ đọc | 8 | Room Board, Booking list, Booking detail, Integration list, Integration detail, Mode get + Reset preview (gộp 1, cùng Settings), Room catalog, Room availability |
| 6 | **Tổng thao tác** | **20** | 6 + 3 + 3 + 8 |
| 7 | Enum nghiệp vụ / hệ thống | 9 enum, 37 giá trị | RoomStatus 8 + BookingStatus 4 + DeliveryStatus 5 + BookingSource 2 + BookingEventType 6 + EventDirection 2 + InspectionResult 3 + StatusSource 4 + IntegrationMode 2 |
| 8 | Trong đó trạng thái vòng đời | 17 | RoomStatus 8 + BookingStatus 4 + DeliveryStatus 5 |
| 9 | Enum giao diện / phân loại | 3 enum, 13 giá trị | RoomAction 6 + FieldClass 3 + SourceRoomCondition 4 |
| 10 | Thuộc tính boolean | 18 | Bảng 2.10 (dòng 14 gộp 3 cờ response thành 1) |
| 11 | Loại sự kiện | 6 | 5 outbound + 1 inbound |
| 12 | Chuyển trạng thái phòng | 11 nhóm (R1–R10, R5b) | Bảng 4.1 |
| 13 | Chuyển trạng thái booking | 6 (B1–B6) | Bảng 4.2 |
| 14 | Chuyển trạng thái delivery | 7 (D1–D7) | Bảng 4.3 |
| 15 | Màn hình | 3 trang + 1 modal Settings | Routes trong `App.tsx` + `SettingsPanel` |
| 16 | Lớp phủ khác | 4 loại | BookingFormModal, BookingDetailDrawer, Payload drawer, ConfirmDialog |
| 17 | API endpoint | 20 | Bảng 9.1 |
| 18 | Bảng DB | 6 | Bảng 9.3 |
| 19 | Mã lỗi | 25 (22 dùng) | `ErrorCodes.cs` |
| 20 | Phòng seed | 10 | `SeedData.cs` |
| 21 | Requirement | REQ-001..REQ-143 + NFR | SPEC v3.0.1 |
| 22 | Acceptance Criteria | 91 (AC-001..091); 7 mục `[IN]` cần HotelOps thật (AC-022, 023, 030–033) — BLOCKED | SPEC |
| 23 | Test backend (lần chạy T042) | 255 PASS / 0 FAIL / 2 SKIP `[IN]` | `dotnet test` (tính cả case của Theory); `plans/reports/evidence-261206-1205-nine-commands.txt` |
| 23a | Test frontend (Vitest) | 58 PASS (8 file) | `npm --prefix web run test` |
| 24 | Test E2E | 8 PASS | `web/e2e/` (`app-shell`, `room-turnover-loop`, `booking-information`), DB cô lập, `workers: 1` |
| 25 | Lint frontend | 0 lỗi / 14 cảnh báo | `react-refresh/only-export-components`; Human đã chấp nhận |

---

## 11. Điểm không nhất quán (chỉ ghi nhận, không sửa)

Các điểm dưới đây được ghi nhận khi lập tài liệu. Cột **Trạng thái** cho biết điểm nào đã được T025–T030 xử lý (SPEC 2.0.0); điểm còn lại chỉ ghi nhận, không sửa. Mục 11.6 ghi các Known Issues của T042 (SPEC 3.0.1).

### 11.1. Khoảng trống trong code

| ID | Vấn đề | Ảnh hưởng | Bằng chứng |
| :-: | :--- | :--- | :--- |
| I-01 | ~~`Room.ReleaseAvailable` không được gọi ở đâu~~ | **Đã xử lý (T025–T030):** `AVAILABLE` và `ReleaseAvailable` bị xóa | `Domain/Entities/Room.cs` (grep) |
| I-02 | ~~Phòng AVAILABLE không check-in, walk-in hay mô phỏng được~~ | **Đã xử lý:** migration `RoomStatusV2` đổi AVAILABLE → DIRTY (đã chạy trên `BookingSimulatorDB` ngày 2026-12-06, 3 phòng 101/203/302); seed mới 101/302 DIRTY, 203 MAINTENANCE | Migration, `SeedData.cs` |
| I-02a | ~~Phòng nguồn khi chuyển luôn DIRTY (`ReleaseDirty`)~~ | **Đã xử lý:** `ReleaseAfterMove` theo 4 nhánh (5.5) | `RoomMoveHandler.cs` |
| I-03 | `DUPLICATE_EVENT`, `HOTELOPS_UNREACHABLE`, `HOTELOPS_REJECTED` định nghĩa nhưng không dùng | Lỗi gửi HotelOps nằm trong response 200/201 (`outboundStatus=FAILED`), không phải 502 như SPEC §6.2 | `ErrorCodes.cs` (grep) |
| I-04 | Retry và chi tiết sự kiện trả `VALIDATION_ERROR` 400 khi không tìm thấy, thay vì 404 | Mã lỗi khó hiểu cho client | `RetryOutboundEventHandler`, `IntegrationDataQuery` |
| I-05 | Sự kiện inbound không có `BookingId` | Không hiện trong lịch sử Booking Detail | `BookingEvent.CreateInbound` |
| I-06 | Sự kiện PENDING tạo ở STANDALONE không bao giờ được gửi sau khi chuyển INTEGRATED | HotelOps bỏ lỡ các sự kiện đó | `RetryOutboundEventHandler` (chỉ FAILED) |
| I-07 | Vi phạm unique index (2601/2627) không được thử lại hay ánh xạ lỗi nghiệp vụ | Hiếm, ví dụ trùng mã booking | KI-04 |
| I-08 | Khóa inbound chưa cấu hình ở dev | Inbound luôn 401 | KI-05 |

### 11.2. Hành vi nghiệp vụ cần lưu ý

| ID | Vấn đề | Bằng chứng |
| :-: | :--- | :--- |
| I-09 | Room Board hiện WALK_IN dù có reservation tương lai; backend có thể từ chối `BOOKING_OVERLAP` | `RoomBoardQuery.BuildItem` |
| I-10 | Mô phỏng không bắt buộc thứ tự (DIRTY → READY trực tiếp), khác vòng đời cleaning → inspection trong SPEC | `SimulateRoomStatusHandler` |
| I-11 | Inbound khác READY trên phòng RESERVED nhả giữ, booking vẫn RESERVED (khớp AC-048) | `ApplyInboundRoomStatusHandler` |
| I-12 | ~~Hủy booking đang giữ phòng bị khóa: phòng giữ RESERVED và hold~~ **Đã xử lý (REQ-042):** phòng về READY, nhả giữ, giữ cờ khóa | `Room.ReleaseReservation` |
| I-13 | Trả phòng sớm không có xử lý riêng (không ghi ngày trả thực tế) | `Early_check_out_uses_the_same_flow` |

### 11.3. SPEC so với code

| ID | SPEC | Code | Ghi chú |
| :-: | :--- | :--- | :--- |
| I-14 | AC-001 "Given phòng READY" cho đặt phòng | Đặt được mọi phòng `IsSellable` | Phù hợp AS-02, nhưng AC viết hẹp hơn |
| I-15 | §5.2 có `actualCheckInAt`, `actualCheckOutAt`, `cancelledAt`; AC-005 yêu cầu "thời điểm nhận phòng thực tế" | Booking chỉ có `CreatedAt`, `UpdatedAt` | Thiếu trường |
| I-16 | §5.2 BookingEvent có `fromBookingStatus`/`toBookingStatus`, `fromRoomStatus`/`toRoomStatus`, `sourceRoomId` | Không có | Thiếu trường |
| I-17 | RoomMoveHistory có `sourceTurnoverNo` | Không có | Thiếu trường |
| I-18 | §5.1/§5.3 `lastStatusSource` chỉ SIMULATOR/HOTELOPS | 4 giá trị (thêm SEED, SIMULATED) | Code mở rộng |
| I-19 | (Ngầm định có sự kiện walk-in) | Walk-in phát `CHECK_IN` | Không có `WALK_IN` event type |
| I-20 | AC-033: mô phỏng ở INTEGRATED bị từ chối | Mã `DELIVERY_STATE_INVALID` | Tên mã không sát nghĩa |
| I-21 | GBR-039: phòng mới mặc định DIRTY | `Room.Create` mặc định DIRTY; seed vẫn có nhiều trạng thái để demo | Khớp phần phòng mới; seed là dữ liệu mẫu |
| I-22 | AC-007 "phòng READY và không có reservation" cho walk-in | Code kiểm tra trùng lịch, không cấm mọi reservation | Diễn đạt khác |
| I-23 | §6.2 `DUPLICATE_EVENT` (200), `HOTELOPS_*` (502) | Không dùng (I-03) | |

### 11.4. Frontend so với backend

| ID | Vấn đề | Bằng chứng |
| :-: | :--- | :--- |
| I-24 | ~~Form đặt phòng cho chọn OUT_OF_SERVICE~~ **Đã xử lý:** loại MAINTENANCE và OUT_OF_SERVICE | `BookingFormModal.tsx` |
| I-25 | ~~Nút Nhận phòng ở drawer dùng giờ trình duyệt~~ **Đã xử lý (REQ-113):** `todayIso` theo Asia/Ho_Chi_Minh | `lib/labels.ts` |
| I-26 | ~~Nút reset hiện cả khi INTEGRATED~~ **Đã xử lý:** vô hiệu kèm lý do | `SettingsPanel.tsx` |
| I-27 | CHECK_IN trên Room Board chạy ngay, không xác nhận (CHECK_OUT/CANCEL có) | `RoomBoardPage.tsx` |
| I-28 | ~~MovePanel không lọc trùng lịch~~ **Đã xử lý:** `isMoveTarget` loại phòng có booking trùng khoảng lưu trú còn lại | `BookingDetailDrawer.tsx` |

### 11.5. Bằng chứng tích hợp thật

| ID | Vấn đề |
| :-: | :--- |
| I-29 | Tích hợp HotelOps thật **chưa được chứng minh**: `Real_hotelops_acknowledges_outbound_event` và `Real_hotelops_pushes_room_status_to_simulator` SKIP; AC `[IN]` (AC-022, 023, 030–033) BLOCKED |

### 11.6. Known Issues sau T042 (SPEC 3.0.1)

| ID | Vấn đề | Trạng thái |
| :-: | :--- | :--- |
| I-30 | **TRACE-T1:** tên test không chứa literal `REQ-XXX`/`AC-XXX`; liên kết test ↔ REQ dựa trên tên test và evidence task, nên truy vết tự động theo id chưa đạt. Không refactor test | Ghi nhận; chờ Human disposition |
| I-31 | Diễn tập migration chưa chứng minh bảo toàn `InboundReceipts` bằng dữ liệu thật: bảng có 0 dòng, migration không chạm bảng này | Giới hạn đã biết |
| I-32 | Lint frontend còn 14 cảnh báo `react-refresh/only-export-components` (0 lỗi) | Human đã chấp nhận |
| I-33 | Ba ngoại lệ phạm vi UI: `Modal.tsx` thêm cỡ `xl`; `BookingsPage.tsx` và `IntegrationDataPage.tsx` thêm `relative` | Human đã phê duyệt |
| I-34 | `web/playwright.config.ts` đặt `workers: 1` vì các spec dùng chung một API và một DB cô lập (chạy song song tranh phòng). Chỉ đổi cấu hình E2E, không đổi test hay assertion | Đã xử lý |
| I-35 | DB test không chạy backfill của migration; booking cũ chèn bằng SQL thô phải tự điền `AdultCount`/`ChildCount` | Ghi nhận cho người viết test |
| I-36 | AC `[IN]` (AC-022, 023, 030–033) BLOCKED; 2 test `Real_hotelops_*` SKIP. Tích hợp HotelOps thật chưa được chứng minh | BLOCKED |

---

*Tài liệu được lập từ source code hiện tại và cập nhật sau T042 (SPEC 3.0.1). Số liệu test lấy từ lần chạy verification T042 (DB test cô lập); không truy cập HotelOps.*
