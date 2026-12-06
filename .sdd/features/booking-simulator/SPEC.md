# SPEC — Lightweight Booking Simulator

| Trường | Giá trị |
| :--- | :--- |
| Feature slug | `booking-simulator` |
| Artifact | `SPEC.md` |
| Version | `3.0.1` |
| Status | `APPROVED & LOCKED` |
| Ngôn ngữ artifact | Tiếng Việt; mã trạng thái, mã lỗi, tên field và định danh kỹ thuật giữ tiếng Anh |
| Context nguồn | `.sdd/features/booking-simulator/CONTEXT.md` — `Status: APPROVED`, reviewer `tranc (Project Owner)`, 2026-12-05 |
| Methodology Profile | `DETAILED`; risk posture `elevated`; decision owner: Human project owner (`solo`). Kế thừa từ Context, không đổi level |
| High-risk review route | Adversarial pre-mortem + domain walkthrough bắt buộc; Human Final Review của Project Owner trước khi lock |
| Architecture Profile | `.sdd/architecture-profile.md` v1.1.0 — binding chọn theo Human Decision 2026-12-05: ASP.NET Core Web API + C#, React + TypeScript, Microsoft SQL Server, REST hai chiều |
| Verification command | Chín exact command trong `.sdd/architecture-profile.md` (restore/build/test backend; install/typecheck/lint/test/build/test:e2e frontend) |

> **Phạm vi artifact này.** Spec mô tả behavior, data contract, error và NFR. Spec không chứa schema vật lý, migration, package, decorator hay CLI command chưa được approve trong Architecture Profile.

---

## 0. Clarification-First Record

Mỗi điểm chưa chắc chắn từ `CONTEXT.md` được liệt kê kèm disposition. Không có mục nào còn ở trạng thái "chưa disposition".

| ID | Loại | Điểm chưa chắc | Disposition | Ảnh hưởng |
| :--- | :--- | :--- | :--- | :--- |
| C-01 | Business logic | Xung đột C-01 giữa Report 1/2 và Report 3/4 về phạm vi sự kiện | **Resolved bởi Human Decision Q-05**: ưu tiên Report 3 và Report 4 cho nghiệp vụ đã đặc tả; Report 1/2 giữ vai trò mục tiêu và phạm vi ban đầu; giữ Reservation, Check-in, Check-out, Room Move, Cancellation | Xác định FR-02..FR-07 |
| C-02 | Business logic | Cơ chế tích hợp với HotelOps chưa tồn tại | **Resolved bởi Human Decision Q-01**: website độc lập, database riêng, REST hai chiều bắt buộc cho MVP, không ghi trực tiếp DB của nhau, không cơ chế đồng bộ phức tạp, đặc tả Integration Contract tối thiểu như yêu cầu mới | Xác định §10 Integration Contract (PROPOSED) |
| C-03 | Business logic | Bảy sự kiện UNKNOWN trong `CONTEXT.md` §9: Walk-in, Stay-over, Extend Stay, No-show, Do Not Disturb, Guest Cleaning Request, Early Check-out | **Resolved**: Walk-in và Early Check-out được đưa vào MVP theo yêu cầu Human (FR-04, FR-05); năm sự kiện còn lại vào Out of Scope; Extend Stay deferred riêng | Giới hạn FR và §8 |
| C-04 | Business logic | HotelOps không có bảng booking, guest hay stay; không thể nhận guest name, guest count, ngày đến/đi | **Resolved**: Simulator sở hữu dữ liệu guest của chính nó; dữ liệu đó không nằm trong payload gửi HotelOps | §5, §10 |
| C-05 | Business logic | Chưa xác định ai tăng `turnover_no` | **Approved assumption AS-01**: mỗi hệ thống giữ bộ đếm riêng; Simulator tăng khi Check-out và khi Room Move rời phòng đang có khách; giá trị nhận từ HotelOps không làm giảm bộ đếm cục bộ | REQ-026, REQ-036, REQ-057 |
| C-06 | Business logic | Reservation cho tương lai có thể làm sai trạng thái phòng hiện tại | **Approved assumption AS-02** (làm rõ tại v1.0.3 theo Human Decision HD-01): so sánh theo ngày nghiệp vụ `Asia/Ho_Chi_Minh`; reservation có ngày nhận sau ngày nghiệp vụ hiện tại giữ nguyên trạng thái phòng; reservation nhận hôm nay chỉ giữ phòng ở `RESERVED` khi phòng đủ điều kiện | REQ-013, REQ-086, REQ-087 |
| C-07 | Business logic | Room Move cho booking chưa nhận phòng (Reserved → Ready, có trong `CONTEXT.md` A7) | **Deferred**: FR-06 chỉ áp dụng cho khách đang lưu trú; nhánh Reserved → Ready không thuộc MVP | §8 |
| C-08 | Constraint kỹ thuật | Chưa có endpoint hay schema trao đổi dữ liệu | **Resolved**: toàn bộ §10 là `PROPOSED`, không phải API đã tồn tại; cần Human và phía HotelOps chấp thuận trước khi tích hợp thật | §10, blocker B-03 |
| C-09 | Constraint kỹ thuật | NFR chưa có ngưỡng đo | **Resolved tại Spec**: ngưỡng cụ thể ghi trong §4, đánh dấu là ngưỡng đề xuất để Human xác nhận khi lock | §4 |
| C-10 | Constraint kỹ thuật | Chưa có cơ chế xác thực cho người dùng Simulator | **Approved assumption AS-03**: MVP chạy cục bộ, một vai trò vận hành, không có đăng nhập và không phân quyền; API nhận trạng thái từ HotelOps dùng API key lấy từ cấu hình | §2, REQ-054, REQ-063 |
| C-11 | Edge case | Trạng thái `READY` là giá trị readiness suy ra trong HotelOps, không phải giá trị occupancy lưu trữ | **Resolved**: Simulator lưu `READY` như trạng thái phòng của chính nó, ghi rõ nguồn gốc và không tuyên bố đây là giá trị `rooms.operational_status` của HotelOps | §5.1 |
| C-12 | Edge case | Phòng bị block và phòng có room issue chưa mở | **Resolved**: Simulator theo dõi cờ `isBlocked`; điều kiện room issue được HotelOps gửi kèm trong payload trạng thái, Simulator không tự quản lý room issue | REQ-017, REQ-059 |
| C-13 | Edge case | Ngôn ngữ giao diện và múi giờ | **Approved assumption AS-04**: giao diện tiếng Việt, mã nghiệp vụ tiếng Anh; mọi mốc thời gian lưu theo UTC và hiển thị theo `Asia/Ho_Chi_Minh` | NFR-011 |
| C-14 | Edge case | Đường dẫn API tích hợp thực tế chưa tồn tại | **Approved assumption AS-05**: đường dẫn trong §10 là đề xuất; khi triển khai thật phải khớp hợp đồng do phía HotelOps phê duyệt | §10 |

**Bổ sung v1.0.3 — Clarification-First cho thay đổi reservation/check-in và rủi ro sau triển khai.** HD-01 là Human Decision do `tranc (Project Owner)` cung cấp ngày 2026-12-06 trong brief post-implementation review (§4). AS-06..AS-10 là đề xuất của Agent, chỉ có hiệu lực khi Human phê duyệt bản Spec này.

| ID | Loại | Điểm chưa chắc | Disposition | Ảnh hưởng |
| :--- | :--- | :--- | :--- | :--- |
| C-15 | Business logic | Reservation nhận hôm nay chuyển phòng `READY` → `RESERVED`, nhưng REQ-016 chỉ cho nhận phòng `READY`: không có đường check-in hợp lệ cho booking hôm nay | **Resolved bởi Human Decision HD-01**: cho phép nhận phòng từ `READY` hoặc từ `RESERVED` do chính booking giữ, khi đủ điều kiện ngày, phòng, block và overlap; không thêm Early Check-in | REQ-015, REQ-016, REQ-086, REQ-087, REQ-090, REQ-091 |
| C-16 | Business logic | Hủy booking chuyển phòng `RESERVED` về `READY` mà không kiểm tra booking bị hủy có thực sự đang giữ phòng | **Resolved bởi Human Decision HD-01**: chỉ giải phóng khi booking bị hủy là reservation đang giữ phòng; không bao giờ biến phòng chưa sẵn sàng hoặc bị block thành `READY`; không tăng `turnoverNo` | REQ-042, REQ-043, REQ-092 |
| C-17 | Business logic | Reservation có ngày nhận trước ngày nghiệp vụ hiện tại, và reservation trên phòng đang block hoặc `OUT_OF_SERVICE`, chưa được Spec quy định (mã nguồn hiện từ chối trường hợp block) | **Proposed assumption AS-06** — cần Human xác nhận | REQ-088, REQ-089 |
| C-18 | Edge case | Cập nhật từ HotelOps có thể ghi đè phòng `OCCUPIED` hoặc phòng `RESERVED` đang giữ cho booking | **Proposed assumption AS-07** — cần Human xác nhận | REQ-093, REQ-094 |
| C-19 | Edge case | Cập nhật cùng `turnoverNo` nhưng đến sai thứ tự (ví dụ `INSPECTION` cũ đến sau `READY`) ghi đè trạng thái mới hơn | **Proposed assumption AS-08** — cần Human xác nhận | REQ-095 |
| C-20 | Business logic | Brief §8 yêu cầu "Integrated Mode không cho phép reset", trong khi REQ-085 và AC-038 v1.0.2 mô tả reset trong Integrated Mode | **Proposed assumption AS-09** theo brief §8 — cần Human xác nhận vì đảo ngược AC-038 đã duyệt | REQ-085, REQ-097 |
| C-21 | Constraint kỹ thuật | Xung đột ghi đồng thời trên SQL Server (deadlock, serialization) đang trả `500 INTERNAL_ERROR` | **Proposed assumption AS-10** — cần Human xác nhận | NFR-017 |
| C-22 | Edge case | `isBlocked` không được đồng bộ từ payload HotelOps; `schemaVersion` không được kiểm tra | **Resolved — làm rõ intent đã duyệt**: §5.1 và C-12 đã quy định `isBlocked` phản ánh effective block của HotelOps; §10.3 cố định `schemaVersion = "1.0"` | REQ-055, REQ-096 |

**Kết luận Clarification-First:** không còn material question chưa disposition. AS-01..AS-05 đã được Human chấp nhận tại v1.0.2. AS-06..AS-10 cần Human xác nhận khi review v1.0.3.

**Bổ sung v2.0.0 — trạng thái phòng, MAINTENANCE và Room Move bốn nhánh.** Nguồn là brief "UPDATE ROOM STATUS, ROOM MOVE BUSINESS LOGIC & FINAL MINIMAL FIX" của `tranc (Project Owner)` ngày 2026-12-06. HD-02 là bốn câu trả lời Clarification-First của Human trong cùng phiên. AS-11 là đề xuất của Agent, đã được Human chấp nhận tại HD-03.1.

| ID | Loại | Điểm chưa chắc | Disposition | Ảnh hưởng |
| :--- | :--- | :--- | :--- | :--- |
| C-23 | Business logic | `AVAILABLE` có trong `rooms.operational_status` của HotelOps nhưng ở Simulator không có đường vào/ra hợp lệ (I-01, I-02) | **Resolved bởi brief**: Simulator bỏ `AVAILABLE`; đúng tám trạng thái §5.1. Inbound `AVAILABLE` tiếp tục bị từ chối `VALIDATION_ERROR`, không ánh xạ sang `READY` | §5.1, REQ-116 |
| C-24 | Business logic | Dữ liệu đang lưu `AVAILABLE` | **Resolved bởi brief**: chuyển sang `DIRTY` (GBR-039), không bao giờ tự chuyển `READY`; phòng mới mặc định `DIRTY`; migration có backup, không drop/recreate database | §5.4, REQ-116 |
| C-25 | Business logic | `MAINTENANCE` không có trong `rooms.operational_status` của HotelOps (HotelOps mô hình bảo trì bằng room issue + block) | **Resolved bởi brief**: `MAINTENANCE` là trạng thái vận hành của Simulator, độc lập với `isBlocked`; inbound nhận `MAINTENANCE` là mở rộng Integration Contract PROPOSED (H-07) | §5.1, REQ-107, REQ-114, REQ-115 |
| C-26 | Business logic | Room Move `UNUSED_CONFIRMED` đưa phòng nguồn về `READY` xung đột GBR-043/GBR-183 ở Integrated Mode | **Resolved bởi HD-02 (Q1)**: theo chế độ — `STANDALONE` → `READY`; `INTEGRATED` → `INSPECTION`, payload `sourceRoomCondition = UNUSED_CONFIRMED`, chỉ thành `READY` khi nhận inbound `READY` hợp lệ | REQ-103, REQ-104 |
| C-27 | Edge case | I-12: hủy reservation đang giữ phòng bị block làm phòng kẹt `RESERVED` với liên kết tới booking `CANCELLED` | **Resolved bởi HD-02 (Q2)**: luôn xóa liên kết giữ phòng, phòng về `READY`, giữ `isBlocked = true` nên vẫn không nhận khách; không đổi `turnoverNo` | REQ-042 |
| C-28 | Constraint kỹ thuật | Request chuyển phòng thiếu `sourceRoomCondition` | **Resolved bởi HD-02 (Q3)**: bắt buộc; thiếu hoặc sai giá trị → `400 VALIDATION_ERROR` | REQ-100 |
| C-29 | Constraint kỹ thuật | Payload `ROOM_MOVE` đổi shape | **Resolved bởi HD-02 (Q4)**: outbound `schemaVersion = "1.1"`; inbound nhận `"1.0"` và `"1.1"`, cả hai đều nhận `MAINTENANCE` | REQ-096, REQ-105, §10 |
| C-30 | Edge case | Phòng `RESERVED` hoặc `OCCUPIED` chuyển `MAINTENANCE` | **Resolved bởi brief**: `RESERVED` → nhả giữ phòng, booking vẫn `RESERVED`, không hủy booking; `OCCUPIED` được bảo vệ (mô phỏng từ chối, inbound `ROOM_STATE_CONFLICT`) | REQ-094, REQ-109, REQ-114 |
| C-31 | Edge case | Mã lỗi khi thao tác trên phòng `MAINTENANCE` | **Approved assumption AS-11 (HD-03.1)** — reservation → `ROOM_BLOCKED` (cùng nhóm `OUT_OF_SERVICE`, REQ-089); nhận phòng, walk-in, phòng đích chuyển phòng → `ROOM_NOT_READY` (cùng nhóm `OUT_OF_SERVICE`, REQ-016/REQ-033) | REQ-016, REQ-033, REQ-089 |
| C-32 | Edge case | Phòng nguồn `UNUSED_CONFIRMED` ở Standalone nhưng đang bị block | **Resolved — suy ra từ REQ-059/REQ-110**: không bao giờ `READY` khi bị block; phòng nguồn chuyển `INSPECTION` | REQ-103 |

**Human Decision HD-03** (`tranc (Project Owner)`, 2026-12-06, phản hồi review sơ bộ v2.0.0):

| # | Quyết định | Áp dụng tại |
| :--- | :--- | :--- |
| HD-03.1 | AS-11 APPROVED: dùng lại `ROOM_BLOCKED`/`ROOM_NOT_READY`, không thêm mã lỗi; `message` phải nêu rõ phòng đang bảo trì | REQ-016, REQ-022, REQ-033, REQ-089, §6.3 |
| HD-03.2 | Migration §5.4 APPROVED WITH CONDITIONS: tách seed khỏi migration dữ liệu đang dùng (không ghi đè phòng `203` đang có); kiểm thử migration và restore trên database test cô lập trước khi áp dụng lên `BookingSimulatorDB`; lưu SPEC v1.0.3 trong repository | §5.4 |
| HD-03.3 | Simulation §5.5 APPROVED WITH CONDITIONS: giữ chuyển trạng thái hiện có còn phù hợp; `MAINTENANCE` → `READY` cần xác nhận hoàn tất xử lý sự cố và readiness; không thêm luồng mới cho `OUT_OF_SERVICE` | §5.5, REQ-115 |
| HD-03.4 | I-12: nhả liên kết giữ phòng kể cả khi bị block; giữ `isBlocked`, `turnoverNo`; chỉ về `READY` khi phòng vẫn ở trạng thái giữ phòng hợp lệ; Cancellation không ghi đè `MAINTENANCE`, `DIRTY` hay trạng thái chưa sẵn sàng khác | REQ-042, REQ-092 |
| HD-03.5 | `ROOM_MOVE`: lịch sử nội bộ phản ánh đúng trạng thái thực tế; không gửi dữ liệu mô phỏng sang HotelOps thật; không gửi `READY` như trạng thái HotelOps đã xác nhận | REQ-103..REQ-105, §10.2 |

**Kết luận Clarification-First v2.0.0:** không còn material question chưa disposition. AS-11 đã được Human chấp nhận tại HD-03.1.

**Bổ sung v3.0.0 — Booking Information Enhancement (Reservation và Walk-in).** Nguồn là brief "BOOKING INFORMATION ENHANCEMENT — HOÀN THIỆN RESERVATION VÀ WALK-IN" của `tranc (Project Owner)` ngày 2026-12-06. HD-04 là các quyết định nghiệp vụ Human đã xác nhận trong brief; Agent không hỏi lại. AS-12..AS-18 là các giả định chi tiết do Agent đề xuất để lấp khoảng trống không ảnh hưởng quyết định đã chốt; chỉ có hiệu lực khi Human duyệt Spec này. Không có câu hỏi nào chặn việc viết Spec nên không mở vòng hỏi riêng.

| ID | Loại | Điểm chưa chắc | Disposition | Ảnh hưởng |
| :--- | :--- | :--- | :--- | :--- |
| C-33 | Business logic | REQ-014 và §1.3 v2.0.0 cấm giá, tiền cọc, kênh bán; brief yêu cầu tài chính mô phỏng và kênh đặt phòng | **Resolved bởi HD-04.1**: đảo ngược có chủ ý ở mức mô phỏng. Vẫn không có thanh toán, hóa đơn, hoàn tiền, thuế, voucher, CRM. Breaking change nên bump major | REQ-014, §1.3, REQ-125, REQ-127 |
| C-34 | Business logic | `BookingSource` (`RESERVATION`/`WALK_IN`) và "Nguồn đặt phòng" của brief dễ nhầm | **Resolved bởi HD-04.2**: "Nguồn đặt phòng" là thuộc tính kênh riêng (`bookingChannel`); không thay `source`. Mã OTA chỉ cho Booking.com/Agoda | REQ-119, REQ-120 |
| C-35 | Business logic | Số khách chỉ có `guestCount` | **Resolved bởi HD-04.3**: thêm `adultCount` ≥ 1 và `childCount` ≥ 0; `guestCount` luôn bằng tổng; không có chính sách giường phụ | REQ-121, REQ-122 |
| C-36 | Business logic | Giá phòng | **Resolved bởi HD-04.4**: cấu hình backend theo loại phòng (`STD` 500.000, `SUP` 750.000, `DLX` 1.000.000 VND/đêm); lưu đơn giá áp dụng vào booking; Room Move không tính lại giá; booking cũ không áp giá | REQ-125, REQ-135, REQ-136 |
| C-37 | Business logic | Giấy tờ khi nhận phòng | **Resolved bởi HD-04.5**: CCCD/hộ chiếu bắt buộc trước khi hoàn tất nhận phòng ở mọi đường nhận phòng; bổ sung ngay trong luồng, lưu cùng transaction; không đổi điều kiện readiness | REQ-130..REQ-132 |
| C-38 | Business logic | Dữ liệu cũ | **Resolved bởi HD-04.6**: không tạo dữ liệu giả; `adultCount = guestCount`, `childCount = 0`; giao diện "Chưa có thông tin" | REQ-136 |
| C-39 | Constraint kỹ thuật | Độ dài và định dạng cụ thể của từng trường | **Approved assumption AS-12 (HD-05)** — xem REQ-117, REQ-118 | REQ-117, REQ-118 |
| C-40 | Constraint kỹ thuật | Thời điểm nhận phòng thực tế | **Approved assumption AS-13 (HD-05)** — thêm `actualCheckInAt` (đã có ở §5.2 logic nhưng chưa lưu riêng; mã hiện dùng `updatedAt`); booking cũ để trống, giao diện fallback | REQ-129, §5.7 |
| C-41 | Edge case | Mã lỗi khi thiếu giấy tờ và khi loại phòng chưa có đơn giá | **Approved assumption AS-14 (HD-05)** — thêm `GUEST_ID_REQUIRED` (400) và `ROOM_RATE_NOT_CONFIGURED` (422) vào §6.2 | §6.2 |
| C-42 | Edge case | Request chỉ gửi `guestCount` như client cũ | **Approved assumption AS-15 (HD-05)** — breaking có chủ ý: `adultCount` bắt buộc; `guestCount` nếu gửi phải bằng tổng, nếu không `VALIDATION_ERROR`; frontend cập nhật cùng phiên bản | REQ-122, RR-09 |
| C-43 | Edge case | Mã OTA gửi kèm kênh không phải OTA | **Approved assumption AS-16 (HD-05)** — backend từ chối `VALIDATION_ERROR` (giao diện đã xóa mã khi đổi kênh) | REQ-120 |
| C-44 | Edge case | Walk-in có ngày trả và giờ trả | **Approved assumption AS-17 (HD-05)** — walk-in nhập ngày trả (mặc định ngày mai) và giờ trả dự kiến (mặc định 12:00); không có giờ đến dự kiến | REQ-129 |
| C-45 | Business logic | `GuestCount` trong payload gửi HotelOps | **Resolved — làm rõ**: payload §10.2 hiện không có field khách; `guestCount` chỉ lưu ở Simulator và dùng cho sức chứa. Không thêm field mới nào | REQ-137 |

**Human Decision HD-04** (`tranc (Project Owner)`, 2026-12-06, brief Booking Information Enhancement):

| # | Quyết định | Áp dụng tại |
| :--- | :--- | :--- |
| HD-04.1 | Mô phỏng tài chính mức tối thiểu; không thanh toán, hóa đơn, hoàn tiền, thuế, voucher | §1.3, REQ-014, REQ-125..REQ-128 |
| HD-04.2 | "Nguồn đặt phòng" là select sáu giá trị; mã OTA chỉ hiện cho Booking.com và Agoda | REQ-119, REQ-120 |
| HD-04.3 | `guestCount = adultCount + childCount`; không vượt sức chứa; không có giường phụ | REQ-121, REQ-122 |
| HD-04.4 | Đơn giá theo loại phòng từ cấu hình backend, lưu vào booking, không tính lại khi chuyển phòng | REQ-125, REQ-135 |
| HD-04.5 | Mọi đường nhận phòng yêu cầu giấy tờ; bổ sung trong luồng nhận phòng | REQ-130..REQ-132 |
| HD-04.6 | Booking cũ không bị gán dữ liệu giả | REQ-136 |
| HD-04.7 | Migration cộng thêm trên bảng `Bookings`, không bảng mới; dừng ở Human Migration Gate trước khi áp lên `BookingSimulatorDB`; sao lưu COPY_ONLY + CHECKSUM, `RESTORE VERIFYONLY` sau duyệt | REQ-143, §5.7 |
| HD-04.8 | Schema `1.1` và các `eventType` hiện có giữ nguyên; không gửi CCCD, điện thoại, email, tiền cọc, đơn giá, tổng tiền | REQ-137 |

**Human Decision HD-05** (`tranc (Project Owner)`, 2026-12-06T10:25+07:00): xác nhận toàn bộ AS-12..AS-18 và cho phép ghi nhận SPEC v3.0.0 `APPROVED` nếu lint đạt và không có mâu thuẫn nghiệp vụ.

**Human Decision HD-06** (`tranc (Project Owner)`, 2026-12-06, ghi chú khi duyệt PLAN v3.0.0): booking cũ thiếu số điện thoại hoặc giấy tờ phải có cách bổ sung trước khi nhận phòng; không yêu cầu nhập lại giấy tờ nếu booking đã có giấy tờ hợp lệ. Vá patch `3.0.1` cho REQ-131, REQ-132, REQ-136 và AC-084, AC-082; không thêm REQ/AC mới, không đổi hành vi nào khác.

| AS | Nội dung được xác nhận |
| :--- | :--- |
| AS-12 | Giới hạn độ dài và định dạng các trường; hỗ trợ khách quốc tế; không ép CCCD/hộ chiếu thành 12 chữ số |
| AS-13 | Thêm `actualCheckInAt`; backend tự ghi khi Check-in hoặc Walk-in thành công, cùng transaction; booking lịch sử để `null`, không tạo timestamp giả |
| AS-14 | Mã lỗi `GUEST_ID_REQUIRED` và `ROOM_RATE_NOT_CONFIGURED` |
| AS-15 | Từ chối client chỉ gửi `guestCount`; backend tính `guestCount` từ `adultCount + childCount`; contract gửi HotelOps giữ nguyên |
| AS-16 | Từ chối mã OTA khi nguồn không phải OTA; frontend xóa mã OTA khi đổi nguồn |
| AS-17 | Walk-in nhập ngày trả (mặc định ngày mai theo `Asia/Ho_Chi_Minh`), giờ trả mặc định `12:00` |
| AS-18 | Che một phần số giấy tờ ở Booking Detail; dữ liệu gốc giữ nguyên trong database; response chi tiết không chứa số đầy đủ |

**Kết luận Clarification-First v3.0.0:** không còn material question chưa disposition. AS-12..AS-18 đã được Human chấp nhận tại HD-05.

---

## 1. Context & Goal

### 1.1 Tại sao feature tồn tại

HotelOps quản lý Housekeeping dựa trên vòng đời làm sạch theo `turnover_no` nhưng **không có bảng booking, khách hay lưu trú**, và **không có endpoint cho hệ thống ngoài gọi vào** (`CONTEXT.md` §11.1). Vì vậy module Housekeeping của HotelOps không có nguồn phát sinh nhu cầu làm sạch từ hoạt động lưu trú.

Booking Simulator là một website độc lập, có database riêng, tạo ra các sự kiện đặt phòng và trả phòng đủ để HotelOps khởi động và chạy chu trình **làm sạch → nghiệm thu → sẵn sàng**. Simulator chứng minh vòng đời khép kín:

```text
Đặt phòng → Nhận phòng → Trả phòng → Phòng bẩn
    → HotelOps Housekeeping → Inspection Passed
    → HotelOps trả READY → Simulator cập nhật phòng → nhận khách tiếp theo
```

### 1.2 Goal

| # | Goal đo được |
| :--- | :--- |
| G-01 | Chạy được toàn bộ vòng đời trên cho ít nhất một phòng mà không cần HotelOps khởi động |
| G-02 | Sinh đúng dữ liệu trao đổi tối thiểu cho Check-out và Room Move — hai nguồn phát sinh nhu cầu làm sạch |
| G-03 | Nhận được trạng thái phòng từ HotelOps và chỉ cho nhận khách khi phòng ở `READY` |
| G-04 | Không tạo sự kiện trùng và không tăng `turnover_no` hai lần cho cùng một hành động |
| G-05 | Phân biệt rõ dữ liệu mô phỏng với dữ liệu tích hợp thật trong mọi màn hình và bản ghi |

### 1.3 Non-goals ở mức feature

Không phải hệ thống bán phòng. Từ v3.0.0 Simulator lưu thông tin khách, kênh đặt phòng, đơn giá mô phỏng, tổng dự kiến và tiền cọc mô phỏng trên booking (REQ-117..REQ-128) chỉ để thử luồng tích hợp; không có thanh toán, hóa đơn, hoàn tiền, thuế, voucher, doanh thu, CRM, loyalty, POS, kế toán, nhân sự, quản lý vật tư, báo cáo sâu, ứng dụng di động native hay dự báo AI. Không tự động hóa nghiệp vụ Housekeeping của HotelOps.

---

## 2. Actors & Roles

| Actor | Loại | Quyền trong Simulator | Ghi chú |
| :--- | :--- | :--- | :--- |
| `Operator` | Người dùng cục bộ | Toàn bộ thao tác nghiệp vụ: đặt phòng, nhận phòng, walk-in, trả phòng, chuyển phòng, hủy, xem dữ liệu trao đổi tích hợp, cấu hình chế độ, reset dữ liệu mô phỏng | Một vai trò duy nhất trong MVP (AS-03). Không có đăng nhập, không phân quyền nội bộ |
| `HotelOps Integration` | Hệ thống ngoài | Gọi endpoint nhận trạng thái phòng của Simulator | Xác thực bằng API key (REQ-063). Đây là caller duy nhất được phép gọi endpoint tích hợp |
| `Simulator Core` | Hệ thống | Áp dụng business rule, ghi dữ liệu, sinh sự kiện, gọi HotelOps khi ở Integrated Mode | Không có background worker; mọi xử lý diễn ra trong request hiện tại |

### 2.1 SEC-02 disposition

- **Identity**: `Operator` không có danh tính kỹ thuật trong MVP vì Simulator là công cụ cục bộ một người dùng. Đây là assumption AS-03, không phải quyết định thiết kế cuối cùng.
- **Authorization ownership**: việc phân quyền nhiều người dùng thuộc phạm vi ngoài MVP. Khi triển khai ngoài máy cục bộ, phải bổ sung xác thực trước khi mở truy cập mạng.
- **Unauthorized behavior**: endpoint tích hợp từ chối request thiếu hoặc sai API key bằng `401 UNAUTHORIZED`, không tiết lộ chi tiết cấu hình.

---

## 3. Functional Requirements

Mỗi requirement dùng đúng một mẫu EARS. Mỗi happy path `WHEN` có ít nhất một `IF ... THEN` tương ứng trong cùng nhóm.

### 3.1 FR-01 — Room Master và Room Board

**REQ-001** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị danh sách phòng với mã phòng, chi nhánh, tầng, loại phòng, sức chứa, trạng thái phòng và thời điểm cập nhật trạng thái gần nhất.

**REQ-002** — *Event-driven*

> **WHEN** người vận hành nhập mã phòng vào ô tìm kiếm, **the Booking Simulator SHALL** lọc danh sách theo khớp một phần mã phòng, không phân biệt chữ hoa chữ thường.

**REQ-003** — *Event-driven*

> **WHEN** người vận hành chọn bộ lọc chi nhánh, tầng, loại phòng hoặc trạng thái, **the Booking Simulator SHALL** hiển thị tập phòng thỏa tất cả bộ lọc đang chọn.

**REQ-004** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị trên mỗi phòng booking hiện tại hoặc booking sắp tới gần nhất, ngày đến và ngày đi dự kiến, cùng nguồn của trạng thái gần nhất (`SIMULATOR` hoặc `HOTELOPS`).

**REQ-005** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ hiển thị hành động nhanh đặt phòng, nhận phòng, trả phòng, chuyển phòng và hủy khi hành động đó hợp lệ với trạng thái hiện tại của phòng và của booking.

**REQ-006** — *Unwanted*

> **IF** không có phòng nào khớp bộ lọc hoặc mã tìm kiếm, **THEN the Booking Simulator SHALL** hiển thị trạng thái rỗng kèm mô tả điều kiện đang lọc và không trả lỗi.

**REQ-007** — *Ubiquitous*

> **The Booking Simulator SHALL** phân biệt ba khái niệm độc lập trên giao diện: trạng thái booking, trạng thái vận hành của phòng và trạng thái sẵn sàng đón khách.

**REQ-098** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị trên Room Board nhãn, màu, bộ lọc và số đếm cho đúng tám trạng thái phòng của §5.1, trong đó `MAINTENANCE` có nhãn "Đang bảo trì", và hiển thị tách biệt số "phòng trống" (không ở `OCCUPIED` hoặc `RESERVED`) với số "sẵn sàng đón khách" (`READY`, không bị block, không giữ cho booking nào).

**REQ-113** — *Ubiquitous*

> **The Booking Simulator SHALL** tính ngày nghiệp vụ trên giao diện (ngày mặc định, ngày tối thiểu, điều kiện hiện nút nhận phòng) theo múi giờ `Asia/Ho_Chi_Minh`, không theo múi giờ của trình duyệt. *(I-25)*

### 3.2 FR-02 — Reservation

**REQ-008** — *Event-driven*

> **WHEN** người vận hành gửi một reservation có chi nhánh, loại phòng, mã phòng, tên khách, số điện thoại, số người lớn, số trẻ em, ngày nhận dự kiến và ngày trả dự kiến hợp lệ theo REQ-117..REQ-128, **the Booking Simulator SHALL** tạo booking ở trạng thái `RESERVED`, lưu toàn bộ thông tin đã gửi cùng đơn giá áp dụng và tổng dự kiến do backend tính, sinh mã booking duy nhất và trả về mã đó trong kết quả. *(v3.0.0)*

**REQ-009** — *Unwanted*

> **IF** ngày trả dự kiến không sau ngày nhận dự kiến, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `INVALID_DATE_RANGE` và không tạo booking.

**REQ-010** — *Unwanted*

> **IF** khoảng thời gian của reservation giao với khoảng thời gian của một booking đang `RESERVED` hoặc `IN_HOUSE` trên cùng phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_OVERLAP` và không tạo booking.

**REQ-011** — *Unwanted*

> **IF** số khách lớn hơn sức chứa của phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_COUNT_EXCEEDS_CAPACITY` và không tạo booking.

**REQ-012** — *Unwanted*

> **IF** số người lớn nhỏ hơn 1, số trẻ em nhỏ hơn 0, hoặc một trong hai không phải số nguyên, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking. *(v3.0.0 mở rộng; xem REQ-122)*

**REQ-013** — *Event-driven*

> **WHEN** reservation được tạo có ngày nhận dự kiến sau ngày nghiệp vụ hiện tại theo múi giờ `Asia/Ho_Chi_Minh`, **the Booking Simulator SHALL** giữ nguyên trạng thái phòng và liên kết giữ phòng hiện tại, và chỉ đánh dấu booking là sắp tới.

**REQ-014** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu trên booking đơn giá mô phỏng, tổng dự kiến, tiền cọc mô phỏng và kênh đặt phòng theo REQ-119, REQ-125..REQ-128, và không lưu hình thức thanh toán, giao dịch thanh toán, hóa đơn, thuế hoặc hoàn tiền. *(v3.0.0 đảo ngược REQ-014 của v2.0.0 theo HD-04.1)*

**REQ-086** — *Event-driven*

> **WHEN** reservation được tạo có ngày nhận dự kiến bằng ngày nghiệp vụ hiện tại và phòng đang `READY`, không bị block và không giữ cho booking nào khác, **the Booking Simulator SHALL** chuyển phòng sang `RESERVED` và ghi booking đó là reservation đang giữ phòng.

**REQ-087** — *Unwanted*

> **IF** reservation có ngày nhận dự kiến bằng ngày nghiệp vụ hiện tại nhưng phòng không ở `READY` hoặc đang giữ cho booking khác, **THEN the Booking Simulator SHALL** vẫn tạo booking `RESERVED` khi các điều kiện REQ-009..REQ-012 và REQ-088..REQ-089 đạt, giữ nguyên trạng thái phòng và không ghi booking đó là reservation đang giữ phòng.

**REQ-088** — *Unwanted*

> **IF** ngày nhận dự kiến trước ngày nghiệp vụ hiện tại, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `INVALID_DATE_RANGE` và không tạo booking. *(AS-06)*

**REQ-089** — *Unwanted*

> **IF** phòng đang bị block hoặc ở trạng thái `OUT_OF_SERVICE` hoặc `MAINTENANCE` tại thời điểm tạo reservation, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_BLOCKED` và không tạo booking. *(AS-06; v2.0.0 thêm `MAINTENANCE` theo AS-11)*

**REQ-099** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ đưa vào danh sách chọn phòng của form reservation các phòng không bị block và đang ở `READY`, `RESERVED`, `OCCUPIED`, `DIRTY`, `CLEANING` hoặc `INSPECTION`, thuộc chi nhánh và loại phòng đã chọn, đủ sức chứa và không giao khoảng lưu trú đã chọn theo REQ-133; các phòng này vẫn phải qua REQ-009..REQ-012, REQ-088 và REQ-089 khi gửi. *(I-24; v3.0.0)*

### 3.3 FR-03 — Check-in

**REQ-015** — *Event-driven*

> **WHEN** người vận hành nhận phòng cho một booking `RESERVED` trên chính phòng của booking đó và mọi điều kiện REQ-016, REQ-017, REQ-090, REQ-091, REQ-131, REQ-132 đều đạt, **the Booking Simulator SHALL** chuyển booking sang `IN_HOUSE`, chuyển trạng thái phòng sang `OCCUPIED`, ghi booking đó là booking đang ở phòng và ghi thời điểm nhận phòng thực tế (`actualCheckInAt`).

**REQ-016** — *Unwanted*

> **IF** tại thời điểm nhận phòng, phòng không ở `READY` và cũng không ở `RESERVED` do chính booking đó giữ — gồm `DIRTY`, `CLEANING`, `INSPECTION`, `MAINTENANCE`, `OUT_OF_SERVICE`, `OCCUPIED` hoặc `RESERVED` đang giữ cho booking khác — **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_NOT_READY` và giữ nguyên booking cùng trạng thái phòng.

**REQ-017** — *Unwanted*

> **IF** phòng đang bị block, **THEN the Booking Simulator SHALL** từ chối nhận phòng với mã lỗi `ROOM_BLOCKED` và giữ nguyên trạng thái phòng.

**REQ-018** — *Unwanted*

> **IF** booking không ở trạng thái `RESERVED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_STATUS_INVALID` và không thay đổi dữ liệu.

**REQ-019** — *Event-driven*

> **WHEN** nhận phòng thành công, **the Booking Simulator SHALL** tạo đúng một bản ghi trao đổi theo hướng gửi đi cho sự kiện `CHECK_IN`.

**REQ-020** — *Unwanted*

> **IF** yêu cầu nhận phòng được gửi lặp lại cho booking đã ở trạng thái `IN_HOUSE`, **THEN the Booking Simulator SHALL** trả kết quả idempotent, không tạo sự kiện mới và không đổi thời điểm nhận phòng thực tế.

**REQ-090** — *Unwanted*

> **IF** ngày nghiệp vụ hiện tại theo `Asia/Ho_Chi_Minh` trước ngày nhận dự kiến, hoặc không trước ngày trả dự kiến của booking, **THEN the Booking Simulator SHALL** từ chối nhận phòng với mã lỗi `CHECK_IN_DATE_INVALID` và không thay đổi dữ liệu. Simulator không cung cấp chức năng Early Check-in.

**REQ-091** — *Unwanted*

> **IF** một booking khác ở trạng thái `RESERVED` hoặc `IN_HOUSE` trên cùng phòng giao khoảng thời gian của booking đang nhận phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_OVERLAP` và không thay đổi dữ liệu.

### 3.4 FR-04 — Walk-in

**REQ-021** — *Event-driven*

> **WHEN** người vận hành gửi walk-in với chi nhánh, loại phòng, mã phòng, tên khách, số điện thoại, giấy tờ tùy thân, số người lớn, số trẻ em và ngày trả dự kiến hợp lệ theo REQ-129, **the Booking Simulator SHALL** tạo booking và thực hiện nhận phòng trong cùng một transaction. *(v3.0.0)*

**REQ-022** — *Unwanted*

> **IF** bất kỳ điều kiện nhận phòng nào không đạt — phòng không ở `READY` (kể cả `MAINTENANCE` và `RESERVED` đang giữ cho booking khác), phòng bị block, ngày trả không sau ngày nghiệp vụ hiện tại, số khách vượt sức chứa hoặc khoảng lưu trú giao với booking `RESERVED`/`IN_HOUSE` khác — **THEN the Booking Simulator SHALL** không tạo booking, không tạo sự kiện và trả mã lỗi tương ứng của điều kiện không đạt.

**REQ-023** — *Ubiquitous*

> **The Booking Simulator SHALL** ghi nguồn tạo booking là `WALK_IN` và đánh dấu trên giao diện rằng walk-in là tiện ích của Simulator, không phải business rule đã xác minh từ Report.

### 3.5 FR-05 — Check-out

**REQ-024** — *Event-driven*

> **WHEN** người vận hành trả phòng cho một booking `IN_HOUSE`, **the Booking Simulator SHALL** chuyển booking sang `CHECKED_OUT` và ghi thời điểm trả phòng thực tế.

**REQ-025** — *Event-driven*

> **WHEN** trả phòng thành công, **the Booking Simulator SHALL** chuyển trạng thái phòng sang `DIRTY`.

**REQ-026** — *Event-driven*

> **WHEN** trả phòng thành công, **the Booking Simulator SHALL** tăng `turnover_no` của phòng đúng một lần.

**REQ-027** — *Event-driven*

> **WHEN** trả phòng thành công, **the Booking Simulator SHALL** tạo đúng một bản ghi trao đổi theo hướng gửi đi cho sự kiện `CHECK_OUT`, chứa `turnoverNo` sau khi tăng.

**REQ-028** — *Unwanted*

> **IF** booking không ở trạng thái `IN_HOUSE`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_STATUS_INVALID` và không thay đổi dữ liệu.

**REQ-029** — *Unwanted*

> **IF** yêu cầu trả phòng được gửi lặp lại cho booking đã `CHECKED_OUT`, **THEN the Booking Simulator SHALL** trả kết quả idempotent, không tạo sự kiện mới và không tăng `turnover_no`.

**REQ-030** — *Ubiquitous*

> **The Booking Simulator SHALL** xử lý trả phòng sớm bằng đúng luồng trả phòng, không có nhánh nghiệp vụ riêng.

### 3.6 FR-06 — Room Move

**REQ-031** — *Event-driven*

> **WHEN** người vận hành chuyển một booking `IN_HOUSE` sang phòng đích đủ điều kiện với một `sourceRoomCondition` hợp lệ (§5.1), **the Booking Simulator SHALL** cập nhật booking sang phòng đích và giữ booking ở trạng thái `IN_HOUSE`.

**REQ-032** — *Unwanted*

> **IF** sức chứa của phòng đích nhỏ hơn số khách của booking, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_COUNT_EXCEEDS_CAPACITY` và giữ nguyên phòng hiện tại.

**REQ-033** — *Unwanted*

> **IF** phòng đích không ở trạng thái `READY` (kể cả `MAINTENANCE`, `OUT_OF_SERVICE`, `RESERVED`) hoặc đang bị block, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_NOT_READY` hoặc `ROOM_BLOCKED` và giữ nguyên phòng hiện tại.

**REQ-034** — *Unwanted*

> **IF** phòng đích có booking `RESERVED` hoặc `IN_HOUSE` giao với thời gian lưu trú của booking đang chuyển, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_OVERLAP` và giữ nguyên phòng hiện tại.

**REQ-035** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** chuyển phòng nguồn sang trạng thái tương ứng `sourceRoomCondition` theo bảng §5.1 (`INSPECTION_REQUIRED` → `INSPECTION`, `USED` → `DIRTY`, `MAINTENANCE_REQUIRED` → `MAINTENANCE`, `UNUSED_CONFIRMED` → REQ-103/REQ-104), tăng `turnover_no` của phòng nguồn đúng một lần và không tăng `turnover_no` của phòng đích.

**REQ-036** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** chuyển phòng đích sang `OCCUPIED`.

**REQ-037** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** tạo đúng một bản ghi trao đổi theo hướng gửi đi cho sự kiện `ROOM_MOVE` chứa mã phòng nguồn và mã phòng đích, để HotelOps nhận biết phòng nguồn cần được xử lý.

**REQ-038** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** ghi một bản ghi lịch sử chuyển phòng gồm phòng nguồn, phòng đích, thời điểm, số turnover của phòng nguồn, `sourceRoomCondition`, trạng thái phòng nguồn sau chuyển và mô tả lý do nếu có.

**REQ-039** — *Unwanted*

> **IF** yêu cầu chuyển phòng được gửi lặp lại với cùng booking và cùng phòng đích trong khi booking đã ở phòng đích, **THEN the Booking Simulator SHALL** trả kết quả idempotent, không tăng `turnover_no` và không tạo sự kiện mới.

**REQ-100** — *Unwanted*

> **IF** yêu cầu chuyển phòng thiếu `sourceRoomCondition` hoặc giá trị không thuộc `UNUSED_CONFIRMED`, `INSPECTION_REQUIRED`, `USED`, `MAINTENANCE_REQUIRED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và HTTP status 400, không thay đổi dữ liệu. *(HD-02 Q3)*

**REQ-101** — *Unwanted*

> **IF** `sourceRoomCondition = UNUSED_CONFIRMED` mà yêu cầu không có xác nhận tường minh `unusedConfirmed = true`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không thay đổi dữ liệu.

**REQ-102** — *Unwanted*

> **IF** `sourceRoomCondition = MAINTENANCE_REQUIRED` mà mô tả lý do rỗng sau khi bỏ khoảng trắng, hoặc mô tả lý do dài hơn 500 ký tự với bất kỳ nhánh nào, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không thay đổi dữ liệu.

**REQ-103** — *State-driven*

> **WHILE** chế độ `STANDALONE` đang được chọn, **the Booking Simulator SHALL** chuyển phòng nguồn của nhánh `UNUSED_CONFIRMED` sang `READY` khi phòng nguồn không bị block, và sang `INSPECTION` khi phòng nguồn đang bị block. *(HD-02 Q1)*

**REQ-104** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** chuyển phòng nguồn của nhánh `UNUSED_CONFIRMED` sang `INSPECTION`, không tự đặt `READY`, và chỉ đưa phòng đó về `READY` khi nhận inbound `READY` hợp lệ theo REQ-059. *(HD-02 Q1)*

**REQ-105** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** ghi vào payload `ROOM_MOVE` field `sourceRoomCondition`, `roomStatus` bằng trạng thái phòng nguồn sau chuyển và `reason` bằng mô tả lý do (hoặc `null`), với `schemaVersion = "1.1"`. *(HD-02 Q4)*

**REQ-106** — *Ubiquitous*

> **The Booking Simulator SHALL** cung cấp trên form chuyển phòng bốn lựa chọn `sourceRoomCondition` với mặc định `INSPECTION_REQUIRED`, ô xác nhận bắt buộc cho `UNUSED_CONFIRMED`, ô mô tả bắt buộc cho `MAINTENANCE_REQUIRED`, phần xem trước trạng thái phòng nguồn và phòng đích sau chuyển theo chế độ hiện tại, và danh sách phòng đích chỉ gồm phòng `READY`, không bị block, đủ sức chứa, khác phòng hiện tại và không có booking `RESERVED`/`IN_HOUSE` giao thời gian đã biết. *(I-28)*

### 3.7 FR-07 — Cancellation

**REQ-040** — *Event-driven*

> **WHEN** người vận hành hủy một booking `RESERVED`, **the Booking Simulator SHALL** chuyển booking sang `CANCELLED` và ghi thời điểm hủy.

**REQ-041** — *Unwanted*

> **IF** booking không ở trạng thái `RESERVED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_STATUS_INVALID` và không thay đổi dữ liệu.

**REQ-042** — *Event-driven*

> **WHEN** booking bị hủy là reservation đang giữ phòng — phòng ở `RESERVED` và booking đang giữ phòng chính là booking bị hủy — **the Booking Simulator SHALL** xóa liên kết giữ phòng, chuyển phòng từ `RESERVED` về `READY` (trạng thái hợp lệ trước khi giữ theo REQ-086), giữ nguyên cờ block và `turnoverNo`; phòng bị block vẫn không sẵn sàng đón khách và nhận phòng trả `ROOM_BLOCKED` theo REQ-017. Cancellation không bao giờ ghi đè `MAINTENANCE`, `DIRTY` hay trạng thái chưa sẵn sàng khác: phòng đã rời `RESERVED` thì liên kết giữ phòng đã bị xóa theo REQ-094/REQ-111 và REQ-092 áp dụng. *(HD-02 Q2, HD-03.4 — I-12)*

**REQ-043** — *Ubiquitous*

> **The Booking Simulator SHALL** giải phóng khoảng thời gian đã đặt khi hủy, không chuyển phòng sang `DIRTY` và không tăng `turnoverNo` cho cancellation.

**REQ-092** — *Unwanted*

> **IF** booking bị hủy không phải reservation đang giữ phòng, **THEN the Booking Simulator SHALL** giữ nguyên trạng thái phòng, cờ block và liên kết giữ phòng hiện có; phòng `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, phòng bị block hoặc phòng `RESERVED` đang giữ cho booking khác không được chuyển sang `READY`.

### 3.8 FR-08 — Booking Management

**REQ-044** — *Event-driven*

> **WHEN** người vận hành tìm kiếm hoặc lọc booking theo mã, tên khách, phòng hoặc trạng thái, **the Booking Simulator SHALL** trả danh sách booking thỏa điều kiện kèm trạng thái hiện tại.

**REQ-045** — *Event-driven*

> **WHEN** người vận hành mở chi tiết một booking, **the Booking Simulator SHALL** hiển thị dữ liệu booking theo nhóm (khách, nguồn đặt phòng, phòng và lưu trú, tài chính mô phỏng, ghi chú) và lịch sử nhận phòng, trả phòng, hủy và chuyển phòng theo thứ tự thời gian; trường chưa có dữ liệu hiển thị "Chưa có thông tin". *(v3.0.0; xem REQ-138)*

**REQ-046** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ cho phép thao tác hợp lệ với trạng thái hiện tại của booking và của phòng liên quan.

**REQ-047** — *Unwanted*

> **IF** mã booking không tồn tại, **THEN the Booking Simulator SHALL** trả mã lỗi `BOOKING_NOT_FOUND` với HTTP status 404 và không hiển thị dữ liệu rỗng như thể tìm thấy.

### 3.9 FR-09 — Cung cấp dữ liệu cho HotelOps

**REQ-048** — *Event-driven*

> **WHEN** một sự kiện nghiệp vụ Reservation, Check-in, Check-out, Room Move hoặc Cancellation hoàn tất, **the Booking Simulator SHALL** tạo một bản ghi trao đổi theo hướng gửi đi với `eventId` duy nhất.

**REQ-049** — *Ubiquitous*

> **The Booking Simulator SHALL** đưa vào payload gửi đi tối thiểu các field: `eventId`, `eventType`, `occurredAt`, `branchCode`, `bookingCode`, `roomCode`, `roomStatus`, `turnoverNo` và `schemaVersion`, và không đưa thêm field nào của REQ-117..REQ-128 (xem REQ-137).

**REQ-050** — *Event-driven*

> **WHEN** sự kiện là `ROOM_MOVE`, **the Booking Simulator SHALL** đưa thêm `sourceRoomCode` và `targetRoomCode` vào payload.

**REQ-051** — *Ubiquitous*

> **The Booking Simulator SHALL** ghi rõ trên từng bản ghi trao đổi field nào là dữ liệu đã xác minh từ Report, field nào do Simulator đề xuất và field nào thuộc Integration Contract mới.

**REQ-052** — *Unwanted*

> **IF** việc gửi dữ liệu thất bại, **THEN the Booking Simulator SHALL** đánh dấu bản ghi là `FAILED`, lưu nội dung lỗi và không bao giờ đánh dấu là gửi thành công.

**REQ-053** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** gửi `assignee_user_id`, vật tư dự trữ, cleaning task, cleaning type hay bất kỳ field nào chỉ được xác định trong quá trình tạo Cleaning Task tại HotelOps.

### 3.10 FR-10 — Nhận trạng thái phòng từ HotelOps

**REQ-054** — *Ubiquitous*

> **The Booking Simulator SHALL** công bố một endpoint nhận cập nhật trạng thái phòng cho `HotelOps Integration`, yêu cầu API key hợp lệ trên mọi request.

**REQ-055** — *Event-driven*

> **WHEN** nhận được cập nhật trạng thái phòng hợp lệ, **the Booking Simulator SHALL** cập nhật trạng thái phòng tương ứng, cờ block theo giá trị `blocked` của payload, nguồn trạng thái là `HOTELOPS` và thời điểm cập nhật.

**REQ-056** — *Unwanted*

> **IF** `eventId` đã được xử lý trước đó, **THEN the Booking Simulator SHALL** trả kết quả duplicate, không thay đổi trạng thái phòng và không ghi thêm bản ghi.

**REQ-057** — *Unwanted*

> **IF** `turnoverNo` trong request nhỏ hơn `turnover_no` đang lưu của phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `STALE_TURNOVER` và giữ nguyên trạng thái phòng.

**REQ-058** — *Unwanted*

> **IF** mã phòng trong request không tồn tại, **THEN the Booking Simulator SHALL** trả mã lỗi `ROOM_NOT_FOUND` với HTTP status 404 và không tạo phòng mới.

**REQ-059** — *Unwanted*

> **IF** request yêu cầu `READY` nhưng không đồng thời thỏa `cleaningCompleted = true`, `inspectionResult = PASSED`, `blocked = false` và `hasOpenIssue = false`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `READY_CONDITION_NOT_MET` và giữ nguyên trạng thái phòng.

**REQ-060** — *Event-driven*

> **WHEN** trạng thái `READY` được chấp nhận cho một phòng, **the Booking Simulator SHALL** cho phép phòng đó nhận khách mới nếu booking và thời gian thỏa điều kiện.

**REQ-061** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** tự đặt trạng thái `READY` cho phòng trong Integrated Mode chỉ vì dữ liệu Housekeeping đã hoàn tất.

**REQ-093** — *Unwanted*

> **IF** cập nhật trạng thái nhận về nhắm vào phòng đang `OCCUPIED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_STATE_CONFLICT`, giữ nguyên trạng thái phòng, booking đang ở phòng, `turnoverNo` và cờ block, và ghi bản ghi nhận về ở trạng thái `REJECTED`. *(AS-07)*

**REQ-094** — *Event-driven*

> **WHEN** cập nhật hợp lệ nhắm vào phòng `RESERVED` đang giữ cho một reservation, **the Booking Simulator SHALL** giữ nguyên `RESERVED` và liên kết giữ phòng nếu trạng thái nhận về là `READY`; với trạng thái nhận về khác `READY` hoặc `blocked = true`, **the Booking Simulator SHALL** áp dụng trạng thái và cờ block nhận về, xóa liên kết giữ phòng và giữ booking ở `RESERVED`. *(AS-07)*

**REQ-095** — *Unwanted*

> **IF** `occurredAt` của cập nhật nhận về sớm hơn `occurredAt` của cập nhật đã áp dụng gần nhất cho cùng phòng với cùng `turnoverNo`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `STALE_EVENT`, giữ nguyên trạng thái phòng và ghi bản ghi nhận về ở trạng thái `REJECTED`. *(AS-08)*

**REQ-096** — *Unwanted*

> **IF** payload nhận về có `schemaVersion` không thuộc `"1.0"` hoặc `"1.1"`, thiếu field bắt buộc, sai kiểu dữ liệu hoặc giá trị enum không thuộc danh sách §10.3 (kể cả giá trị dạng số), **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và HTTP status 400, không thay đổi dữ liệu.

**REQ-107** — *Event-driven*

> **WHEN** nhận cập nhật hợp lệ có `roomStatus = MAINTENANCE` cho phòng không ở `OCCUPIED`, **the Booking Simulator SHALL** chuyển phòng sang `MAINTENANCE`, áp dụng cờ block nhận về, không hủy booking nào và, nếu phòng đang giữ cho reservation, xóa liên kết giữ phòng theo REQ-094.

### 3.11 FR-11 — Trao đổi hai chiều

**REQ-062** — *Ubiquitous*

> **The Booking Simulator SHALL** trao đổi dữ liệu với HotelOps chỉ qua REST đồng bộ, không dùng message broker, background worker, WebSocket hay cơ chế đồng bộ phân tán.

**REQ-063** — *Ubiquitous*

> **The Booking Simulator SHALL** đọc API key và địa chỉ HotelOps từ cấu hình bên ngoài mã nguồn, không ghi giá trị bí mật vào log và không trả giá trị bí mật trong response.

**REQ-064** — *Event-driven*

> **WHEN** gửi một sự kiện sang HotelOps, **the Booking Simulator SHALL** chỉ đánh dấu `ACKNOWLEDGED` sau khi nhận response xác nhận hợp lệ từ HotelOps.

**REQ-065** — *Ubiquitous*

> **The Booking Simulator SHALL** cung cấp hành động gửi lại cho từng bản ghi gửi đi đang ở trạng thái `FAILED`, giữ nguyên `eventId` của lần gửi đầu.

**REQ-066** — *Unwanted*

> **IF** payload gửi đi hoặc nhận về không vượt qua validation, **THEN the Booking Simulator SHALL** từ chối xử lý, ghi mã lỗi và không thực hiện ghi một phần.

**REQ-067** — *Ubiquitous*

> **The Booking Simulator SHALL** ánh xạ phòng và chi nhánh giữa hai hệ thống bằng `roomCode` và `branchCode`, không dùng khóa nội bộ của hệ thống còn lại.

**REQ-068** — *Ubiquitous*

> **The Booking Simulator SHALL** xử lý mỗi `eventId` đúng một lần theo cả hai hướng.

### 3.12 FR-12 — Standalone Mode và Integrated Mode

**REQ-069** — *State-driven*

> **WHILE** chế độ `STANDALONE` đang được chọn, **the Booking Simulator SHALL** vận hành toàn bộ nghiệp vụ mà không thực hiện bất kỳ lời gọi ra HotelOps nào.

**REQ-070** — *State-driven*

> **WHILE** chế độ `STANDALONE` đang được chọn, **the Booking Simulator SHALL** cho phép mô phỏng trạng thái trả về của HotelOps theo đúng các chuyển trạng thái của bảng §5.5 và đánh dấu mọi bản ghi phát sinh là `SIMULATED`.

**REQ-071** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** gửi sự kiện đến địa chỉ REST đã cấu hình và nhận trạng thái phòng qua endpoint tích hợp.

**REQ-072** — *Unwanted*

> **IF** HotelOps không phản hồi hoặc trả lỗi trong Integrated Mode, **THEN the Booking Simulator SHALL** hiển thị lỗi kết nối rõ ràng, giữ trạng thái nghiệp vụ cục bộ và không hiển thị như thể trao đổi thành công.

**REQ-073** — *Unwanted*

> **IF** một phản hồi mô phỏng được gửi trong Integrated Mode, **THEN the Booking Simulator SHALL** từ chối áp dụng phản hồi đó vào trạng thái phòng thật.

**REQ-074** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị nhãn phân biệt rõ dữ liệu `SIMULATED` và dữ liệu `HOTELOPS`, và không dùng kết quả mô phỏng làm bằng chứng tích hợp thật.

**REQ-108** — *Unwanted*

> **IF** yêu cầu mô phỏng là chuyển trạng thái không có trong bảng §5.5, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và giữ nguyên trạng thái phòng.

**REQ-109** — *Unwanted*

> **IF** yêu cầu mô phỏng nhắm vào phòng `OCCUPIED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR`, giữ nguyên trạng thái phòng, booking đang ở và `turnoverNo`.

**REQ-110** — *Unwanted*

> **IF** yêu cầu mô phỏng `READY` cho phòng đang bị block, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `READY_CONDITION_NOT_MET` và giữ nguyên trạng thái phòng.

**REQ-111** — *Event-driven*

> **WHEN** mô phỏng `MAINTENANCE` cho phòng `RESERVED` đang giữ cho reservation, **the Booking Simulator SHALL** chuyển phòng sang `MAINTENANCE`, xóa liên kết giữ phòng, giữ booking ở `RESERVED` và giữ nguyên cờ block.

### 3.13 FR-13 — Màn hình dữ liệu tích hợp (Integration Data)

**REQ-075** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị danh sách bản ghi trao đổi gồm phòng, loại sự kiện, `turnoverNo`, thời điểm phát sinh, hướng trao đổi, trạng thái xử lý và nội dung lỗi.

**REQ-076** — *Event-driven*

> **WHEN** người vận hành mở một bản ghi, **the Booking Simulator SHALL** hiển thị JSON payload đầy đủ của bản ghi đó.

**REQ-077** — *Event-driven*

> **WHEN** người vận hành yêu cầu gửi lại một bản ghi `FAILED`, **the Booking Simulator SHALL** thực hiện một lần gửi mới với cùng `eventId` và cập nhật trạng thái xử lý theo kết quả.

**REQ-078** — *Unwanted*

> **IF** người vận hành yêu cầu gửi lại một bản ghi không ở trạng thái `FAILED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `DELIVERY_STATE_INVALID` và không gửi.

**REQ-079** — *Optional*

> **WHERE** chế độ `STANDALONE` được chọn, **the Booking Simulator SHALL** cho phép mô phỏng phản hồi trạng thái phòng ngay trên màn hình dữ liệu tích hợp.

**REQ-080** — *Ubiquitous*

> **The Booking Simulator SHALL** giới hạn màn hình này ở mức theo dõi dữ liệu trao đổi và không triển khai nghiệp vụ nội bộ Housekeeping của HotelOps.

### 3.14 FR-14 — Reset Simulation

**REQ-081** — *Event-driven*

> **WHEN** người vận hành xác nhận reset, **the Booking Simulator SHALL** xóa dữ liệu mô phỏng trong database của Simulator và nạp lại bộ dữ liệu mẫu.

**REQ-082** — *Ubiquitous*

> **The Booking Simulator SHALL** yêu cầu xác nhận tường minh trước khi reset và hiển thị phạm vi dữ liệu sẽ bị xóa.

**REQ-083** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ thao tác trên database `BookingSimulatorDB` và không gửi lệnh xóa, sửa hay tạo nào tới HotelOps.

**REQ-084** — *Unwanted*

> **IF** người vận hành không xác nhận reset, **THEN the Booking Simulator SHALL** hủy thao tác và giữ nguyên dữ liệu.

**REQ-085** — *Unwanted*

> **IF** một phòng có nguồn trạng thái `HOTELOPS` tại thời điểm reset, **THEN the Booking Simulator SHALL** giữ nguyên trạng thái, `turnoverNo` và cờ block của phòng đó sau reset cho tới khi HotelOps gửi cập nhật mới, chỉ gỡ liên kết booking, và không tạo trạng thái `READY` giả cho phòng.

**REQ-097** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** từ chối reset với mã lỗi `RESET_NOT_ALLOWED` và giữ nguyên dữ liệu. *(AS-09)*

**REQ-112** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** vô hiệu hóa hành động reset trên giao diện và hiển thị lý do không cho phép. *(I-26)*

### 3.14a Trạng thái MAINTENANCE và phòng mới

**REQ-114** — *Ubiquitous*

> **The Booking Simulator SHALL** coi `MAINTENANCE` là trạng thái vận hành độc lập với cờ `isBlocked`: vào hoặc ra `MAINTENANCE` không đổi `isBlocked`, không hủy booking và không chuyển phòng `OCCUPIED` sang `MAINTENANCE`.

**REQ-115** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ cho phòng `MAINTENANCE` chuyển sang `DIRTY`, `CLEANING`, `INSPECTION`, `READY` hoặc `OUT_OF_SERVICE`, và chỉ sang `READY` khi thỏa điều kiện sẵn sàng: inbound theo REQ-059; mô phỏng theo REQ-110 và yêu cầu mô phỏng phải xác nhận tường minh `maintenanceResolved = true` (đã hoàn tất xử lý sự cố và xác nhận readiness), nếu không trả `READY_CONDITION_NOT_MET` và giữ nguyên trạng thái. *(HD-03.3)*

**REQ-116** — *Ubiquitous*

> **The Booking Simulator SHALL** khởi tạo phòng mới và phòng mẫu với trạng thái mặc định `DIRTY` (trừ phòng mẫu được chủ ý đặt trạng thái khác trong §5.4), không dùng giá trị `AVAILABLE` và chuyển mọi dữ liệu `AVAILABLE` đang lưu sang `DIRTY`, không sang `READY`. *(GBR-039)*

### 3.14b FR-15 — Booking Information (v3.0.0)

**REQ-117** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu trên mỗi booking mới: tên khách (bắt buộc, sau trim 1..120 ký tự (khớp cột `GuestName` hiện có)); số điện thoại (bắt buộc, lưu dạng chuỗi giữ nguyên số 0 đầu, cho phép tiền tố quốc gia `+`, khoảng trắng, dấu `-`, `.`, `(`, `)`, tối đa 20 ký tự và 7..15 chữ số, không giới hạn số Việt Nam); email (tùy chọn, tối đa 254 ký tự, đúng định dạng email); số CCCD hoặc hộ chiếu (tùy chọn khi đặt phòng, lưu dạng chuỗi, 6..30 ký tự chữ và số, không ép 12 chữ số); ghi chú (tối đa 500 ký tự). *(AS-12)*

**REQ-118** — *Unwanted*

> **IF** một trường của REQ-117 không hợp lệ sau khi cắt khoảng trắng đầu cuối, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` nêu đúng tên trường, không tạo booking và không ghi giá trị trường vào thông báo lỗi ngoài tên trường và quy tắc vi phạm.

**REQ-119** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu "Nguồn đặt phòng" của reservation ở thuộc tính `bookingChannel` riêng biệt với `source` (`RESERVATION`/`WALK_IN`), nhận đúng một trong `WALK_UP_HOTLINE` (Khách lẻ/Hotline, mặc định), `BOOKING_COM`, `AGODA`, `COMPANY`, `ZALO_FACEBOOK`, `OTHER`; booking tạo bằng walk-in luôn có `bookingChannel = DIRECT_WALK_IN` (Khách đến trực tiếp) và không nhận giá trị khác. *(HD-04.2)*

**REQ-120** — *Unwanted*

> **IF** reservation gửi mã OTA khi `bookingChannel` không phải `BOOKING_COM` hoặc `AGODA`, hoặc mã OTA dài hơn 50 ký tự, hoặc walk-in gửi mã OTA, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking; mã OTA là tùy chọn khi kênh là `BOOKING_COM` hoặc `AGODA`. *(AS-16)*

**REQ-121** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu `adultCount` (số nguyên ≥ 1, mặc định 2 ở giao diện) và `childCount` (số nguyên ≥ 0, mặc định 0) và luôn đặt `guestCount = adultCount + childCount`; sức chứa phòng áp dụng cho `guestCount`, không có chính sách giường phụ.

**REQ-122** — *Unwanted*

> **IF** request gửi `guestCount` khác `adultCount + childCount`, hoặc `adultCount`/`childCount` ngoài miền của REQ-121, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR`; **IF** `adultCount + childCount` lớn hơn sức chứa phòng, **THEN** từ chối với `GUEST_COUNT_EXCEEDS_CAPACITY`; cả hai trường hợp không tạo booking. *(AS-15)*

**REQ-123** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu giờ đến dự kiến `expectedArrivalTime` (mặc định `14:00`, chỉ reservation) và giờ trả dự kiến `expectedDepartureTime` (mặc định `12:00`) dạng `HH:mm` 00:00..23:59 không kèm múi giờ, và tính `nights` bằng số ngày giữa ngày nhận và ngày trả (≥ 1) ở backend; `nights` không được nhận từ client.

**REQ-124** — *Unwanted*

> **IF** giờ đến hoặc giờ trả không đúng định dạng `HH:mm` hợp lệ, hoặc walk-in gửi giờ đến, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking.

**REQ-125** — *Ubiquitous*

> **The Booking Simulator SHALL** tính đơn giá mỗi đêm (`nightlyRate`) từ cấu hình backend theo mã loại phòng, mặc định `STD` 500000, `SUP` 750000, `DLX` 1000000 (VND), lưu đơn giá áp dụng và `expectedTotal = nightlyRate × nights` vào booking tại thời điểm tạo, và không nhận đơn giá hoặc tổng dự kiến từ client; mọi giá trị tiền dùng kiểu thập phân, không dùng số thực dấu phẩy động. *(HD-04.4)*

**REQ-126** — *Unwanted*

> **IF** loại phòng của phòng được chọn không có đơn giá trong cấu hình, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_RATE_NOT_CONFIGURED` và không tạo booking. *(AS-14)*

**REQ-127** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu `depositAmount` (thập phân, mặc định 0) như số tiền cọc mô phỏng, không tạo giao dịch thanh toán, không ghi nhận đã thu tiền và không tính hoàn tiền.

**REQ-128** — *Unwanted*

> **IF** `depositAmount` âm hoặc lớn hơn `expectedTotal`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking.

**REQ-129** — *Event-driven*

> **WHEN** walk-in hợp lệ được gửi, **the Booking Simulator SHALL** đặt ngày nhận bằng ngày nghiệp vụ hiện tại theo `Asia/Ho_Chi_Minh` (không nhận ngày nhận từ client), nhận ngày trả sau ngày nghiệp vụ hiện tại (giao diện mặc định ngày mai), nhận giờ trả dự kiến (mặc định `12:00`), không lưu giờ đến dự kiến, ghi `actualCheckInAt` bằng thời điểm UTC của server, tạo booking `IN_HOUSE` có `bookingChannel = DIRECT_WALK_IN`, và chỉ chấp nhận phòng `READY`, không bị block, không giữ cho booking khác, đủ sức chứa và không giao booking khác, trong cùng một transaction. *(AS-13, AS-17)*

**REQ-130** — *Unwanted*

> **IF** walk-in thiếu số CCCD/hộ chiếu, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_ID_REQUIRED`, không tạo booking và không tạo sự kiện; giá trị có nhưng sai định dạng trả `VALIDATION_ERROR`.

**REQ-131** — *Event-driven*

> **WHEN** người vận hành nhận phòng, ở bất kỳ đường nào (Room Board hoặc Bookings), cho booking `RESERVED` chưa có giấy tờ hoặc chưa có số điện thoại (booking tạo trước v3.0.0) và request mang các giá trị còn thiếu hợp lệ (`guestIdNumber`, `guestPhone`), **the Booking Simulator SHALL** lưu các giá trị còn thiếu và hoàn tất nhận phòng trong cùng một transaction, không yêu cầu nhập lại dữ liệu khác, không đổi điều kiện readiness hoặc điều kiện nhận phòng khác, và không lưu gì nếu nhận phòng không hoàn tất. Giá trị booking đã có không bị ghi đè bởi request nhận phòng và không phải nhập lại. *(HD-06)*

**REQ-132** — *Unwanted*

> **IF** booking `RESERVED` đạt mọi điều kiện REQ-016, REQ-017, REQ-018 và REQ-090 nhưng chưa có giấy tờ và request nhận phòng không mang giấy tờ, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_ID_REQUIRED` và không thay đổi dữ liệu; **IF** booking chưa có số điện thoại và request không mang số điện thoại hợp lệ, **THEN** từ chối với `VALIDATION_ERROR` nêu tên trường `guestPhone` và không thay đổi dữ liệu (các lỗi trạng thái booking, phòng và ngày được kiểm tra trước lỗi giấy tờ, rồi lỗi điện thoại); yêu cầu nhận phòng lặp lại cho booking đã `IN_HOUSE` vẫn idempotent theo REQ-020.

**REQ-133** — *Ubiquitous*

> **The Booking Simulator SHALL** cung cấp truy vấn lấy danh sách chi nhánh, loại phòng và phòng từ dữ liệu phòng hiện có (không hard-code), và truy vấn phòng khả dụng theo chi nhánh, loại phòng, ngày nhận, ngày trả, số khách và chế độ (reservation hoặc walk-in): tập reservation theo REQ-099, tập walk-in chỉ gồm phòng `READY` không bị block và không giữ cho booking khác, cả hai chỉ gồm phòng đủ sức chứa và không giao booking `RESERVED`/`IN_HOUSE`; kết quả kèm `nightlyRate`, `nights`, `expectedTotal` do backend tính.

**REQ-134** — *Unwanted*

> **IF** phòng gửi lên không thuộc chi nhánh đã chọn, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_NOT_FOUND`; **IF** loại phòng của phòng khác loại phòng đã chọn, **THEN** từ chối với `VALIDATION_ERROR`; trạng thái phòng do client gửi (nếu có) không bao giờ được tin, và backend kiểm tra lại trạng thái, block, sức chứa và overlap theo từng thao tác.

**REQ-135** — *Ubiquitous*

> **The Booking Simulator SHALL** giữ nguyên thông tin khách, kênh, số người, ngày, giờ, đơn giá, tổng dự kiến và tiền cọc của booking qua Room Move, Check-out và Cancellation: Room Move không tính lại đơn giá hoặc tổng dự kiến; Cancellation không xóa dữ liệu và không hoàn cọc; Check-out không là luồng thanh toán và không thay đổi dữ liệu tài chính. Logic I-12 của REQ-042 không đổi.

**REQ-136** — *Ubiquitous*

> **The Booking Simulator SHALL** xử lý booking tạo trước v3.0.0 mà không tạo dữ liệu giả: `adultCount = guestCount`, `childCount = 0`, điện thoại, email, giấy tờ, kênh, mã OTA, giờ dự kiến, đơn giá, tổng dự kiến, tiền cọc và `actualCheckInAt` để trống (trả `null`), không áp đơn giá mẫu; Room Move, Check-out, Cancellation và nhận phòng (kèm bổ sung giấy tờ và số điện thoại còn thiếu theo REQ-131) vẫn hoạt động. *(HD-04.6)*

**REQ-137** — *Ubiquitous*

> **The Booking Simulator SHALL** giữ `schemaVersion = "1.1"` và các `eventType` hiện có, và không đưa số CCCD/hộ chiếu, điện thoại, email, tiền cọc, đơn giá, tổng dự kiến, kênh đặt phòng, mã OTA hoặc số người lớn/trẻ em vào bất kỳ payload gửi HotelOps hoặc `payloadJson` lưu trong bản ghi trao đổi. *(HD-04.8)*

**REQ-138** — *Event-driven*

> **WHEN** người vận hành mở chi tiết booking, **the Booking Simulator SHALL** hiển thị năm nhóm: khách, nguồn đặt phòng, phòng và lưu trú, tài chính mô phỏng (gắn nhãn "mô phỏng", tiền định dạng VND), ghi chú; **WHEN** người vận hành mở danh sách Bookings, **the Booking Simulator SHALL** chỉ hiển thị thông tin cốt lõi (mã, khách, phòng, ngày, trạng thái) và không hiển thị số giấy tờ đầy đủ; số giấy tờ ở chi tiết được che một phần: backend chỉ trả giá trị đã che và cờ cho biết đã có giấy tờ, không bao giờ trả số đầy đủ trong response; dữ liệu gốc giữ nguyên trong database. *(AS-18)*

**REQ-139** — *Event-driven*

> **WHEN** người vận hành mở popup Reservation, **the Booking Simulator SHALL** hiển thị năm nhóm (khách, nguồn đặt phòng, phòng và lưu trú, tài chính mô phỏng, ghi chú) với mặc định: nguồn `WALK_UP_HOTLINE`, người lớn 2, trẻ em 0, ngày nhận bằng ngày nghiệp vụ `Asia/Ho_Chi_Minh`, giờ đến `14:00`, ngày trả bằng ngày nhận + 1, giờ trả `12:00`, tiền cọc 0; mã OTA chỉ hiện (và xóa khi chuyển kênh) với `BOOKING_COM`/`AGODA`; số đêm, đơn giá và tổng dự kiến chỉ đọc và lấy từ backend; chọn phòng theo thứ tự chi nhánh → loại phòng → phòng, điền sẵn khi mở từ một phòng trên Room Board, lọc lại khi đổi ngày hoặc số khách và hiển thị thông báo rõ khi không có phòng phù hợp.

**REQ-140** — *Event-driven*

> **WHEN** người vận hành mở popup Walk-in, **the Booking Simulator SHALL** hiển thị cùng bố cục và cùng quy tắc kiểm tra dữ liệu dùng chung với Reservation, trong đó CCCD/hộ chiếu bắt buộc, nguồn cố định "Khách đến trực tiếp", không có mã OTA, không có giờ đến, ngày nhận là ngày hôm nay chỉ đọc, nút gửi "Nhận phòng ngay"; popup Reservation có nút "Đóng" và "Tạo đặt phòng".

**REQ-141** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị popup Reservation/Walk-in theo hệ thống thiết kế hiện có với tiêu đề, mô tả và nút đóng; rộng khoảng 850..950 px, hai cột trên desktop và một cột trên mobile; thân cuộn được, tiêu đề và chân luôn truy cập được, không cuộn ngang; trường bắt buộc đánh dấu `*`; lỗi hiển thị dưới từng trường; có trạng thái tải, chặn gửi trùng và giữ nguyên dữ liệu đã nhập khi backend trả lỗi.

**REQ-142** — *Ubiquitous*

> **The Booking Simulator SHALL** ghi nhãn các giá trị tài chính trên giao diện là mô phỏng và định dạng tiền theo VND không có phần thập phân.

**REQ-143** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu thông tin của FR-15 bằng cách thêm cột vào bảng booking hiện có thông qua migration cộng thêm, không thêm thực thể khách, người dùng hoặc thanh toán, và không làm mất booking, sự kiện, lịch sử chuyển phòng hoặc bản ghi nhận về hiện có. *(HD-04.7)*

### 3.15 Tổng hợp requirement

| Nhóm | FR | REQ |
| :--- | :--- | :--- |
| Room Master / Room Board | FR-01 | REQ-001 .. REQ-007, REQ-098, REQ-113 |
| Reservation | FR-02 | REQ-008 .. REQ-014, REQ-086 .. REQ-089, REQ-099 |
| Check-in | FR-03 | REQ-015 .. REQ-020, REQ-090, REQ-091 |
| Walk-in | FR-04 | REQ-021 .. REQ-023 |
| Check-out | FR-05 | REQ-024 .. REQ-030 |
| Room Move | FR-06 | REQ-031 .. REQ-039, REQ-100 .. REQ-106 |
| Cancellation | FR-07 | REQ-040 .. REQ-043, REQ-092 |
| Booking Management | FR-08 | REQ-044 .. REQ-047 |
| Cung cấp dữ liệu | FR-09 | REQ-048 .. REQ-053 |
| Nhận trạng thái | FR-10 | REQ-054 .. REQ-061, REQ-093 .. REQ-096, REQ-107 |
| Trao đổi hai chiều | FR-11 | REQ-062 .. REQ-068 |
| Standalone / Integrated | FR-12 | REQ-069 .. REQ-074, REQ-108 .. REQ-111 |
| Dữ liệu tích hợp (Integration Data) | FR-13 | REQ-075 .. REQ-080 |
| Reset Simulation | FR-14 | REQ-081 .. REQ-085, REQ-097, REQ-112 |
| MAINTENANCE và phòng mới | FR-14a | REQ-114 .. REQ-116 |
| Booking Information | FR-15 | REQ-117 .. REQ-143 |

---

## 4. Non-functional Requirements

Ngưỡng dưới đây là giá trị đề xuất cho môi trường phát triển cục bộ; Human xác nhận khi lock Spec.

**NFR-001** — *Khởi động độc lập*

> **The Booking Simulator SHALL** khởi động và hiển thị Room Board trong vòng 15 giây trên máy phát triển tham chiếu khi HotelOps không khả dụng.

**NFR-002** — *Hiệu năng đọc*

> **The Booking Simulator SHALL** trả Room Board với 100 phòng trong vòng 500 ms ở phân vị 95 trên máy phát triển tham chiếu.

**NFR-003** — *Hiệu năng ghi*

> **The Booking Simulator SHALL** hoàn tất một thao tác ghi nghiệp vụ trong vòng 1 giây khi không có lời gọi mạng ra ngoài.

**NFR-004** — *Validation*

> **The Booking Simulator SHALL** kiểm tra dữ liệu vào ở mọi endpoint ghi và trả lỗi validation có mã lỗi cụ thể cho từng trường không hợp lệ.

**NFR-005** — *Toàn vẹn dữ liệu*

> **The Booking Simulator SHALL** đảm bảo mỗi `eventId` là duy nhất và mỗi hành động trả phòng hoặc chuyển phòng chỉ làm tăng `turnover_no` một lần.

**NFR-006** — *Không trùng lặp*

> **The Booking Simulator SHALL** đảm bảo không tồn tại hai booking `RESERVED` hoặc `IN_HOUSE` giao khoảng thời gian trên cùng một phòng.

**NFR-007** — *Bảo mật bí mật*

> **The Booking Simulator SHALL** không ghi API key, token hay chuỗi kết nối vào log, thông báo lỗi trả về client hoặc nội dung JSON hiển thị trên giao diện.

**NFR-008** — *Che giấu chi tiết nội bộ*

> **The Booking Simulator SHALL** trả lỗi theo schema `{ error_code, message, request_id, timestamp }` và không trả stack trace cho client.

**NFR-009** — *Cô lập dữ liệu*

> **The Booking Simulator SHALL** chỉ đọc và ghi database `BookingSimulatorDB`, không mở kết nối ghi tới database của HotelOps.

**NFR-010** — *Giao diện đáp ứng*

> **The Booking Simulator SHALL** hiển thị đủ ba màn hình chính trên chiều rộng màn hình từ 360 px trở lên mà không có cuộn ngang ở cấp trang.

**NFR-011** — *Thời gian*

> **The Booking Simulator SHALL** lưu mốc thời gian theo UTC và hiển thị theo múi giờ `Asia/Ho_Chi_Minh`; mọi so sánh ngày nhận, ngày trả và "hôm nay" dùng ngày nghiệp vụ theo `Asia/Ho_Chi_Minh`.

**NFR-012** — *Phản hồi trạng thái*

> **The Booking Simulator SHALL** hiển thị trạng thái tải, trạng thái rỗng và trạng thái lỗi cho mọi màn hình chính.

**NFR-013** — *Thông báo*

> **The Booking Simulator SHALL** hiển thị thông báo thành công hoặc thất bại cho mọi thao tác ghi trong vòng 2 giây sau khi thao tác kết thúc.

**NFR-014** — *Khả năng kiểm thử*

> **The Booking Simulator SHALL** cho phép kiểm thử toàn bộ luồng nghiệp vụ và luồng tích hợp mà không phụ thuộc vào HotelOps đang chạy.

**NFR-015** — *Khả năng bảo trì*

> **The Booking Simulator SHALL** giữ business rule trong lớp usecase và không đặt logic nghiệp vụ trong controller hay component giao diện.

**NFR-016** — *Khởi tạo dữ liệu*

> **The Booking Simulator SHALL** có sẵn bộ dữ liệu mẫu gồm ít nhất 1 chi nhánh, 3 tầng, 12 phòng và 4 loại phòng để kiểm thử ngay sau khi cài đặt.

**NFR-017** — *Xung đột đồng thời*

> **IF** một thao tác ghi bị database từ chối do xung đột đồng thời (deadlock hoặc serialization conflict), **THEN the Booking Simulator SHALL** thử lại toàn bộ thao tác trong transaction mới tối đa 3 lần; nếu vẫn xung đột, trả mã lỗi `CONCURRENCY_CONFLICT` với HTTP status 409, không ghi một phần và không trả `500`. *(AS-10)*

**NFR-018** — *Bảo vệ dữ liệu cá nhân*

> **The Booking Simulator SHALL** không ghi số CCCD/hộ chiếu, số điện thoại hoặc email đầy đủ vào application log, thông báo lỗi trả về client hoặc `payloadJson`; dữ liệu kiểm thử và ảnh chụp màn hình chỉ dùng dữ liệu khách giả.

**NFR-019** — *Kiểm tra hai lớp*

> **The Booking Simulator SHALL** kiểm tra mọi trường của REQ-117..REQ-128 ở cả giao diện và backend bằng cùng bộ quy tắc, trong đó backend là nguồn quyết định và không tin dữ liệu từ client.

---

## 5. Data Model

Mô hình dưới đây là **mô hình logic**. Spec không thiết kế schema vật lý, kiểu dữ liệu SQL, index hay migration; các phần đó thuộc `/sdd-plan` sau khi binding được approve.

### 5.1 Từ vựng trạng thái

**Booking Status** (do Simulator sở hữu): `RESERVED`, `IN_HOUSE`, `CHECKED_OUT`, `CANCELLED`.

**Room Operational Status** — đúng tám giá trị (v2.0.0 bỏ `AVAILABLE`, thêm `MAINTENANCE`):

| Giá trị | Nguồn | Ghi chú |
| :--- | :--- | :--- |
| `RESERVED` | VERIFIED — `rooms.operational_status` | Có reservation đang giữ phòng |
| `OCCUPIED` | VERIFIED — `rooms.operational_status` | Đang có khách |
| `DIRTY` | VERIFIED — `rooms.operational_status`, giá trị mặc định | Cần làm sạch |
| `CLEANING` | VERIFIED — có trong schema | Đang làm sạch |
| `INSPECTION` | VERIFIED — có trong schema | Chờ nghiệm thu |
| `READY` | VERIFIED — readiness và danh sách trạng thái nhận về ở FR-10 | Sẵn sàng đón khách; trong HotelOps đây là giá trị readiness suy ra, Simulator lưu như trạng thái phòng của chính nó và ghi nguồn là `HOTELOPS` |
| `MAINTENANCE` | Simulator — brief 2026-12-06 (C-25) | Đang bảo trì; chặn reservation mới, nhận phòng, walk-in và làm phòng đích chuyển phòng; không hủy booking |
| `OUT_OF_SERVICE` | VERIFIED — `rooms.operational_status` | Ngừng phục vụ |

`isBlocked` là cờ boolean riêng, không phải giá trị enum, phản ánh effective block của HotelOps.

Không thêm giá trị ngoài bảng trên. `AVAILABLE` của HotelOps không thuộc từ vựng Simulator (C-23).

**Source Room Condition** (`sourceRoomCondition`, bắt buộc khi chuyển phòng):

| Giá trị | Phòng nguồn sau chuyển | Điều kiện thêm |
| :--- | :--- | :--- |
| `UNUSED_CONFIRMED` | `STANDALONE`: `READY` (hoặc `INSPECTION` nếu bị block); `INTEGRATED`: `INSPECTION`, chờ inbound `READY` | `unusedConfirmed = true` |
| `INSPECTION_REQUIRED` | `INSPECTION` | Mặc định trên giao diện |
| `USED` | `DIRTY` | — |
| `MAINTENANCE_REQUIRED` | `MAINTENANCE` | Mô tả lý do bắt buộc, tối đa 500 ký tự |

Ở mọi nhánh: phòng đích `OCCUPIED`; `turnoverNo` phòng nguồn tăng đúng 1; `turnoverNo` phòng đích không đổi; đúng một sự kiện `ROOM_MOVE`.

### 5.2 Thực thể logic

| Thực thể | Field chính | Quan hệ | Ghi chú |
| :--- | :--- | :--- | :--- |
| `Room` | `roomId`, `roomCode`, `branchCode`, `floor`, `roomTypeCode`, `capacity`, `roomStatus`, `isBlocked`, `turnoverNo`, `lastStatusSource`, `lastStatusAt`, `currentBookingId` | 1-n `Booking` | `roomCode` + `branchCode` là khóa ánh xạ với HotelOps |
| `Booking` | `bookingId`, `bookingCode`, `roomId`, `guestName`, `guestPhone`, `guestEmail`, `guestIdNumber`, `guestCount`, `adultCount`, `childCount`, `plannedCheckIn`, `plannedCheckOut`, `expectedArrivalTime`, `expectedDepartureTime`, `status`, `note`, `source`, `bookingChannel`, `otaReference`, `nightlyRate`, `expectedTotal`, `depositAmount`, `createdAt`, `actualCheckInAt`, `actualCheckOutAt`, `cancelledAt` | n-1 `Room`; 1-n `BookingEvent`; 1-n `RoomMoveHistory` | v3.0.0: thêm thông tin khách, kênh, số người, giờ dự kiến và tài chính mô phỏng (REQ-117..REQ-128); không có hình thức thanh toán, giao dịch thanh toán hay hóa đơn; trường mới cho phép rỗng với booking cũ |
| `BookingEvent` | `eventId`, `eventType`, `bookingId`, `roomId`, `sourceRoomId`, `targetRoomId`, `fromBookingStatus`, `toBookingStatus`, `fromRoomStatus`, `toRoomStatus`, `turnoverNo`, `occurredAt`, `payloadJson`, `direction`, `deliveryStatus`, `attemptCount`, `lastError`, `createdAt` | n-1 `Booking` | `eventId` duy nhất theo cặp hướng; `direction` = `OUTBOUND` hoặc `INBOUND` |
| `RoomMoveHistory` | `moveId`, `bookingId`, `fromRoomId`, `toRoomId`, `movedAt`, `sourceTurnoverNo`, `sourceRoomCondition`, `sourceStatusAfter`, `reason` | n-1 `Booking` | Chỉ ghi khi chuyển phòng thành công; ba field mới cho phép rỗng với bản ghi trước v2.0.0 |
| `IntegrationSetting` | `mode`, `hotelOpsBaseUrl`, `apiKeyRef`, `updatedAt` | — | `apiKeyRef` là tham chiếu tới cấu hình bên ngoài, không lưu giá trị bí mật trong database |
| `InboundReceipt` | `eventId`, `receivedAt`, `result`, `roomCode` | — | Bảo đảm xử lý đúng một lần cho trạng thái nhận về |

### 5.3 Quy ước dữ liệu

- Mọi `eventId` là định danh duy nhất do bên phát sinh tạo, không tái sử dụng sau khi đã gửi.
- `payloadJson` lưu nguyên nội dung đã gửi hoặc đã nhận để hiển thị và gửi lại.
- `lastStatusSource` nhận `SIMULATOR` hoặc `HOTELOPS`, dùng để hiển thị nhãn phân biệt.
- `turnoverNo` của Simulator là bộ đếm riêng; giá trị nhận từ HotelOps không làm giảm bộ đếm cục bộ.
- Dữ liệu guest (kể cả điện thoại, email, giấy tờ), ngày đến/đi, số khách, kênh đặt phòng và dữ liệu tài chính mô phỏng thuộc Simulator và không được gửi sang HotelOps (REQ-137).
- Giá trị tiền (`nightlyRate`, `expectedTotal`, `depositAmount`) dùng kiểu thập phân; số điện thoại và giấy tờ lưu dạng chuỗi.

### 5.4 Migration và rollback (breaking change v2.0.0)

| Bước | Nội dung |
| :--- | :--- |
| 0. Diễn tập | Áp dụng migration và khôi phục backup trên database test cô lập trước; chỉ khi cả hai đạt mới áp dụng lên `BookingSimulatorDB` |
| 1. Backup | Sao lưu đầy đủ `BookingSimulatorDB` trước khi áp dụng migration; lưu đường dẫn file backup trong evidence. Không drop/recreate database |
| 2. Dữ liệu | Trong cùng migration: mọi phòng đang lưu `AVAILABLE` chuyển sang `DIRTY`; không phòng nào chuyển `READY`; giá trị trạng thái khác giữ nguyên chuỗi đã lưu |
| 3. Schema | Thêm ba cột cho phép rỗng vào lịch sử chuyển phòng: `sourceRoomCondition`, `sourceStatusAfter`, `reason`. Không đổi cột khác; giữ nguyên ánh xạ lưu trữ dạng chuỗi của các giá trị enum cũ |
| 4. Dữ liệu mẫu | Phòng mẫu trước đây `AVAILABLE`: `101` và `302` → `DIRTY`, `203` → `MAINTENANCE` (để có ví dụ bảo trì). Seed tách khỏi migration: chỉ áp dụng khi database rỗng hoặc khi reset Standalone; migration không ghi đè phòng `203` hay phòng nào trong database đang dùng để tạo dữ liệu demo (phòng `203` đang `AVAILABLE` sẽ thành `DIRTY` như mọi phòng khác) |
| 5. Kiểm chứng | Đếm phòng theo trạng thái trước/sau; không còn `AVAILABLE`; số phòng `READY` không tăng do migration |
| Rollback | Khôi phục bản backup bước 1 và chạy lại bản build v1.0.3 (Spec lưu tại `history/SPEC-v1.0.3.md`). Không có down-migration tự động đưa `DIRTY` về `AVAILABLE` vì không phân biệt được phòng vốn `DIRTY` |

### 5.5 Mô phỏng trạng thái ở Standalone Mode

| Từ | Sang được phép |
| :--- | :--- |
| `DIRTY` | `CLEANING`, `INSPECTION`, `READY`, `MAINTENANCE` |
| `CLEANING` | `CLEANING`, `INSPECTION`, `READY`, `MAINTENANCE` |
| `INSPECTION` | `CLEANING`, `INSPECTION`, `READY`, `DIRTY`, `MAINTENANCE` |
| `MAINTENANCE` | `DIRTY`, `CLEANING`, `INSPECTION`, `READY` (cần `maintenanceResolved = true`, REQ-115), `OUT_OF_SERVICE` |
| `READY` | `MAINTENANCE` |
| `RESERVED` | `MAINTENANCE` (nhả giữ phòng, REQ-111) |
| `OUT_OF_SERVICE` | Không có — không thêm luồng mới (HD-03.3) |
| `OCCUPIED` | Không có (REQ-109) |

Các chuyển trạng thái v1.0.3 (`DIRTY`/`CLEANING`/`INSPECTION` → `CLEANING`/`INSPECTION`/`READY`) được giữ nguyên.

Mọi mô phỏng bị từ chối ở `INTEGRATED` (REQ-073); `READY` không được phép khi phòng bị block (REQ-110); nguồn trạng thái ghi `SIMULATED`.

### 5.6 Cấu hình đơn giá (v3.0.0)

Đơn giá mỗi đêm theo mã loại phòng nằm trong cấu hình backend, không nằm trong database và không hard-code ở giao diện: `STD` = 500000, `SUP` = 750000, `DLX` = 1000000 (VND). Loại phòng không có trong cấu hình bị từ chối theo REQ-126.

### 5.7 Migration và rollback (breaking change v3.0.0)

| Bước | Nội dung |
| :--- | :--- |
| 0. Diễn tập | Áp migration và khôi phục backup trên database test cô lập trước; không chạm `BookingSimulatorDB`; báo cáo thay đổi schema và tác động dữ liệu |
| Gate | **Human Migration Gate**: dừng, không khởi động API tự migrate lên `BookingSimulatorDB` trước khi Human duyệt |
| 1. Backup | Sau duyệt: sao lưu `COPY_ONLY` + `CHECKSUM`, `RESTORE VERIFYONLY`; lưu đường dẫn trong evidence. Không drop/recreate/reset database |
| 2. Schema | Thêm cột vào `Bookings`: `GuestPhone`, `GuestEmail`, `GuestIdNumber`, `BookingChannel`, `OtaReference`, `AdultCount`, `ChildCount`, `ExpectedArrivalTime`, `ExpectedDepartureTime`, `NightlyRate`, `ExpectedTotal`, `DepositAmount`, `ActualCheckInAt` (rỗng được, trừ `AdultCount`, `ChildCount`). Không đổi `RoomStatusV2` đã áp, không thêm bảng |
| 3. Dữ liệu | `AdultCount = GuestCount`, `ChildCount = 0` cho mọi booking cũ; mọi cột mới khác để rỗng; không tạo điện thoại, email, giấy tờ hay giá giả |
| 4. Kiểm chứng | Số booking, sự kiện, lịch sử chuyển phòng, bản ghi nhận về và `GuestCount` không đổi trước/sau; booking cũ đọc được qua API với giá trị rỗng |
| Rollback | Khôi phục backup bước 1 và chạy lại bản build v2.0.0 (Spec lưu tại `history/SPEC-v2.0.0.md`). Không dùng down-migration trên dữ liệu thật vì sẽ mất dữ liệu mới nhập |

---

## 6. Error Handling

### 6.1 Schema lỗi

Mọi response lỗi dùng đúng schema của CONSTITUTION ENG-02:

```json
{
  "error_code": "ROOM_NOT_READY",
  "message": "Phòng 301 đang ở trạng thái DIRTY và chưa sẵn sàng đón khách.",
  "request_id": "0f0c2f7e-6a6d-4a55-9f5c-2f6a0f1d9b31",
  "timestamp": "2026-12-05T15:20:11Z"
}
```

`message` là thông báo cho người vận hành, không chứa stack trace, tên bảng, chuỗi kết nối hay API key.

### 6.2 Danh mục mã lỗi

| `error_code` | HTTP | Điều kiện |
| :--- | :--- | :--- |
| `VALIDATION_ERROR` | 400 | Dữ liệu vào không hợp lệ ở mức field |
| `INVALID_DATE_RANGE` | 400 | Ngày trả không sau ngày nhận |
| `GUEST_COUNT_EXCEEDS_CAPACITY` | 400 | Số khách lớn hơn sức chứa phòng |
| `BOOKING_OVERLAP` | 409 | Khoảng thời gian giao với booking đang hoạt động trên cùng phòng |
| `BOOKING_NOT_FOUND` | 404 | Không tìm thấy booking |
| `BOOKING_STATUS_INVALID` | 409 | Hành động không hợp lệ với trạng thái booking hiện tại |
| `ROOM_NOT_FOUND` | 404 | Không tìm thấy phòng |
| `ROOM_NOT_READY` | 409 | Phòng không ở `READY`, hoặc ở `RESERVED` nhưng không giữ cho booking đang thao tác |
| `ROOM_BLOCKED` | 409 | Phòng đang bị block |
| `READY_CONDITION_NOT_MET` | 422 | Yêu cầu `READY` không thỏa đủ điều kiện GBR-043/GBR-183 |
| `STALE_TURNOVER` | 409 | `turnoverNo` nhỏ hơn giá trị đang lưu |
| `DUPLICATE_EVENT` | 200 | `eventId` đã xử lý; trả kết quả idempotent, không phải lỗi |
| `DELIVERY_STATE_INVALID` | 409 | Gửi lại bản ghi không ở trạng thái `FAILED` |
| `UNAUTHORIZED` | 401 | Thiếu hoặc sai API key |
| `HOTELOPS_UNREACHABLE` | 502 | Không kết nối được HotelOps |
| `HOTELOPS_REJECTED` | 502 | HotelOps trả lỗi cho sự kiện gửi đi |
| `RESET_CONFIRMATION_REQUIRED` | 400 | Reset không có xác nhận tường minh |
| `CHECK_IN_DATE_INVALID` | 409 | Nhận phòng trước ngày nhận dự kiến hoặc khi ngày trả dự kiến đã tới |
| `ROOM_STATE_CONFLICT` | 409 | Cập nhật trạng thái nhận về nhắm vào phòng đang có khách (`OCCUPIED`) |
| `STALE_EVENT` | 409 | Cập nhật nhận về cùng `turnoverNo` nhưng `occurredAt` cũ hơn cập nhật đã áp dụng |
| `RESET_NOT_ALLOWED` | 409 | Reset khi đang ở Integrated Mode |
| `CONCURRENCY_CONFLICT` | 409 | Thao tác ghi xung đột đồng thời và không hoàn tất sau số lần thử lại giới hạn |
| `GUEST_ID_REQUIRED` | 400 | Walk-in hoặc nhận phòng thiếu số CCCD/hộ chiếu (REQ-130, REQ-132) |
| `ROOM_RATE_NOT_CONFIGURED` | 422 | Loại phòng của phòng được chọn chưa có đơn giá trong cấu hình (REQ-126) |

### 6.3 Nguyên tắc xử lý

- Không ghi một phần: một thao tác nghiệp vụ hoặc thành công toàn bộ hoặc không thay đổi dữ liệu.
- Lỗi gửi đi không làm hỏng nghiệp vụ cục bộ; bản ghi chuyển `FAILED` và có thể gửi lại.
- Lỗi nhận về không làm thay đổi trạng thái phòng đang lưu.
- Mọi response lỗi mang `request_id` để đối chiếu log.
- Lỗi do phòng `MAINTENANCE` dùng mã hiện có (`ROOM_BLOCKED`, `ROOM_NOT_READY`) nhưng `message` nêu rõ phòng đang bảo trì (HD-03.1).
- Log ghi mã lỗi và `request_id`, không ghi API key hay nội dung bí mật.

---

## 7. Acceptance Criteria

Ký hiệu: **[SA]** chỉ kiểm chứng được ở Standalone Mode; **[IN]** cần HotelOps thật theo Integration Contract; **[SA+IN]** kiểm chứng được ở cả hai nhưng phải chạy riêng cho từng chế độ.

### 7.1 Booking

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-001 | SA+IN | **Given** phòng `READY`, **When** tạo reservation hợp lệ, **Then** booking ở `RESERVED` và có mã booking duy nhất |
| AC-002 | SA+IN | **Given** đã có booking giao khoảng thời gian trên cùng phòng, **When** tạo reservation trùng, **Then** trả `BOOKING_OVERLAP` và không tạo booking |
| AC-003 | SA+IN | **When** tạo reservation có ngày trả trước hoặc bằng ngày nhận, **Then** trả `INVALID_DATE_RANGE` |
| AC-004 | SA+IN | **When** tạo reservation với số khách lớn hơn sức chứa, **Then** trả `GUEST_COUNT_EXCEEDS_CAPACITY` |
| AC-005 | SA+IN | **Given** booking `RESERVED` có ngày nhận ≤ ngày nghiệp vụ hiện tại < ngày trả, phòng không bị block và đang `READY` hoặc `RESERVED` do chính booking giữ, **When** nhận phòng, **Then** booking sang `IN_HOUSE`, phòng sang `OCCUPIED`, có thời điểm nhận phòng thực tế |
| AC-006 | SA+IN | **Given** phòng `DIRTY`, `CLEANING`, `INSPECTION`, `MAINTENANCE`, `OUT_OF_SERVICE`, `OCCUPIED` bởi booking khác hoặc `RESERVED` đang giữ cho booking khác, **When** nhận phòng, **Then** trả `ROOM_NOT_READY` và dữ liệu không đổi |
| AC-007 | SA+IN | **Given** phòng `READY` và không có reservation, **When** tạo walk-in hợp lệ, **Then** booking `IN_HOUSE` và phòng `OCCUPIED` trong cùng một kết quả |
| AC-008 | SA+IN | **Given** phòng `READY`, **When** walk-in với số khách vượt sức chứa, **Then** không tạo booking và trả `GUEST_COUNT_EXCEEDS_CAPACITY` |
| AC-009 | SA+IN | **Given** booking `IN_HOUSE`, **When** trả phòng, **Then** booking `CHECKED_OUT`, phòng `DIRTY`, `turnoverNo` tăng đúng 1 |
| AC-010 | SA+IN | **Given** booking `RESERVED`, **When** hủy, **Then** booking `CANCELLED` và phòng không chuyển `DIRTY` |
| AC-011 | SA+IN | **Given** hai phòng `READY`, **When** chuyển khách sang phòng đích hợp lệ với `sourceRoomCondition = USED`, **Then** booking trỏ phòng đích, phòng nguồn `DIRTY`, phòng đích `OCCUPIED` |
| AC-012 | SA+IN | **When** chuyển khách sang phòng `DIRTY` hoặc đang bị block, **Then** trả `ROOM_NOT_READY` hoặc `ROOM_BLOCKED` và booking giữ phòng cũ |
| AC-013 | SA+IN | **When** chuyển khách sang phòng có sức chứa nhỏ hơn số khách, **Then** trả `GUEST_COUNT_EXCEEDS_CAPACITY` |
| AC-014 | SA+IN | **Given** reservation có ngày nhận sau ngày nghiệp vụ hiện tại, **When** tạo reservation đó, **Then** trạng thái phòng và liên kết giữ phòng hiện tại không đổi |
| AC-039 | SA+IN | **Given** phòng `READY` không bị block, **When** tạo reservation nhận hôm nay, **Then** phòng `RESERVED` giữ cho booking đó; **When** nhận phòng booking đó, **Then** booking `IN_HOUSE`, phòng `OCCUPIED` |
| AC-040 | SA+IN | **Given** phòng `DIRTY`, **When** tạo reservation nhận hôm nay, **Then** booking `RESERVED` và phòng vẫn `DIRTY`; **When** nhận phòng, **Then** trả `ROOM_NOT_READY`; **When** phòng sau đó `READY` và nhận phòng, **Then** thành công |
| AC-041 | SA+IN | **When** tạo reservation có ngày nhận trước hôm nay, **Then** trả `INVALID_DATE_RANGE`; **When** tạo reservation trên phòng bị block, `OUT_OF_SERVICE` hoặc `MAINTENANCE`, **Then** trả `ROOM_BLOCKED`; cả hai không tạo booking |
| AC-042 | SA+IN | **Given** booking `RESERVED` có ngày nhận sau hôm nay, hoặc ngày trả không sau hôm nay, **When** nhận phòng, **Then** trả `CHECK_IN_DATE_INVALID` và dữ liệu không đổi |
| AC-043 | SA+IN | **Given** booking có ngày nhận D trên phòng `READY`, **When** nhận phòng lúc 23:59 ngày D-1 theo `Asia/Ho_Chi_Minh`, **Then** trả `CHECK_IN_DATE_INVALID`; **When** nhận phòng lúc 00:00 ngày D, **Then** thành công |
| AC-044 | SA+IN | **Given** booking `CANCELLED` hoặc `CHECKED_OUT`, **When** nhận phòng, **Then** trả `BOOKING_STATUS_INVALID`; **Given** booking `IN_HOUSE`, **When** nhận phòng lặp lại, **Then** kết quả idempotent, không có sự kiện mới, thời điểm nhận phòng không đổi |
| AC-045 | SA+IN | **Given** phòng `RESERVED` đang giữ cho booking khác, **When** tạo walk-in vào phòng đó, **Then** trả `ROOM_NOT_READY` và không tạo booking |
| AC-046 | SA+IN | **Given** phòng `RESERVED` giữ cho booking A, **When** hủy A, **Then** phòng `READY`, liên kết giữ phòng bị xóa, cờ block không đổi, `turnoverNo` không đổi; **Given** phòng `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, bị block hoặc `RESERVED` giữ cho booking khác, **When** hủy một booking không giữ phòng, **Then** trạng thái phòng, cờ block và liên kết giữ phòng không đổi |

### 7.2 Tích hợp và vòng đời trạng thái phòng

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-015 | SA | **Given** booking `IN_HOUSE`, **When** trả phòng, **Then** có đúng một bản ghi trao đổi loại `CHECK_OUT` |
| AC-016 | SA | **Given** booking `IN_HOUSE`, **When** chuyển phòng, **Then** có đúng một bản ghi trao đổi loại `ROOM_MOVE` chứa phòng nguồn |
| AC-017 | SA+IN | **When** gửi trả phòng lặp lại cho cùng booking, **Then** không có sự kiện mới và `turnoverNo` không đổi |
| AC-018 | SA+IN | **Given** phòng `DIRTY`, **When** nhận khách, **Then** bị từ chối với `ROOM_NOT_READY` |
| AC-019 | SA | **Given** phòng `DIRTY`, **When** mô phỏng HotelOps báo `cleaningCompleted = true` nhưng `inspectionResult = FAILED`, **Then** phòng không chuyển `READY` |
| AC-020 | SA | **Given** phòng `DIRTY`, **When** mô phỏng `cleaningCompleted = true` mà không có `inspectionResult = PASSED`, **Then** phòng không chuyển `READY` |
| AC-021 | SA+IN | **Given** phòng đang bị block, **When** nhận khách, **Then** trả `ROOM_BLOCKED` |
| AC-022 | IN | **Given** HotelOps gửi `READY` hợp lệ cho phòng `301`, **When** Simulator xử lý, **Then** đúng phòng `301` chuyển `READY` và phòng khác không đổi |
| AC-023 | IN | **Given** phòng đang lưu `turnoverNo = 5`, **When** nhận cập nhật có `turnoverNo = 4`, **Then** trả `STALE_TURNOVER` và trạng thái không đổi |
| AC-024 | SA+IN | **Given** `eventId` đã xử lý, **When** gửi lại cùng `eventId`, **Then** trả kết quả duplicate và không đổi trạng thái |
| AC-025 | SA+IN | **Given** phòng `READY` và không có booking giao thời gian, **When** nhận khách mới, **Then** thao tác thành công |
| AC-026 | SA+IN | **Given** phòng `READY` nhưng có booking `RESERVED` giao thời gian, **When** nhận khách mới, **Then** trả `BOOKING_OVERLAP` |
| AC-047 | SA+IN | **Given** phòng `OCCUPIED`, **When** nhận cập nhật trạng thái hợp lệ cho phòng đó, **Then** trả `ROOM_STATE_CONFLICT`; trạng thái phòng, booking đang ở, `turnoverNo`, cờ block không đổi và bản ghi nhận về là `REJECTED` |
| AC-048 | SA+IN | **Given** phòng `RESERVED` giữ cho booking A, **When** nhận `DIRTY` hoặc `blocked = true`, **Then** phòng nhận trạng thái mới, liên kết giữ phòng bị xóa và A vẫn `RESERVED`; **When** nhận `READY` hợp lệ, **Then** phòng vẫn `RESERVED` giữ cho A |
| AC-049 | SA+IN | **Given** đã áp dụng `READY` với `turnoverNo = N` và `occurredAt = t2`, **When** nhận `CLEANING` hoặc `INSPECTION` với `turnoverNo = N` và `occurredAt = t1 < t2`, **Then** trả `STALE_EVENT` và phòng giữ `READY` |
| AC-050 | SA+IN | **When** nhận cập nhật hợp lệ có `blocked = true`, **Then** phòng có `isBlocked = true` và nhận phòng trả `ROOM_BLOCKED`; **When** cập nhật sau đó có `blocked = false`, **Then** cờ block được gỡ |
| AC-051 | SA+IN | **When** nhận payload có `schemaVersion` không thuộc `"1.0"`/`"1.1"`, thiếu field, sai kiểu hoặc enum không hợp lệ, **Then** trả `400 VALIDATION_ERROR` và dữ liệu không đổi |

### 7.3 Integration

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-027 | SA | **Given** HotelOps không chạy, **When** khởi động Simulator, **Then** Room Board hiển thị và mọi thao tác nghiệp vụ hoạt động |
| AC-028 | SA | **When** mở một bản ghi trao đổi, **Then** xem được JSON payload và xuất được JSON |
| AC-029 | SA | **When** mô phỏng phản hồi HotelOps, **Then** bản ghi được đánh dấu `SIMULATED` |
| AC-030 | IN | **Given** đã cấu hình địa chỉ và API key, **When** trả phòng, **Then** sự kiện `CHECK_OUT` được gửi và chỉ đánh dấu thành công khi có xác nhận |
| AC-031 | IN | **When** HotelOps trả lỗi hoặc không phản hồi, **Then** bản ghi `FAILED`, giao diện hiển thị lỗi và không hiển thị thành công |
| AC-032 | IN | **When** gửi lại một bản ghi `FAILED`, **Then** dùng lại `eventId` cũ và cập nhật trạng thái theo kết quả mới |
| AC-033 | IN | **Given** Integrated Mode, **When** gửi phản hồi mô phỏng, **Then** hệ thống từ chối và trạng thái phòng thật không đổi |
| AC-034 | SA+IN | **When** xem bất kỳ bản ghi nào, **Then** phân biệt được `SIMULATED` và `HOTELOPS` |

> **Quy tắc bằng chứng.** AC đánh dấu **[IN]** chỉ được đánh PASS khi chạy với HotelOps thật theo Integration Contract. Kết quả từ mock không phải bằng chứng đạt AC-022, AC-023, AC-030, AC-031, AC-032, AC-033.

### 7.4 Reset

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-035 | SA | **When** reset có xác nhận, **Then** dữ liệu mô phỏng bị xóa và bộ dữ liệu mẫu được nạp lại |
| AC-036 | SA | **When** reset hoàn tất, **Then** không có lệnh nào được gửi tới HotelOps |
| AC-037 | SA | **When** reset không có xác nhận, **Then** dữ liệu giữ nguyên |
| AC-038 | SA+IN | **Given** Integrated Mode, **When** reset có xác nhận, **Then** trả `RESET_NOT_ALLOWED` và dữ liệu giữ nguyên |
| AC-052 | SA | **Given** phòng có nguồn trạng thái `HOTELOPS`, **When** reset có xác nhận ở Standalone Mode, **Then** phòng đó giữ trạng thái, `turnoverNo` và cờ block, không còn liên kết booking, không có booking mồ côi và không phòng nào nhận `READY` giả |
| AC-053 | SA+IN | **Given** SQL Server thật, **When** hai yêu cầu đồng thời tạo reservation giao khoảng thời gian trên cùng phòng, hoặc nhận phòng/trả phòng đồng thời cùng booking, **Then** tối đa một thao tác thành công, thao tác còn lại trả mã lỗi nghiệp vụ hoặc `CONCURRENCY_CONFLICT`, không có `500` và `turnoverNo` tăng tối đa 1 |

### 7.4a Trạng thái phòng, MAINTENANCE và Room Move (v2.0.0)

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-054 | SA+IN | **When** đọc Room Board hoặc danh sách trạng thái, **Then** có đúng tám trạng thái §5.1, không có `AVAILABLE`, `MAINTENANCE` hiển thị "Đang bảo trì" với màu, bộ lọc và số đếm riêng |
| AC-055 | SA | **Given** database test cô lập có phòng `AVAILABLE`, **When** áp dụng migration v2.0.0 sau backup, **Then** các phòng đó `DIRTY` (kể cả `203`), không phòng nào thành `READY`, trạng thái khác và booking không đổi; **When** khôi phục backup, **Then** dữ liệu trở về như trước migration |
| AC-056 | SA+IN | **Given** phòng `MAINTENANCE`, **When** tạo reservation, **Then** `ROOM_BLOCKED`; **When** nhận phòng, walk-in hoặc chọn làm phòng đích chuyển phòng, **Then** `ROOM_NOT_READY`; `message` nêu phòng đang bảo trì; dữ liệu không đổi |
| AC-057 | SA | **Given** phòng `RESERVED` giữ cho booking A, **When** mô phỏng `MAINTENANCE`, **Then** phòng `MAINTENANCE`, liên kết giữ phòng bị xóa, A vẫn `RESERVED`; **Given** phòng `OCCUPIED`, **When** mô phỏng bất kỳ, **Then** bị từ chối và dữ liệu không đổi |
| AC-058 | SA | **Given** phòng `MAINTENANCE`, **When** mô phỏng `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, hoặc `READY` với `maintenanceResolved = true` và không bị block, **Then** thành công; **When** mô phỏng `READY` thiếu `maintenanceResolved = true`, **Then** `READY_CONDITION_NOT_MET`; **Given** phòng bị block, **When** mô phỏng `READY`, **Then** `READY_CONDITION_NOT_MET` |
| AC-059 | SA+IN | **Given** booking `IN_HOUSE`, **When** chuyển phòng với `INSPECTION_REQUIRED`, **Then** phòng nguồn `INSPECTION`, phòng đích `OCCUPIED`, `turnoverNo` nguồn +1, `turnoverNo` đích không đổi, đúng một `ROOM_MOVE` có `sourceRoomCondition`, lịch sử ghi điều kiện |
| AC-060 | SA+IN | **When** chuyển phòng với `USED`, **Then** phòng nguồn `DIRTY` và các bất biến của AC-059 giữ nguyên |
| AC-061 | SA+IN | **When** chuyển phòng với `MAINTENANCE_REQUIRED` và lý do hợp lệ, **Then** phòng nguồn `MAINTENANCE`, lý do có trong lịch sử và payload; **When** lý do rỗng, **Then** `400 VALIDATION_ERROR` và dữ liệu không đổi |
| AC-062 | SA | **Given** Standalone, **When** chuyển phòng với `UNUSED_CONFIRMED` và `unusedConfirmed = true`, **Then** phòng nguồn `READY`; **When** thiếu xác nhận, **Then** `400 VALIDATION_ERROR` và dữ liệu không đổi |
| AC-063 | SA+IN | **Given** Integrated Mode, **When** chuyển phòng với `UNUSED_CONFIRMED`, **Then** phòng nguồn `INSPECTION` (không `READY`), payload `roomStatus = INSPECTION`, `sourceRoomCondition = UNUSED_CONFIRMED`, `schemaVersion = "1.1"`. Trạng thái cục bộ kiểm chứng được khi HotelOps không chạy; việc HotelOps xử lý payload là [IN] |
| AC-064 | SA+IN | **When** chuyển phòng thiếu hoặc sai `sourceRoomCondition`, **Then** `400 VALIDATION_ERROR` và dữ liệu không đổi |
| AC-065 | SA+IN | **When** gửi lặp lại yêu cầu chuyển phòng đã thành công, **Then** kết quả idempotent, không tăng `turnoverNo`, không có sự kiện mới |
| AC-066 | SA+IN | **When** nhận inbound `MAINTENANCE` hợp lệ cho phòng không `OCCUPIED`, **Then** phòng `MAINTENANCE`; **When** inbound `AVAILABLE`, **Then** `400 VALIDATION_ERROR`; **When** `schemaVersion` là `"1.0"` hoặc `"1.1"`, **Then** được chấp nhận |
| AC-067 | SA+IN | **Given** phòng `RESERVED` giữ cho booking A và đang bị block, **When** hủy A, **Then** phòng `READY`, liên kết giữ phòng bị xóa, `isBlocked = true`, `turnoverNo` không đổi; **When** nhận phòng booking khác vào phòng đó, **Then** `ROOM_BLOCKED`; **Given** phòng giữ cho booking B đã chuyển `MAINTENANCE` hoặc `DIRTY` (liên kết giữ đã bị xóa), **When** hủy B, **Then** trạng thái phòng không đổi |
| AC-068 | SA | **When** mở form reservation, **Then** không có phòng `MAINTENANCE`, `OUT_OF_SERVICE` hoặc bị block; **When** mở form chuyển phòng, **Then** danh sách phòng đích chỉ có phòng `READY`, không bị block, đủ sức chứa, khác phòng hiện tại; mặc định `INSPECTION_REQUIRED` và có xem trước trạng thái kết quả |
| AC-069 | SA | **Given** trình duyệt ở múi giờ UTC lúc 17:30Z, **When** mở form/drawer, **Then** ngày nghiệp vụ là ngày `Asia/Ho_Chi_Minh` (ngày hôm sau theo UTC) |
| AC-070 | SA+IN | **Given** Integrated Mode, **When** mở Settings, **Then** nút reset bị vô hiệu hóa kèm lý do; API vẫn trả `RESET_NOT_ALLOWED` |
| AC-071 | SA | **When** mô phỏng chuyển trạng thái ngoài bảng §5.5, **Then** `VALIDATION_ERROR`; **When** mô phỏng hợp lệ, **Then** nguồn trạng thái `SIMULATED`; **Given** Integrated Mode, **When** mô phỏng, **Then** bị từ chối |
| AC-072 | SA | **When** Room Board hiển thị, **Then** số "phòng trống" và số "sẵn sàng đón khách" tách biệt, phòng `DIRTY` được tính là trống nhưng không sẵn sàng |

### 7.4b Booking Information (v3.0.0)

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-073 | SA+IN | **Given** phòng hợp lệ, **When** tạo reservation đủ tên, điện thoại `0912345678`, người lớn 2, trẻ em 1, kênh `BOOKING_COM` kèm mã OTA, giờ `14:00`/`12:00`, tiền cọc hợp lệ, **Then** booking `RESERVED` lưu đúng mọi trường, điện thoại giữ số 0 đầu, `guestCount = 3`, `nights`, `nightlyRate` theo loại phòng và `expectedTotal = nightlyRate × nights` |
| AC-074 | SA+IN | **When** tạo reservation với tên rỗng, điện thoại rỗng hoặc sai định dạng, email sai định dạng, giấy tờ sai định dạng, ghi chú quá dài, **Then** `VALIDATION_ERROR` nêu đúng trường và không tạo booking; điện thoại có tiền tố `+84` hợp lệ |
| AC-075 | SA+IN | **When** `adultCount < 1`, `childCount < 0` hoặc `guestCount` khác tổng, **Then** `VALIDATION_ERROR`; **When** tổng vượt sức chứa, **Then** `GUEST_COUNT_EXCEEDS_CAPACITY`; không tạo booking |
| AC-076 | SA+IN | **When** kênh không phải `BOOKING_COM`/`AGODA` mà gửi mã OTA, **Then** `VALIDATION_ERROR`; **When** kênh là `AGODA` không kèm mã, **Then** thành công; giá trị kênh ngoài sáu giá trị bị từ chối |
| AC-077 | SA+IN | **When** `depositAmount` âm hoặc lớn hơn `expectedTotal`, **Then** `VALIDATION_ERROR`; **When** không gửi cọc, **Then** cọc bằng 0; **When** client gửi đơn giá hoặc tổng khác cấu hình, **Then** giá trị client bị bỏ qua và booking lưu giá trị backend tính |
| AC-078 | SA+IN | **When** giờ đến hoặc giờ trả không đúng `HH:mm`, **Then** `VALIDATION_ERROR`; **When** không gửi giờ, **Then** lưu `14:00` và `12:00`; **When** ngày nhận trước hôm nay hoặc ngày trả không sau ngày nhận, **Then** `INVALID_DATE_RANGE` |
| AC-079 | SA+IN | **Given** loại phòng chưa có đơn giá cấu hình, **When** tạo reservation, **Then** `ROOM_RATE_NOT_CONFIGURED` và không tạo booking; **Given** phòng không thuộc chi nhánh đã chọn, **Then** `ROOM_NOT_FOUND`; **Given** loại phòng không khớp, **Then** `VALIDATION_ERROR` |
| AC-080 | SA+IN | **Given** phòng `READY`, **When** walk-in đủ trường kèm giấy tờ, **Then** booking `IN_HOUSE`, `bookingChannel = DIRECT_WALK_IN`, ngày nhận là ngày nghiệp vụ, có `actualCheckInAt`, không có giờ đến, phòng `OCCUPIED`, trong một transaction |
| AC-081 | SA+IN | **When** walk-in thiếu giấy tờ, **Then** `GUEST_ID_REQUIRED` và không tạo booking, không tạo sự kiện; **When** walk-in vào phòng không `READY`, bị block, `MAINTENANCE`, vượt sức chứa hoặc overlap, **Then** mã lỗi tương ứng của REQ-022 và dữ liệu không đổi |
| AC-082 | SA+IN | **Given** booking `RESERVED` chưa có giấy tờ, **When** nhận phòng kèm giấy tờ hợp lệ từ Room Board hoặc Bookings, **Then** giấy tờ được lưu và booking `IN_HOUSE` trong cùng transaction; **When** nhận phòng không kèm giấy tờ, **Then** `GUEST_ID_REQUIRED` và dữ liệu không đổi; **When** nhận phòng kèm giấy tờ nhưng phòng `DIRTY`, **Then** `ROOM_NOT_READY` và giấy tờ không được lưu; **Given** booking cũ thiếu số điện thoại, **When** nhận phòng kèm `guestPhone` hợp lệ, **Then** điện thoại được lưu cùng transaction |
| AC-083 | SA+IN | **Given** booking đã có giấy tờ, **When** nhận phòng không kèm giấy tờ, **Then** thành công và giấy tờ cũ không bị ghi đè; **When** nhận phòng lặp lại cho booking `IN_HOUSE`, **Then** idempotent |
| AC-084 | SA | **Given** booking cũ trước v3.0.0, **When** đọc chi tiết, **Then** `adultCount = guestCount`, `childCount = 0`, các trường mới là `null`, giao diện hiển thị "Chưa có thông tin"; **When** nhận phòng, **Then** yêu cầu bổ sung giấy tờ và số điện thoại còn thiếu (thiếu điện thoại → `VALIDATION_ERROR` nêu `guestPhone`); giá trị đã có không phải nhập lại và không bị ghi đè; Room Move, Check-out, Cancellation vẫn chạy |
| AC-085 | SA+IN | **When** chuyển phòng, trả phòng hoặc hủy booking, **Then** thông tin khách, kênh, số người, ngày, giờ, đơn giá, tổng dự kiến và tiền cọc không đổi, Room Move không tính lại giá, hủy không hoàn cọc |
| AC-086 | SA+IN | **When** sinh bất kỳ payload gửi đi nào (RESERVATION, CHECK_IN, CHECK_OUT, ROOM_MOVE, CANCELLATION), **Then** không chứa giấy tờ, điện thoại, email, cọc, đơn giá, tổng dự kiến, kênh, mã OTA hay số người lớn/trẻ em, `schemaVersion` vẫn `"1.1"`; log ứng dụng không chứa giá trị đầy đủ của giấy tờ, điện thoại, email |
| AC-087 | SA | **When** truy vấn phòng khả dụng cho reservation và cho walk-in, **Then** tập reservation theo REQ-099 còn tập walk-in chỉ `READY` không block và không giữ; cả hai lọc theo chi nhánh, loại phòng, sức chứa và overlap, kèm đơn giá và tổng dự kiến; chi nhánh và loại phòng lấy từ dữ liệu phòng |
| AC-088 | SA | **When** mở popup Reservation, **Then** có năm nhóm và mặc định theo REQ-139; **When** đổi kênh khỏi OTA, **Then** mã OTA bị xóa; **When** không có phòng phù hợp, **Then** hiển thị thông báo rõ; **When** backend trả lỗi, **Then** dữ liệu đã nhập được giữ và không gửi trùng |
| AC-089 | SA | **When** mở popup Walk-in, **Then** CCCD bắt buộc, nguồn cố định, không có OTA/giờ đến, ngày nhận hôm nay chỉ đọc; **When** xem ở 1440 px và 390 px, **Then** hai cột / một cột, không cuộn ngang, header và footer truy cập được |
| AC-090 | SA | **When** mở chi tiết booking, **Then** hiển thị năm nhóm, tài chính gắn nhãn mô phỏng và định dạng VND, giấy tờ che một phần; danh sách Bookings chỉ hiển thị thông tin cốt lõi |
| AC-091 | SA | **Given** database test cô lập chứa booking cũ, **When** áp migration v3.0.0 sau backup, **Then** số booking, sự kiện, lịch sử chuyển phòng, bản ghi nhận về không đổi, `AdultCount = GuestCount`, `ChildCount = 0`, cột mới khác rỗng; **When** khôi phục backup, **Then** dữ liệu trở về như trước migration |

### 7.5 Requirement Traceability

| REQ | FR | Business Rule / Context | AC |
| :--- | :--- | :--- | :--- |
| REQ-001..REQ-007, REQ-098, REQ-113 | FR-01 | §7.1 hai trục trạng thái, brief 2026-12-06 | AC-014, AC-018, AC-021, AC-054, AC-069, AC-072 |
| REQ-008..REQ-014, REQ-086..REQ-089, REQ-099 | FR-02 | GBR-166 (reserve), GBR-039, HD-01, AS-11 | AC-001..AC-004, AC-014, AC-039..AC-041, AC-056, AC-068 |
| REQ-015..REQ-020, REQ-090, REQ-091 | FR-03 | GBR-166, GBR-183, §7.2 A4, HD-01 | AC-005, AC-006, AC-017, AC-039, AC-040, AC-042..AC-044 |
| REQ-021..REQ-023 | FR-04 | §9 UNKNOWN — tiện ích của Simulator, HD-01 | AC-007, AC-008, AC-045 |
| REQ-024..REQ-030 | FR-05 | GBR-167, §7.2 A5, §8 T1 | AC-009, AC-015, AC-017, AC-018 |
| REQ-031..REQ-039, REQ-100..REQ-106 | FR-06 | GBR-168, §7.2 A6/A8, §8 T2, HD-02 | AC-011..AC-013, AC-016, AC-056, AC-059..AC-065, AC-068 |
| REQ-040..REQ-043, REQ-092 | FR-07 | §7.2 A3, §8 T4, HD-01, HD-02 | AC-010, AC-046, AC-067 |
| REQ-044..REQ-047 | FR-08 | §9 booking event history | AC-001, AC-009, AC-010 |
| REQ-048..REQ-053 | FR-09 | §10.1, §10.6, §11.4 | AC-015, AC-016, AC-030 |
| REQ-054..REQ-061, REQ-093..REQ-096, REQ-107 | FR-10 | GBR-043, GBR-183, §7.3, §7.4, HD-02 | AC-018..AC-026, AC-047..AC-051, AC-066 |
| REQ-062..REQ-068 | FR-11 | §11.2, §11.5 | AC-030..AC-034 |
| REQ-069..REQ-074, REQ-108..REQ-111 | FR-12 | §11.1, §11.5, §5.5 | AC-027..AC-029, AC-033, AC-034, AC-057, AC-058, AC-071 |
| REQ-075..REQ-080 | FR-13 | §8 T1/T2, §10.2 | AC-028, AC-029, AC-032 |
| REQ-081..REQ-085, REQ-097, REQ-112 | FR-14 | Human Decision Q-01, DATA-01 | AC-035..AC-038, AC-052, AC-070 |
| REQ-114..REQ-116 | FR-14a | GBR-039, C-23..C-25 | AC-055..AC-058 |
| REQ-117..REQ-128 | FR-15 | HD-04.1..HD-04.4, C-33..C-44 | AC-073..AC-079, AC-084 |
| REQ-129..REQ-132 | FR-15 | HD-04.5, C-37 | AC-080..AC-083 |
| REQ-133, REQ-134 | FR-15 | C-34 | AC-079, AC-087 |
| REQ-135..REQ-137 | FR-15 | HD-04.4, HD-04.6, HD-04.8 | AC-084..AC-086 |
| REQ-138..REQ-142 | FR-15 | brief UI | AC-088..AC-090 |
| REQ-143, NFR-018, NFR-019 | FR-15 | HD-04.7 | AC-074, AC-086, AC-091 |
| NFR-005, NFR-006, NFR-017 | — | Concurrency | AC-053 |

---

## 8. Out of Scope

### 8.1 Ngoài phạm vi sản phẩm

Thanh toán, giá động, quản trị doanh thu, cổng khách hàng, loyalty, quản lý khách hàng chuyên sâu, quản lý tài sản, quản lý vật tư, quản lý nhân sự, phân công cleaning task, stay-over cleaning, deep cleaning, no-show, do not disturb, yêu cầu dọn phòng từ khách, message broker, Kafka, RabbitMQ, microservices, background worker, auto-retry phức tạp, WebSocket, báo cáo sâu, ghi trực tiếp database HotelOps.

### 8.2 Ngoài phạm vi MVP của Simulator

| Hạng mục | Lý do |
| :--- | :--- |
| Extend Stay | Không nằm trong danh sách FR của Human; là sự kiện UNKNOWN trong `CONTEXT.md` §9 |
| Stay-over cleaning | Thuộc nghiệp vụ Housekeeping của HotelOps, không phải nguồn dữ liệu của Simulator |
| No-show | Cần business rule chưa được xác minh |
| Do Not Disturb | Cần business rule chưa được xác minh |
| Guest Cleaning Request | Cần luồng tiếp nhận từ khách, ngoài phạm vi |
| Room Move cho booking `RESERVED` | FR-06 chỉ áp dụng cho khách đang lưu trú (C-07) |
| Quản lý room issue và room block | Thuộc HotelOps; Simulator chỉ nhận cờ trạng thái |
| Tạo Cleaning Task, gán nhân viên, cấp vật tư | Thuộc HotelOps; Simulator không gửi các field này |
| Đăng nhập và phân quyền nhiều người dùng | Assumption AS-03 cho MVP cục bộ |
| Đồng bộ hai chiều tự động theo lịch | Không có background worker (REQ-062) |
| Thanh toán, hóa đơn, hoàn tiền, thuế, voucher, bảng giá động | v3.0.0 chỉ có tài chính mô phỏng mức tối thiểu (REQ-125..REQ-128) |
| Đăng nhập, JWT, phân quyền, CRM, trang đặt phòng cho khách, tích hợp OTA thật, email/SMS, khai báo lưu trú | Ngoài phạm vi brief v3.0.0 |
| Chính sách giường phụ | `guestCount` không được vượt sức chứa (REQ-121) |

---

## 9. Business Rules áp dụng

Simulator chỉ áp dụng rule thuộc quyền sở hữu của nó. Rule Housekeeping thuộc HotelOps được dùng làm điều kiện đầu vào, không được sao chép vào Simulator.

| Rule | Nội dung liên quan | Chủ sở hữu | Áp dụng tại |
| :--- | :--- | :--- | :--- |
| GBR-039 | Phòng mới tạo mặc định `DIRTY`, chưa được coi là sạch | HotelOps | Giá trị khởi tạo phòng mẫu và điều kiện `READY` (REQ-016) |
| GBR-043 | Điều kiện phòng sẵn sàng | HotelOps | REQ-059, REQ-061 |
| GBR-045 | Mỗi phòng chỉ có một cleaning task đang mở | HotelOps | Không triển khai; chỉ ghi nhận là ràng buộc phía HotelOps |
| GBR-052 | Hoàn tất cleaning cần vật tư đã dự trữ | HotelOps | Không triển khai; không gửi vật tư |
| GBR-059 | Người nghiệm thu không được là người làm sạch | HotelOps | Không triển khai; ghi nhận trong Assumption |
| GBR-166 | Reception phải trong ca để reserve | HotelOps | Không mô phỏng session; ghi nhận là thay đổi phía HotelOps |
| GBR-167 | Check-out làm phòng `DIRTY` và tăng turnover | HotelOps và Simulator (mỗi bên tự quản lý) | REQ-025, REQ-026 |
| GBR-168 | Move rời phòng đang có khách làm phòng nguồn `DIRTY` | HotelOps và Simulator | REQ-035 — v2.0.0 Simulator mở rộng thành bốn nhánh `sourceRoomCondition`; nhánh `USED` giữ đúng GBR-168, ba nhánh còn lại là đề xuất contract (H-08) |
| GBR-172 | Số lượng vật tư theo số khách và sức chứa | HotelOps | Không triển khai |
| GBR-173 | Tiêu hao vật tư đúng một lần | HotelOps | Không triển khai |
| GBR-183 | Điều kiện khách có thể nhận phòng | HotelOps | REQ-059, REQ-016, REQ-017 |

---

## 10. Integration Contract (PROPOSED)

> **Toàn bộ mục này là đề xuất cho hợp đồng mới.** Không có endpoint nào dưới đây được khẳng định là đã tồn tại trong HotelOps. `CONTEXT.md` §11.1 ghi rõ chưa có hợp đồng tích hợp.

### 10.1 Phân loại dữ liệu

| Lớp | Nội dung | Trạng thái |
| :--- | :--- | :--- |
| Dữ liệu đã xác minh từ Report | Check-out làm phòng `DIRTY`, tăng turnover; move rời phòng có khách làm phòng nguồn `DIRTY`; danh sách trạng thái phòng; điều kiện `READY` | VERIFIED — dùng làm nền |
| Dữ liệu do Simulator đề xuất | `eventId`, `schemaVersion`, `bookingCode`, `turnoverNo` do Simulator quản lý, mã lỗi, thời điểm | PROPOSED |
| Dữ liệu thuộc Integration Contract mới | Đường dẫn endpoint, header xác thực, cấu trúc payload, mã phản hồi | PROPOSED — cần HotelOps chấp thuận |

### 10.2 Outbound — Simulator gửi sự kiện

```http
POST {hotelOpsBaseUrl}/api/integration/booking-events
Authorization: ApiKey <key>
Content-Type: application/json
Idempotency-Key: <eventId>
```

```json
{
  "schemaVersion": "1.1",
  "eventId": "3f1c9a52-8e4b-4a13-9c2e-6f0f1a7d2b11",
  "eventType": "CHECK_OUT",
  "occurredAt": "2026-12-05T08:30:00Z",
  "branchCode": "HQ",
  "bookingCode": "BK-2026-00042",
  "roomCode": "301",
  "sourceRoomCode": null,
  "targetRoomCode": null,
  "roomStatus": "DIRTY",
  "turnoverNo": 4,
  "sourceRoomCondition": null,
  "reason": null
}
```

`eventType` ∈ `RESERVATION | CHECK_IN | CHECK_OUT | ROOM_MOVE | CANCELLATION`.

**v3.0.0 không đổi payload này.** Số CCCD/hộ chiếu, điện thoại, email, tiền cọc, đơn giá, tổng dự kiến, kênh đặt phòng, mã OTA và số người lớn/trẻ em không bao giờ được gửi (REQ-137); `schemaVersion` vẫn `"1.1"`.

Với `ROOM_MOVE`: `sourceRoomCode`, `targetRoomCode` và `sourceRoomCondition` bắt buộc; `roomCode` bằng `sourceRoomCode`; `roomStatus` là trạng thái phòng nguồn sau chuyển; `reason` là mô tả lý do hoặc `null`. Với sự kiện khác, `sourceRoomCondition` và `reason` là `null`.

| `sourceRoomCondition` | `roomStatus` gửi đi | Ý nghĩa cho HotelOps |
| :--- | :--- | :--- |
| `INSPECTION_REQUIRED` | `INSPECTION` | Phòng nguồn cần nghiệm thu |
| `USED` | `DIRTY` | Phòng nguồn cần làm sạch (GBR-168) |
| `MAINTENANCE_REQUIRED` | `MAINTENANCE` | Phòng nguồn cần bảo trì; `reason` mô tả |
| `UNUSED_CONFIRMED` | `INSPECTION` (Integrated) | Lễ tân xác nhận chưa sử dụng; HotelOps quyết định `READY` |

Simulator không bao giờ gửi `READY` như trạng thái đã xác nhận: ở Integrated, nhánh `UNUSED_CONFIRMED` gửi `INSPECTION`; sự kiện tạo ở Standalone ở `PENDING`, không tự gửi và không gửi lại được (REQ-078). Ở Standalone, `roomStatus` trong lịch sử sự kiện nội bộ phản ánh đúng trạng thái thực tế của phòng nguồn (`READY` hoặc `INSPECTION`); dữ liệu mô phỏng không bao giờ được gửi sang HotelOps thật (HD-03.5).

Ví dụ `ROOM_MOVE`:

```json
{
  "schemaVersion": "1.1",
  "eventId": "7b0d1e2f-3a4b-4c5d-8e9f-0a1b2c3d4e5f",
  "eventType": "ROOM_MOVE",
  "occurredAt": "2026-12-06T09:00:00Z",
  "branchCode": "HCM",
  "bookingCode": "BK-2026-00043",
  "roomCode": "201",
  "sourceRoomCode": "201",
  "targetRoomCode": "301",
  "roomStatus": "MAINTENANCE",
  "turnoverNo": 6,
  "sourceRoomCondition": "MAINTENANCE_REQUIRED",
  "reason": "Vòi sen rò nước"
}
```

Phản hồi:

| Status | Ý nghĩa | Xử lý phía Simulator |
| :--- | :--- | :--- |
| `202` | Đã nhận và xếp hàng xử lý | `ACKNOWLEDGED` |
| `200` với `duplicate = true` | `eventId` đã xử lý | `ACKNOWLEDGED` |
| `400` | Payload không hợp lệ | `FAILED` |
| `401` | Sai hoặc thiếu API key | `FAILED`, không retry tự động |
| `409` | Xung đột trạng thái | `FAILED`, hiển thị lỗi |
| `5xx` / timeout | Lỗi phía HotelOps | `FAILED`, cho phép gửi lại thủ công |

### 10.3 Inbound — HotelOps gửi trạng thái phòng

```http
POST {simulatorBaseUrl}/api/integration/room-status
X-Api-Key: <key>
Content-Type: application/json
```

```json
{
  "schemaVersion": "1.0",
  "eventId": "9c2a41d7-1b0e-4f3a-8b77-2d5d6c1a0f34",
  "occurredAt": "2026-12-05T10:15:00Z",
  "branchCode": "HQ",
  "roomCode": "301",
  "roomStatus": "READY",
  "turnoverNo": 4,
  "cleaningCompleted": true,
  "inspectionResult": "PASSED",
  "blocked": false,
  "hasOpenIssue": false
}
```

`schemaVersion` ∈ `"1.0" | "1.1"` (cùng shape inbound).

`roomStatus` ∈ `DIRTY | CLEANING | INSPECTION | READY | MAINTENANCE | OUT_OF_SERVICE`. `AVAILABLE`, `RESERVED`, `OCCUPIED` bị từ chối `VALIDATION_ERROR`.

`inspectionResult` ∈ `PASSED | FAILED | NOT_APPLICABLE`.

Phản hồi:

| Status | Body | Ý nghĩa |
| :--- | :--- | :--- |
| `200` | `{ "accepted": true, "applied": true }` | Đã cập nhật trạng thái phòng |
| `200` | `{ "accepted": true, "applied": false, "duplicate": true }` | `eventId` đã xử lý |
| `401` | `UNAUTHORIZED` | Sai API key |
| `404` | `ROOM_NOT_FOUND` | `roomCode` không tồn tại |
| `400` | `VALIDATION_ERROR` | Thiếu field, sai kiểu, enum không hợp lệ hoặc `schemaVersion` không thuộc `"1.0"`/`"1.1"` |
| `409` | `STALE_TURNOVER` | `turnoverNo` nhỏ hơn giá trị đang lưu |
| `409` | `STALE_EVENT` | Cùng `turnoverNo` nhưng `occurredAt` cũ hơn cập nhật đã áp dụng |
| `409` | `ROOM_STATE_CONFLICT` | Phòng đang có khách (`OCCUPIED`) |
| `422` | `READY_CONDITION_NOT_MET` | `READY` không thỏa đủ bốn điều kiện |

### 10.4 Thay đổi tối thiểu phía HotelOps

| # | Thay đổi | Mục đích |
| :--- | :--- | :--- |
| H-01 | Thêm endpoint nhận sự kiện đặt phòng và trả phòng | Simulator có nơi gửi dữ liệu |
| H-02 | Thêm cơ chế phát trạng thái phòng sau khi nghiệm thu đạt | Simulator nhận được `READY` |
| H-03 | Xác thực bằng API key hoặc cơ chế tương đương cho hai chiều | SEC-01, SEC-02 |
| H-04 | Ánh xạ `roomCode` và `branchCode` sang khóa nội bộ | Tránh chia sẻ khóa nội bộ |
| H-05 | Xử lý idempotency theo `eventId` | Không tạo cleaning task trùng |
| H-06 | Trả mã lỗi theo bảng phản hồi ở §10.2 và §10.3 | Simulator phân biệt thành công và thất bại |
| H-07 | Nhận và phát `MAINTENANCE`; chấp nhận `schemaVersion = "1.1"` | Đồng bộ trạng thái bảo trì |
| H-08 | Xử lý `sourceRoomCondition` và `reason` của `ROOM_MOVE` theo bảng §10.2 | Phân biệt bốn nhánh phòng nguồn |

Không yêu cầu thay đổi schema nghiệp vụ, không yêu cầu xóa dữ liệu, không yêu cầu Simulator ghi vào database HotelOps.

---

## 11. Adversarial Quality Pass

### 11.1 Pre-mortem

| # | Failure scenario | Impact | Disposition |
| :--- | :--- | :--- | :--- |
| P-01 | Người vận hành bấm trả phòng hai lần do mạng chậm | Hai sự kiện, hai cleaning task, turnover nhảy hai bậc | **Clarified rule**: REQ-029 idempotent theo trạng thái booking; REQ-068 idempotent theo `eventId` |
| P-02 | HotelOps gửi lại trạng thái cũ sau khi đã gửi `READY` | Phòng bị đẩy về `DIRTY` sau khi đã sạch | **Clarified rule**: REQ-057 từ chối `turnoverNo` nhỏ hơn |
| P-03 | Simulator tự đánh dấu `READY` khi thấy dữ liệu cleaning hoàn tất | Phòng chưa nghiệm thu vẫn nhận khách | **Clarified rule**: REQ-061 và REQ-059 chặn |
| P-04 | Phòng bị block nhưng vẫn nhận khách do chỉ kiểm tra `roomStatus` | Khách vào phòng không an toàn | **Clarified rule**: REQ-017 kiểm tra `isBlocked` độc lập |
| P-05 | Reset trong Integrated Mode tạo lại phòng `READY` | Bỏ qua kiểm tra sẵn sàng | **Clarified rule**: REQ-085 |
| P-06 | Reservation tương lai đặt phòng về `RESERVED` | Phòng đang trống bị khóa sai | **Approved assumption**: AS-02, REQ-013; v1.0.3 bổ sung REQ-086, REQ-087, REQ-092 |
| P-07 | Hai hệ thống đếm turnover lệch nhau | Stale check từ chối nhầm hoặc bỏ sót | **Approved assumption**: AS-01, REQ-057; ghi nhận rủi ro còn lại RR-02 |
| P-08 | API key lọt vào log hoặc JSON hiển thị | Lộ bí mật tích hợp | **Clarified rule**: NFR-007, REQ-063 |

### 11.2 Domain walkthrough

| Khía cạnh | Kết quả | Disposition |
| :--- | :--- | :--- |
| Normal flow | Đặt → nhận → trả → bẩn → làm sạch → nghiệm thu → `READY` → nhận khách mới | Được mô tả đủ bởi FR-02, FR-03, FR-05, FR-09, FR-10 |
| Error flow | Phòng không đủ điều kiện, lỗi kết nối, lỗi validation, lỗi trùng | §6 và các REQ `Unwanted` |
| Boundary / state transition | Chỉ chấp nhận chuyển trạng thái trong tập đã xác minh | §5.1; không thêm giá trị |
| Actor / authorization | Một vai trò vận hành; API key cho hệ thống ngoài | §2, REQ-054, REQ-063; rủi ro RR-01 |
| Duplicate / concurrency | Idempotent theo `eventId` và theo trạng thái; ràng buộc overlap | REQ-010, REQ-020, REQ-029, REQ-039, REQ-056, REQ-068, NFR-005, NFR-006 |
| Data lifecycle | Reset chỉ tác động database Simulator; không gửi lệnh xóa sang HotelOps | REQ-081..REQ-085, NFR-009 |

### 11.3 Rủi ro còn lại

| ID | Rủi ro | Mức | Biện pháp |
| :--- | :--- | :--- | :--- |
| RR-01 | MVP không có xác thực người dùng Simulator | Trung bình | Chỉ chạy cục bộ; bổ sung xác thực trước khi mở truy cập mạng |
| RR-02 | Hai hệ thống có thể lệch `turnover_no` | Trung bình | Theo dõi qua màn hình Integration Data; xử lý khi phát sinh lệch thực tế |
| RR-03 | Integration Contract chưa được HotelOps chấp thuận | Cao | Chặn mọi AC `[IN]`; cần Human và phía HotelOps phê duyệt trước khi triển khai thật |
| RR-04 | Chưa có exact verification command | Trung bình | Chặn `/sdd-plan`; bổ sung sau khi scaffold solution |
| RR-05 | Business rule Housekeeping chỉ mô phỏng ở mức điều kiện đầu vào | Thấp | Ghi rõ trong §9; không sao chép nghiệp vụ HotelOps |
| RR-06 | `MAINTENANCE` và `sourceRoomCondition` không có trong mô hình HotelOps hiện tại | Cao | H-07, H-08 PROPOSED; AC [IN] liên quan giữ BLOCKED tới khi HotelOps chấp thuận |
| RR-07 | Migration dữ liệu `AVAILABLE` → `DIRTY` không đảo ngược tự động | Trung bình | Backup bắt buộc trước migration; rollback bằng restore (§5.4) |
| RR-08 | Client cũ gọi chuyển phòng không có `sourceRoomCondition` bị từ chối 400 | Thấp | Breaking change có chủ ý (HD-02 Q3); frontend cập nhật cùng phiên bản |
| RR-09 | Client cũ tạo reservation/walk-in chỉ với `guestCount`, không có điện thoại/`adultCount` bị từ chối 400 | Thấp | Breaking change có chủ ý (AS-15); frontend, test và E2E cập nhật cùng phiên bản |
| RR-10 | Dữ liệu cá nhân (giấy tờ, điện thoại, email) lưu rõ trong database cục bộ | Trung bình | Chỉ chạy cục bộ (RR-01); không log, không gửi HotelOps, che một phần trên giao diện; chỉ dùng dữ liệu giả cho test và ảnh chụp |
| RR-11 | Migration thêm cột vào bảng có dữ liệu thật | Trung bình | Diễn tập trên DB cô lập, Human Migration Gate, backup `COPY_ONLY` + `CHECKSUM`, rollback bằng restore (§5.7) |

---

## 12. Feature Lock

- **Locked scope**: ba màn hình chính (Room Board, Bookings, Integration Data) cùng Settings/Reset; năm sự kiện nghiệp vụ Reservation, Check-in, Walk-in, Check-out, Room Move, Cancellation; trao đổi hai chiều REST với HotelOps; hai chế độ Standalone và Integrated; reset dữ liệu mô phỏng.
- **Locked scope bổ sung v2.0.0**: trạng thái `MAINTENANCE`, bỏ `AVAILABLE`, Room Move bốn nhánh `sourceRoomCondition`, payload schema `1.1`; không thêm màn hình.
- **Locked scope bổ sung v3.0.0**: thông tin khách, kênh đặt phòng, số người lớn/trẻ em, giờ dự kiến, tài chính mô phỏng (đơn giá theo cấu hình, tổng dự kiến, cọc), giấy tờ bắt buộc khi nhận phòng và walk-in, truy vấn phòng khả dụng, popup Reservation/Walk-in và chi tiết booking theo nhóm; không thêm màn hình, không thêm bảng, không đổi payload tích hợp.
- **Deferred work**: Early Check-in, Extend Stay, Stay-over, No-show, Do Not Disturb, Guest Cleaning Request, room move cho booking `RESERVED`, quản lý room issue và room block, tạo Cleaning Task và phân công, xác thực nhiều người dùng, đồng bộ theo lịch, maintenance task/checklist/tài sản/nhân sự, tự gửi sự kiện `PENDING` của Standalone (I-06).
- **Known Issues (không sửa trong v2.0.0)**: I-06, I-08, I-15, I-16, I-17 (`sourceTurnoverNo` chưa lưu trong lịch sử), I-29 deferred theo brief; các mục I-03..I-05, I-07, I-09..I-11, I-13, I-14, I-18..I-23, I-27 giữ là Known Issue trong `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` §11. I-01, I-02 được giải quyết bằng việc bỏ `AVAILABLE`; I-10 được hợp thức hóa bởi §5.5; I-12 bởi REQ-042; I-24, I-25, I-26, I-28 bởi REQ-099, REQ-113, REQ-112, REQ-106.
- **Change path**: `/sdd-update --feature=booking-simulator --artifact=spec --bump=<patch|minor|major> --reason="..."`
- **Lock boundary**: chỉ khóa phạm vi feature này. Không khóa công việc khác của dự án.

---

## 13. Changelog

| Version | Ngày | Thay đổi |
| :--- | :--- | :--- |
| `1.0.0` | 2026-12-05 | Bản Spec đầu tiên từ `CONTEXT.md` đã APPROVED. 85 functional requirement, 16 NFR, 38 acceptance criteria, 14 clarification disposition, 5 approved assumption, 5 residual risk |
| `1.0.1` | 2026-12-05 | Lint pass: chuyển REQ-069, REQ-070, REQ-071 từ `Optional` (`WHERE`) sang `State-driven` (`WHILE`) vì chế độ `STANDALONE`/`INTEGRATED` là trạng thái runtime, không phải feature-inclusion. Bổ sung pattern EARS còn thiếu. Không đổi hành vi, không đổi số hiệu requirement |
| `1.0.2` | 2026-12-05 | Scope control: đổi tên màn hình "Housekeeping Data" thành "Integration Data" (FR-13, Feature Lock, traceability, Actor, RR-02) để không ngụ ý Simulator có module Housekeeping; thay "bản ghi dữ liệu Housekeeping" bằng "bản ghi trao đổi" tại REQ-019, REQ-027, REQ-037 và AC-015, AC-016, AC-028, loại bản ghi trùng lặp không có nghiệp vụ riêng; REQ-043 và AC-010 phát biểu lại bằng hành vi kiểm chứng được (cancellation không chuyển phòng sang `DIRTY`). Không thêm hoặc xóa requirement, không đổi số hiệu REQ/AC, không đổi phạm vi nghiệp vụ |
| `1.0.3` | 2026-12-06 | Post-implementation fix theo Human Decision HD-01 (brief review 2026-12-06): giải quyết mâu thuẫn reservation/check-in. Sửa REQ-013, REQ-015, REQ-016, REQ-022, REQ-042, REQ-043, REQ-055, REQ-085, NFR-011; thêm REQ-086..REQ-097 và NFR-017; sửa AC-005, AC-006, AC-014, AC-035..AC-038; thêm AC-039..AC-053; thêm mã lỗi `CHECK_IN_DATE_INVALID`, `ROOM_STATE_CONFLICT`, `STALE_EVENT`, `RESET_NOT_ALLOWED`, `CONCURRENCY_CONFLICT`; bổ sung phản hồi inbound §10.3; thêm Early Check-in vào Deferred work. Không thêm màn hình, không đổi technology stack, không đổi shape payload §10. AS-06..AS-10 là đề xuất chờ Human xác nhận |
| `3.0.0` | 2026-12-06 | **Breaking.** Booking Information Enhancement: đảo ngược REQ-014 và §1.3 (cho phép tài chính mô phỏng tối thiểu); thêm thông tin khách, `bookingChannel`, `adultCount`/`childCount`, giờ dự kiến, đơn giá theo cấu hình, tổng dự kiến, tiền cọc mô phỏng, `actualCheckInAt`; giấy tờ bắt buộc cho walk-in và mọi đường nhận phòng; truy vấn phòng khả dụng; xử lý booking cũ không dữ liệu giả; payload tích hợp không đổi. Sửa REQ-008, REQ-012, REQ-014, REQ-015, REQ-021, REQ-045, REQ-049, REQ-099; thêm REQ-117..REQ-143, NFR-018, NFR-019; thêm AC-073..AC-091; thêm mã lỗi `GUEST_ID_REQUIRED`, `ROOM_RATE_NOT_CONFIGURED`; thêm §5.6, §5.7, HD-04, C-33..C-45, AS-12..AS-18, RR-09..RR-11. Tổng: 143 REQ, 19 NFR, 91 AC. Không thêm màn hình, không đổi stack. HD-04 do Human cung cấp |
| `3.0.1` | 2026-12-06 | Patch theo HD-06: nhận phòng cho booking cũ có thể bổ sung số điện thoại còn thiếu cùng giấy tờ (REQ-131, REQ-132, REQ-136, AC-082, AC-084). Không thêm REQ/AC, không đổi schema, payload hay mã lỗi |
| `2.0.0` | 2026-12-06 | **Breaking.** Bỏ `AVAILABLE`, thêm `MAINTENANCE` (tám trạng thái); migration `AVAILABLE` → `DIRTY` có backup; Room Move bốn nhánh `sourceRoomCondition` bắt buộc; payload outbound `schemaVersion = "1.1"` thêm `sourceRoomCondition`, `reason`; inbound nhận `"1.0"`/`"1.1"` và `MAINTENANCE`; I-12 hủy reservation giữ phòng bị block; ghi HD-03 (AS-11 approved, điều kiện migration/simulation, làm rõ I-12 và payload). Sửa REQ-016, REQ-022, REQ-031, REQ-033, REQ-035, REQ-038, REQ-042, REQ-070, REQ-089, REQ-096; thêm REQ-098..REQ-116; sửa AC-006, AC-011, AC-041, AC-046, AC-051; thêm AC-054..AC-072; thêm §5.4, §5.5, H-07, H-08, RR-06..RR-08. Tổng: 116 REQ, 17 NFR, 72 AC. Không thêm màn hình, không đổi stack. HD-02, HD-03 do Human cung cấp |

---

## Change Impact Record

- Changed intent, requirement, architecture, or task assumption: booking có thêm thông tin khách (điện thoại, email, giấy tờ), kênh đặt phòng và mã OTA, `adultCount`/`childCount`, giờ đến/trả dự kiến và tài chính mô phỏng (đơn giá theo cấu hình loại phòng, tổng dự kiến, cọc); REQ-014 và §1.3 của v2.0.0 bị đảo ngược có chủ ý; walk-in và mọi đường nhận phòng yêu cầu giấy tờ; thêm truy vấn chi nhánh/loại phòng/phòng khả dụng; popup Reservation/Walk-in và chi tiết booking được thiết kế lại; booking cũ giữ nguyên, không có dữ liệu giả. Không đổi actor, technology stack, số màn hình hay payload tích hợp.
- Feature Lock boundary affected: Locked scope mở rộng có kiểm soát (§12). Không thêm Deferred work mới ngoài Out of Scope §8.2.
- Material state-change classification: DB schema (13 cột mới trên `Bookings`), data migration (backfill `AdultCount`/`ChildCount`), public API contract (request reservation/walk-in/check-in và response booking, thêm truy vấn khả dụng, hai mã lỗi mới), booking state transition (walk-in và check-in), dữ liệu cá nhân (giấy tờ, điện thoại, email), business state (`BookingSimulatorDB`).
- Downstream artifacts invalidated: `PLAN.md` (Booking entity, EF configuration, migration, config đơn giá, CreateReservation/WalkIn/CheckIn handler, truy vấn khả dụng, contract, mapper, logging, frontend BookingFormModal/BookingDetailDrawer/BookingsPage/RoomBoardPage/api-client/labels); `TASKS.md` (thêm task mới từ T032, không làm lại T001..T031); test backend (reservation, walk-in, check-in, legacy, outbound, migration) và frontend (unit, E2E trên DB cô lập); `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`; `.sdd/README.md`.
- Required trace, test, and sync actions: sau khi Spec được duyệt chạy `/sdd-update --feature=booking-simulator --artifact=plan --bump=major` rồi `/sdd-update --feature=booking-simulator --artifact=tasks`; cập nhật `@ears` cho REQ sửa/mới; Human Migration Gate trước khi áp migration lên `BookingSimulatorDB`; chín exact command của `.sdd/architecture-profile.md`; `/sdd-trace --feature=booking-simulator`; `/sdd-sync`.
- Review follow-up: Human Final Review của `tranc (Project Owner)` cho `SPEC.md` v3.0.0 (HD-04 đã ghi nhận; AS-12..AS-18 cần xác nhận); downstream execution bị chặn tới khi có `APPROVED`.

---

## 14. AI Agent Recommendation

### Scope

`SPEC.md` v3.0.0 (major từ v2.0.0) cho feature `booking-simulator`. Thay đổi giới hạn ở FR-02, FR-03, FR-04, FR-08, FR-09, FR-15 mới, NFR-018, NFR-019, §1.3, §5.2, §5.3, §5.6, §5.7, §6.2, §7.4b, §8, §10.2, §11.3, §12. Recommendation v2.0.0 đã bị thay thế.

### Recommendation

Đề nghị Human reviewer phê duyệt v3.0.0. HD-04 và HD-05 là quyết định Human; Agent chỉ chuyển thành EARS. Trạng thái đề xuất: **`PENDING HUMAN REVIEW`**.

### Evidence

- `Booking` hiện chỉ có `GuestName`, `GuestCount`, ngày, `Source`, `Note`; `Create(...)` và các request `CreateReservationRequest`/`WalkInRequest` chỉ nhận các trường đó.
- `CheckInHandler`, `WalkInHandler`, `CreateReservationHandler` chạy trong `ExecuteSerializableAsync`; walk-in đã tạo booking và nhận phòng trong một transaction nên có thể giữ nguyên tính nguyên tử.
- Payload `OutboundEventFactory` hiện không chứa dữ liệu khách; thêm cột vào `Bookings` không làm thay đổi payload nếu factory không đọc các trường mới.
- Seed có loại phòng `STD`, `SUP`, `DLX` khớp ví dụ đơn giá của brief.
- Không có `actualCheckInAt` riêng trong entity (mã dùng `UpdatedAt`).

### Risks and assumptions

| ID | Assumption | Ảnh hưởng nếu Human không chấp nhận |
| :--- | :--- | :--- |
| AS-12 | Giới hạn: tên ≤ 120 (khớp cột hiện có, không đổi kiểu cột); điện thoại 7..15 chữ số, ≤ 20 ký tự; email ≤ 254; giấy tờ 6..30 ký tự chữ và số; mã OTA ≤ 50; ghi chú ≤ 500 | Đổi hằng số và AC-074 |
| AS-13 | Thêm cột `actualCheckInAt`; booking cũ để trống | Dùng `UpdatedAt` làm thời điểm nhận phòng (kém chính xác) |
| AS-14 | Thêm mã lỗi `GUEST_ID_REQUIRED` (400) và `ROOM_RATE_NOT_CONFIGURED` (422) | Dùng `VALIDATION_ERROR` cho cả hai |
| AS-15 | `adultCount` bắt buộc; client chỉ gửi `guestCount` bị từ chối | Cho phép `adultCount = guestCount` khi thiếu (lỏng hơn, che lỗi client) |
| AS-16 | Mã OTA gửi kèm kênh không phải OTA bị từ chối | Backend lặng lẽ xóa mã |
| AS-17 | Walk-in nhập ngày trả (mặc định ngày mai) và giờ trả (mặc định 12:00) | Cố định ở một đêm |
| AS-18 | Che một phần số giấy tờ ở chi tiết booking và không hiển thị ở danh sách | Hiển thị đầy đủ ở chi tiết |

Rủi ro còn lại: RR-09..RR-11 (§11.3). AC `[IN]` (AC-022, AC-023, AC-030..AC-033) giữ `BLOCKED` tới khi có HotelOps thật. Không truy cập HotelOps2 hoặc database HotelOps.

### Alternatives considered

| Phương án | Lý do không chọn |
| :--- | :--- |
| Bảng `Guests` riêng | Trái brief: không CRM, không bảng mới |
| Lưu đơn giá chỉ ở bảng giá và tính khi hiển thị | Trái HD-04.4: phải lưu đơn giá áp dụng trên booking |
| Hard-code đơn giá ở frontend | Trái brief: backend là nguồn tính |
| Tự bổ sung giấy tờ giả cho booking cũ | Trái HD-04.6 |
| Thêm thông tin khách vào payload tích hợp | Trái HD-04.8 |

### Required human decision

Phê duyệt hoặc yêu cầu chỉnh sửa `SPEC.md` v3.0.0 (đã gồm HD-04). Ghi quyết định bằng:

```text
/sdd-review --feature=booking-simulator --artifact=spec --status=APPROVED --decision="<quyết định>" --reviewer="tranc (Project Owner)" --follow-up="/sdd-update --feature=booking-simulator --artifact=plan --bump=major --reason=\"Align plan with SPEC 3.0.0\""
```

---

## 15. Human Final Review

- **Status**: APPROVED
- **Decision**: Approve SPEC v3.0.0 (Booking Information Enhancement). Xác nhận AS-12..AS-18 (HD-05); lint đạt, không có mâu thuẫn nghiệp vụ. Chưa áp dụng migration lên `BookingSimulatorDB`; AC `[IN]` vẫn BLOCKED.
- **Reviewer**: tranc (Project Owner)
- **Reviewed at**: 2026-12-06T10:30:00+07:00
- **Follow-up**: /sdd-update --feature=booking-simulator --artifact=plan --bump=major --reason="Align plan with SPEC 3.0.0"
- **Lịch sử**: v2.0.0 được `tranc (Project Owner)` APPROVED lúc 2026-12-06T08:57:44+07:00; v1.0.3 APPROVED lúc 2026-12-06T02:10:12+07:00; v1.0.2 APPROVED lúc 2026-12-05T23:28:32+07:00. Các bản duyệt đó không áp dụng cho v3.0.0.
