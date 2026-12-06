# SPEC — Lightweight Booking Simulator

| Trường | Giá trị |
| :--- | :--- |
| Feature slug | `booking-simulator` |
| Artifact | `SPEC.md` |
| Version | `1.0.3` |
| Status | `APPROVED & LOCKED` |
| Ngôn ngữ artifact | Tiếng Việt; mã trạng thái, mã lỗi, tên field và định danh kỹ thuật giữ tiếng Anh |
| Context nguồn | `.sdd/features/booking-simulator/CONTEXT.md` — `Status: APPROVED`, reviewer `tranc (Project Owner)`, 2026-12-05 |
| Methodology Profile | `DETAILED`; risk posture `elevated`; decision owner: Human project owner (`solo`). Kế thừa từ Context, không đổi level |
| High-risk review route | Adversarial pre-mortem + domain walkthrough bắt buộc; Human Final Review của Project Owner trước khi lock |
| Architecture Profile | `.sdd/architecture-profile.md` v1.1.0 — binding chọn theo Human Decision 2026-12-05: ASP.NET Core Web API + C#, React + TypeScript, Microsoft SQL Server, REST hai chiều |
| Verification command | Chưa có exact command vì chưa scaffold solution — là planning blocker cho `/sdd-plan`, không phải blocker của Spec |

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

Không phải hệ thống bán phòng, không có giá, thanh toán, doanh thu, CRM, loyalty, POS, kế toán, nhân sự, quản lý vật tư, báo cáo sâu, ứng dụng di động native hay dự báo AI. Không tự động hóa nghiệp vụ Housekeeping của HotelOps.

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

### 3.2 FR-02 — Reservation

**REQ-008** — *Event-driven*

> **WHEN** người vận hành gửi một reservation có mã phòng, tên khách, số khách, ngày nhận dự kiến và ngày trả dự kiến hợp lệ, **the Booking Simulator SHALL** tạo booking ở trạng thái `RESERVED`, sinh mã booking duy nhất và trả về mã đó trong kết quả.

**REQ-009** — *Unwanted*

> **IF** ngày trả dự kiến không sau ngày nhận dự kiến, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `INVALID_DATE_RANGE` và không tạo booking.

**REQ-010** — *Unwanted*

> **IF** khoảng thời gian của reservation giao với khoảng thời gian của một booking đang `RESERVED` hoặc `IN_HOUSE` trên cùng phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_OVERLAP` và không tạo booking.

**REQ-011** — *Unwanted*

> **IF** số khách lớn hơn sức chứa của phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_COUNT_EXCEEDS_CAPACITY` và không tạo booking.

**REQ-012** — *Unwanted*

> **IF** số khách nhỏ hơn 1 hoặc không phải số nguyên, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking.

**REQ-013** — *Event-driven*

> **WHEN** reservation được tạo có ngày nhận dự kiến sau ngày nghiệp vụ hiện tại theo múi giờ `Asia/Ho_Chi_Minh`, **the Booking Simulator SHALL** giữ nguyên trạng thái phòng và liên kết giữ phòng hiện tại, và chỉ đánh dấu booking là sắp tới.

**REQ-014** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu và xử lý booking mà không có trường giá, tiền cọc, hình thức thanh toán hoặc kênh bán.

**REQ-086** — *Event-driven*

> **WHEN** reservation được tạo có ngày nhận dự kiến bằng ngày nghiệp vụ hiện tại và phòng đang `READY`, không bị block và không giữ cho booking nào khác, **the Booking Simulator SHALL** chuyển phòng sang `RESERVED` và ghi booking đó là reservation đang giữ phòng.

**REQ-087** — *Unwanted*

> **IF** reservation có ngày nhận dự kiến bằng ngày nghiệp vụ hiện tại nhưng phòng không ở `READY` hoặc đang giữ cho booking khác, **THEN the Booking Simulator SHALL** vẫn tạo booking `RESERVED` khi các điều kiện REQ-009..REQ-012 và REQ-088..REQ-089 đạt, giữ nguyên trạng thái phòng và không ghi booking đó là reservation đang giữ phòng.

**REQ-088** — *Unwanted*

> **IF** ngày nhận dự kiến trước ngày nghiệp vụ hiện tại, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `INVALID_DATE_RANGE` và không tạo booking. *(AS-06)*

**REQ-089** — *Unwanted*

> **IF** phòng đang bị block hoặc ở trạng thái `OUT_OF_SERVICE` tại thời điểm tạo reservation, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_BLOCKED` và không tạo booking. *(AS-06 — hợp thức hóa hành vi đã triển khai)*

### 3.3 FR-03 — Check-in

**REQ-015** — *Event-driven*

> **WHEN** người vận hành nhận phòng cho một booking `RESERVED` trên chính phòng của booking đó và mọi điều kiện REQ-016, REQ-017, REQ-090, REQ-091 đều đạt, **the Booking Simulator SHALL** chuyển booking sang `IN_HOUSE`, chuyển trạng thái phòng sang `OCCUPIED`, ghi booking đó là booking đang ở phòng và ghi thời điểm nhận phòng thực tế.

**REQ-016** — *Unwanted*

> **IF** tại thời điểm nhận phòng, phòng không ở `READY` và cũng không ở `RESERVED` do chính booking đó giữ — gồm `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, `OCCUPIED` hoặc `RESERVED` đang giữ cho booking khác — **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_NOT_READY` và giữ nguyên booking cùng trạng thái phòng.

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

> **WHEN** người vận hành gửi walk-in với mã phòng, tên khách, số khách và ngày trả dự kiến hợp lệ, **the Booking Simulator SHALL** tạo booking và thực hiện nhận phòng trong cùng một transaction.

**REQ-022** — *Unwanted*

> **IF** bất kỳ điều kiện nhận phòng nào không đạt — phòng không ở `READY` (kể cả `RESERVED` đang giữ cho booking khác), phòng bị block, ngày trả không sau ngày nghiệp vụ hiện tại, số khách vượt sức chứa hoặc khoảng lưu trú giao với booking `RESERVED`/`IN_HOUSE` khác — **THEN the Booking Simulator SHALL** không tạo booking, không tạo sự kiện và trả mã lỗi tương ứng của điều kiện không đạt.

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

> **WHEN** người vận hành chuyển một booking `IN_HOUSE` sang phòng đích đủ điều kiện, **the Booking Simulator SHALL** cập nhật booking sang phòng đích và giữ booking ở trạng thái `IN_HOUSE`.

**REQ-032** — *Unwanted*

> **IF** sức chứa của phòng đích nhỏ hơn số khách của booking, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_COUNT_EXCEEDS_CAPACITY` và giữ nguyên phòng hiện tại.

**REQ-033** — *Unwanted*

> **IF** phòng đích không ở trạng thái `READY` hoặc đang bị block, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_NOT_READY` hoặc `ROOM_BLOCKED` và giữ nguyên phòng hiện tại.

**REQ-034** — *Unwanted*

> **IF** phòng đích có booking `RESERVED` hoặc `IN_HOUSE` giao với thời gian lưu trú của booking đang chuyển, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_OVERLAP` và giữ nguyên phòng hiện tại.

**REQ-035** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** chuyển phòng nguồn sang `DIRTY` và tăng `turnover_no` của phòng nguồn đúng một lần.

**REQ-036** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** chuyển phòng đích sang `OCCUPIED`.

**REQ-037** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** tạo đúng một bản ghi trao đổi theo hướng gửi đi cho sự kiện `ROOM_MOVE` chứa mã phòng nguồn và mã phòng đích, để HotelOps nhận biết phòng nguồn cần được xử lý.

**REQ-038** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** ghi một bản ghi lịch sử chuyển phòng gồm phòng nguồn, phòng đích, thời điểm và số turnover của phòng nguồn.

**REQ-039** — *Unwanted*

> **IF** yêu cầu chuyển phòng được gửi lặp lại với cùng booking và cùng phòng đích trong khi booking đã ở phòng đích, **THEN the Booking Simulator SHALL** trả kết quả idempotent, không tăng `turnover_no` và không tạo sự kiện mới.

### 3.7 FR-07 — Cancellation

**REQ-040** — *Event-driven*

> **WHEN** người vận hành hủy một booking `RESERVED`, **the Booking Simulator SHALL** chuyển booking sang `CANCELLED` và ghi thời điểm hủy.

**REQ-041** — *Unwanted*

> **IF** booking không ở trạng thái `RESERVED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_STATUS_INVALID` và không thay đổi dữ liệu.

**REQ-042** — *Event-driven*

> **WHEN** booking bị hủy là reservation đang giữ phòng — phòng ở `RESERVED`, không bị block và booking đang giữ phòng chính là booking bị hủy — **the Booking Simulator SHALL** chuyển phòng về `READY` và xóa liên kết giữ phòng.

**REQ-043** — *Ubiquitous*

> **The Booking Simulator SHALL** giải phóng khoảng thời gian đã đặt khi hủy, không chuyển phòng sang `DIRTY` và không tăng `turnoverNo` cho cancellation.

**REQ-092** — *Unwanted*

> **IF** booking bị hủy không phải reservation đang giữ phòng, **THEN the Booking Simulator SHALL** giữ nguyên trạng thái phòng, cờ block và liên kết giữ phòng hiện có; phòng `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, phòng bị block hoặc phòng `RESERVED` đang giữ cho booking khác không được chuyển sang `READY`.

### 3.8 FR-08 — Booking Management

**REQ-044** — *Event-driven*

> **WHEN** người vận hành tìm kiếm hoặc lọc booking theo mã, tên khách, phòng hoặc trạng thái, **the Booking Simulator SHALL** trả danh sách booking thỏa điều kiện kèm trạng thái hiện tại.

**REQ-045** — *Event-driven*

> **WHEN** người vận hành mở chi tiết một booking, **the Booking Simulator SHALL** hiển thị dữ liệu booking và lịch sử nhận phòng, trả phòng, hủy và chuyển phòng theo thứ tự thời gian.

**REQ-046** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ cho phép thao tác hợp lệ với trạng thái hiện tại của booking và của phòng liên quan.

**REQ-047** — *Unwanted*

> **IF** mã booking không tồn tại, **THEN the Booking Simulator SHALL** trả mã lỗi `BOOKING_NOT_FOUND` với HTTP status 404 và không hiển thị dữ liệu rỗng như thể tìm thấy.

### 3.9 FR-09 — Cung cấp dữ liệu cho HotelOps

**REQ-048** — *Event-driven*

> **WHEN** một sự kiện nghiệp vụ Reservation, Check-in, Check-out, Room Move hoặc Cancellation hoàn tất, **the Booking Simulator SHALL** tạo một bản ghi trao đổi theo hướng gửi đi với `eventId` duy nhất.

**REQ-049** — *Ubiquitous*

> **The Booking Simulator SHALL** đưa vào payload gửi đi tối thiểu các field: `eventId`, `eventType`, `occurredAt`, `branchCode`, `bookingCode`, `roomCode`, `roomStatus`, `turnoverNo` và `schemaVersion`.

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

> **IF** payload nhận về có `schemaVersion` khác `"1.0"`, thiếu field bắt buộc, sai kiểu dữ liệu hoặc giá trị enum không thuộc danh sách §10.3 (kể cả giá trị dạng số), **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và HTTP status 400, không thay đổi dữ liệu.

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

> **WHILE** chế độ `STANDALONE` đang được chọn, **the Booking Simulator SHALL** cho phép mô phỏng trạng thái trả về của HotelOps, gồm `CLEANING`, `INSPECTION` và `READY`, và đánh dấu mọi bản ghi phát sinh là `SIMULATED`.

**REQ-071** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** gửi sự kiện đến địa chỉ REST đã cấu hình và nhận trạng thái phòng qua endpoint tích hợp.

**REQ-072** — *Unwanted*

> **IF** HotelOps không phản hồi hoặc trả lỗi trong Integrated Mode, **THEN the Booking Simulator SHALL** hiển thị lỗi kết nối rõ ràng, giữ trạng thái nghiệp vụ cục bộ và không hiển thị như thể trao đổi thành công.

**REQ-073** — *Unwanted*

> **IF** một phản hồi mô phỏng được gửi trong Integrated Mode, **THEN the Booking Simulator SHALL** từ chối áp dụng phản hồi đó vào trạng thái phòng thật.

**REQ-074** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị nhãn phân biệt rõ dữ liệu `SIMULATED` và dữ liệu `HOTELOPS`, và không dùng kết quả mô phỏng làm bằng chứng tích hợp thật.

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

### 3.15 Tổng hợp requirement

| Nhóm | FR | REQ |
| :--- | :--- | :--- |
| Room Master / Room Board | FR-01 | REQ-001 .. REQ-007 |
| Reservation | FR-02 | REQ-008 .. REQ-014, REQ-086 .. REQ-089 |
| Check-in | FR-03 | REQ-015 .. REQ-020, REQ-090, REQ-091 |
| Walk-in | FR-04 | REQ-021 .. REQ-023 |
| Check-out | FR-05 | REQ-024 .. REQ-030 |
| Room Move | FR-06 | REQ-031 .. REQ-039 |
| Cancellation | FR-07 | REQ-040 .. REQ-043, REQ-092 |
| Booking Management | FR-08 | REQ-044 .. REQ-047 |
| Cung cấp dữ liệu | FR-09 | REQ-048 .. REQ-053 |
| Nhận trạng thái | FR-10 | REQ-054 .. REQ-061, REQ-093 .. REQ-096 |
| Trao đổi hai chiều | FR-11 | REQ-062 .. REQ-068 |
| Standalone / Integrated | FR-12 | REQ-069 .. REQ-074 |
| Dữ liệu tích hợp (Integration Data) | FR-13 | REQ-075 .. REQ-080 |
| Reset Simulation | FR-14 | REQ-081 .. REQ-085, REQ-097 |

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

---

## 5. Data Model

Mô hình dưới đây là **mô hình logic**. Spec không thiết kế schema vật lý, kiểu dữ liệu SQL, index hay migration; các phần đó thuộc `/sdd-plan` sau khi binding được approve.

### 5.1 Từ vựng trạng thái

**Booking Status** (do Simulator sở hữu): `RESERVED`, `IN_HOUSE`, `CHECKED_OUT`, `CANCELLED`.

**Room Operational Status** (giá trị đã xác minh trong `CONTEXT.md` §7.1 và danh sách nhận về của FR-10):

| Giá trị | Nguồn | Ghi chú |
| :--- | :--- | :--- |
| `AVAILABLE` | VERIFIED — `rooms.operational_status` | Trạng thái khởi tạo theo nghĩa vận hành |
| `RESERVED` | VERIFIED — `rooms.operational_status` | Có reservation đang giữ phòng |
| `OCCUPIED` | VERIFIED — `rooms.operational_status` | Đang có khách |
| `DIRTY` | VERIFIED — `rooms.operational_status`, giá trị mặc định | Cần làm sạch |
| `CLEANING` | VERIFIED — có trong schema | Đang làm sạch |
| `INSPECTION` | VERIFIED — có trong schema | Chờ nghiệm thu |
| `READY` | VERIFIED — readiness và danh sách trạng thái nhận về ở FR-10 | Sẵn sàng đón khách; trong HotelOps đây là giá trị readiness suy ra, Simulator lưu như trạng thái phòng của chính nó và ghi nguồn là `HOTELOPS` |
| `OUT_OF_SERVICE` | VERIFIED — `rooms.operational_status` | Ngừng phục vụ |

`isBlocked` là cờ boolean riêng, không phải giá trị enum, phản ánh effective block của HotelOps.

Không thêm giá trị ngoài bảng trên.

### 5.2 Thực thể logic

| Thực thể | Field chính | Quan hệ | Ghi chú |
| :--- | :--- | :--- | :--- |
| `Room` | `roomId`, `roomCode`, `branchCode`, `floor`, `roomTypeCode`, `capacity`, `roomStatus`, `isBlocked`, `turnoverNo`, `lastStatusSource`, `lastStatusAt`, `currentBookingId` | 1-n `Booking` | `roomCode` + `branchCode` là khóa ánh xạ với HotelOps |
| `Booking` | `bookingId`, `bookingCode`, `roomId`, `guestName`, `guestCount`, `plannedCheckIn`, `plannedCheckOut`, `status`, `note`, `source`, `createdAt`, `actualCheckInAt`, `actualCheckOutAt`, `cancelledAt` | n-1 `Room`; 1-n `BookingEvent`; 1-n `RoomMoveHistory` | Không có trường giá, tiền cọc, thanh toán |
| `BookingEvent` | `eventId`, `eventType`, `bookingId`, `roomId`, `sourceRoomId`, `targetRoomId`, `fromBookingStatus`, `toBookingStatus`, `fromRoomStatus`, `toRoomStatus`, `turnoverNo`, `occurredAt`, `payloadJson`, `direction`, `deliveryStatus`, `attemptCount`, `lastError`, `createdAt` | n-1 `Booking` | `eventId` duy nhất theo cặp hướng; `direction` = `OUTBOUND` hoặc `INBOUND` |
| `RoomMoveHistory` | `moveId`, `bookingId`, `fromRoomId`, `toRoomId`, `movedAt`, `sourceTurnoverNo` | n-1 `Booking` | Chỉ ghi khi chuyển phòng thành công |
| `IntegrationSetting` | `mode`, `hotelOpsBaseUrl`, `apiKeyRef`, `updatedAt` | — | `apiKeyRef` là tham chiếu tới cấu hình bên ngoài, không lưu giá trị bí mật trong database |
| `InboundReceipt` | `eventId`, `receivedAt`, `result`, `roomCode` | — | Bảo đảm xử lý đúng một lần cho trạng thái nhận về |

### 5.3 Quy ước dữ liệu

- Mọi `eventId` là định danh duy nhất do bên phát sinh tạo, không tái sử dụng sau khi đã gửi.
- `payloadJson` lưu nguyên nội dung đã gửi hoặc đã nhận để hiển thị và gửi lại.
- `lastStatusSource` nhận `SIMULATOR` hoặc `HOTELOPS`, dùng để hiển thị nhãn phân biệt.
- `turnoverNo` của Simulator là bộ đếm riêng; giá trị nhận từ HotelOps không làm giảm bộ đếm cục bộ.
- Dữ liệu guest, ngày đến/đi và số khách thuộc Simulator và không được gửi sang HotelOps.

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

### 6.3 Nguyên tắc xử lý

- Không ghi một phần: một thao tác nghiệp vụ hoặc thành công toàn bộ hoặc không thay đổi dữ liệu.
- Lỗi gửi đi không làm hỏng nghiệp vụ cục bộ; bản ghi chuyển `FAILED` và có thể gửi lại.
- Lỗi nhận về không làm thay đổi trạng thái phòng đang lưu.
- Mọi response lỗi mang `request_id` để đối chiếu log.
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
| AC-006 | SA+IN | **Given** phòng `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, `OCCUPIED` bởi booking khác hoặc `RESERVED` đang giữ cho booking khác, **When** nhận phòng, **Then** trả `ROOM_NOT_READY` và dữ liệu không đổi |
| AC-007 | SA+IN | **Given** phòng `READY` và không có reservation, **When** tạo walk-in hợp lệ, **Then** booking `IN_HOUSE` và phòng `OCCUPIED` trong cùng một kết quả |
| AC-008 | SA+IN | **Given** phòng `READY`, **When** walk-in với số khách vượt sức chứa, **Then** không tạo booking và trả `GUEST_COUNT_EXCEEDS_CAPACITY` |
| AC-009 | SA+IN | **Given** booking `IN_HOUSE`, **When** trả phòng, **Then** booking `CHECKED_OUT`, phòng `DIRTY`, `turnoverNo` tăng đúng 1 |
| AC-010 | SA+IN | **Given** booking `RESERVED`, **When** hủy, **Then** booking `CANCELLED` và phòng không chuyển `DIRTY` |
| AC-011 | SA+IN | **Given** hai phòng `READY`, **When** chuyển khách sang phòng đích hợp lệ, **Then** booking trỏ phòng đích, phòng nguồn `DIRTY`, phòng đích `OCCUPIED` |
| AC-012 | SA+IN | **When** chuyển khách sang phòng `DIRTY` hoặc đang bị block, **Then** trả `ROOM_NOT_READY` hoặc `ROOM_BLOCKED` và booking giữ phòng cũ |
| AC-013 | SA+IN | **When** chuyển khách sang phòng có sức chứa nhỏ hơn số khách, **Then** trả `GUEST_COUNT_EXCEEDS_CAPACITY` |
| AC-014 | SA+IN | **Given** reservation có ngày nhận sau ngày nghiệp vụ hiện tại, **When** tạo reservation đó, **Then** trạng thái phòng và liên kết giữ phòng hiện tại không đổi |
| AC-039 | SA+IN | **Given** phòng `READY` không bị block, **When** tạo reservation nhận hôm nay, **Then** phòng `RESERVED` giữ cho booking đó; **When** nhận phòng booking đó, **Then** booking `IN_HOUSE`, phòng `OCCUPIED` |
| AC-040 | SA+IN | **Given** phòng `DIRTY`, **When** tạo reservation nhận hôm nay, **Then** booking `RESERVED` và phòng vẫn `DIRTY`; **When** nhận phòng, **Then** trả `ROOM_NOT_READY`; **When** phòng sau đó `READY` và nhận phòng, **Then** thành công |
| AC-041 | SA+IN | **When** tạo reservation có ngày nhận trước hôm nay, **Then** trả `INVALID_DATE_RANGE`; **When** tạo reservation trên phòng bị block hoặc `OUT_OF_SERVICE`, **Then** trả `ROOM_BLOCKED`; cả hai không tạo booking |
| AC-042 | SA+IN | **Given** booking `RESERVED` có ngày nhận sau hôm nay, hoặc ngày trả không sau hôm nay, **When** nhận phòng, **Then** trả `CHECK_IN_DATE_INVALID` và dữ liệu không đổi |
| AC-043 | SA+IN | **Given** booking có ngày nhận D trên phòng `READY`, **When** nhận phòng lúc 23:59 ngày D-1 theo `Asia/Ho_Chi_Minh`, **Then** trả `CHECK_IN_DATE_INVALID`; **When** nhận phòng lúc 00:00 ngày D, **Then** thành công |
| AC-044 | SA+IN | **Given** booking `CANCELLED` hoặc `CHECKED_OUT`, **When** nhận phòng, **Then** trả `BOOKING_STATUS_INVALID`; **Given** booking `IN_HOUSE`, **When** nhận phòng lặp lại, **Then** kết quả idempotent, không có sự kiện mới, thời điểm nhận phòng không đổi |
| AC-045 | SA+IN | **Given** phòng `RESERVED` đang giữ cho booking khác, **When** tạo walk-in vào phòng đó, **Then** trả `ROOM_NOT_READY` và không tạo booking |
| AC-046 | SA+IN | **Given** phòng `RESERVED` giữ cho booking A, **When** hủy A, **Then** phòng `READY`, `turnoverNo` không đổi; **Given** phòng `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, bị block hoặc `RESERVED` giữ cho booking khác, **When** hủy một booking không giữ phòng, **Then** trạng thái phòng, cờ block và liên kết giữ phòng không đổi |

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
| AC-051 | SA+IN | **When** nhận payload có `schemaVersion` khác `"1.0"`, thiếu field, sai kiểu hoặc enum không hợp lệ, **Then** trả `400 VALIDATION_ERROR` và dữ liệu không đổi |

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

### 7.5 Requirement Traceability

| REQ | FR | Business Rule / Context | AC |
| :--- | :--- | :--- | :--- |
| REQ-001..REQ-007 | FR-01 | §7.1 hai trục trạng thái | AC-014, AC-018, AC-021 |
| REQ-008..REQ-014, REQ-086..REQ-089 | FR-02 | GBR-166 (reserve), GBR-039, HD-01 | AC-001..AC-004, AC-014, AC-039..AC-041 |
| REQ-015..REQ-020, REQ-090, REQ-091 | FR-03 | GBR-166, GBR-183, §7.2 A4, HD-01 | AC-005, AC-006, AC-017, AC-039, AC-040, AC-042..AC-044 |
| REQ-021..REQ-023 | FR-04 | §9 UNKNOWN — tiện ích của Simulator, HD-01 | AC-007, AC-008, AC-045 |
| REQ-024..REQ-030 | FR-05 | GBR-167, §7.2 A5, §8 T1 | AC-009, AC-015, AC-017, AC-018 |
| REQ-031..REQ-039 | FR-06 | GBR-168, §7.2 A6/A8, §8 T2 | AC-011..AC-013, AC-016 |
| REQ-040..REQ-043, REQ-092 | FR-07 | §7.2 A3, §8 T4, HD-01 | AC-010, AC-046 |
| REQ-044..REQ-047 | FR-08 | §9 booking event history | AC-001, AC-009, AC-010 |
| REQ-048..REQ-053 | FR-09 | §10.1, §10.6, §11.4 | AC-015, AC-016, AC-030 |
| REQ-054..REQ-061, REQ-093..REQ-096 | FR-10 | GBR-043, GBR-183, §7.3, §7.4 | AC-018..AC-026, AC-047..AC-051 |
| REQ-062..REQ-068 | FR-11 | §11.2, §11.5 | AC-030..AC-034 |
| REQ-069..REQ-074 | FR-12 | §11.1, §11.5 | AC-027..AC-029, AC-033, AC-034 |
| REQ-075..REQ-080 | FR-13 | §8 T1/T2, §10.2 | AC-028, AC-029, AC-032 |
| REQ-081..REQ-085, REQ-097 | FR-14 | Human Decision Q-01, DATA-01 | AC-035..AC-038, AC-052 |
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
| GBR-168 | Move rời phòng đang có khách làm phòng nguồn `DIRTY` | HotelOps và Simulator | REQ-035 |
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
  "schemaVersion": "1.0",
  "eventId": "3f1c9a52-8e4b-4a13-9c2e-6f0f1a7d2b11",
  "eventType": "CHECK_OUT",
  "occurredAt": "2026-12-05T08:30:00Z",
  "branchCode": "HQ",
  "bookingCode": "BK-2026-00042",
  "roomCode": "301",
  "sourceRoomCode": null,
  "targetRoomCode": null,
  "roomStatus": "DIRTY",
  "turnoverNo": 4
}
```

`eventType` ∈ `RESERVATION | CHECK_IN | CHECK_OUT | ROOM_MOVE | CANCELLATION`.

Với `ROOM_MOVE`: `sourceRoomCode` và `targetRoomCode` bắt buộc, `roomCode` bằng `sourceRoomCode`, `roomStatus` là `DIRTY`.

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

`roomStatus` ∈ `DIRTY | CLEANING | INSPECTION | READY | OUT_OF_SERVICE`.

`inspectionResult` ∈ `PASSED | FAILED | NOT_APPLICABLE`.

Phản hồi:

| Status | Body | Ý nghĩa |
| :--- | :--- | :--- |
| `200` | `{ "accepted": true, "applied": true }` | Đã cập nhật trạng thái phòng |
| `200` | `{ "accepted": true, "applied": false, "duplicate": true }` | `eventId` đã xử lý |
| `401` | `UNAUTHORIZED` | Sai API key |
| `404` | `ROOM_NOT_FOUND` | `roomCode` không tồn tại |
| `400` | `VALIDATION_ERROR` | Thiếu field, sai kiểu, enum không hợp lệ hoặc `schemaVersion` khác `"1.0"` |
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

---

## 12. Feature Lock

- **Locked scope**: ba màn hình chính (Room Board, Bookings, Integration Data) cùng Settings/Reset; năm sự kiện nghiệp vụ Reservation, Check-in, Walk-in, Check-out, Room Move, Cancellation; trao đổi hai chiều REST với HotelOps; hai chế độ Standalone và Integrated; reset dữ liệu mô phỏng.
- **Deferred work**: Early Check-in, Extend Stay, Stay-over, No-show, Do Not Disturb, Guest Cleaning Request, room move cho booking `RESERVED`, quản lý room issue và room block, tạo Cleaning Task và phân công, xác thực nhiều người dùng, đồng bộ theo lịch.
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

---

## Change Impact Record

- Changed intent, requirement, architecture, or task assumption: Reservation nhận hôm nay giữ phòng `RESERVED` chỉ khi phòng đủ điều kiện và ghi booking giữ phòng; nhận phòng được phép từ `READY` hoặc `RESERVED` do chính booking giữ, kèm kiểm tra ngày nghiệp vụ và overlap; hủy chỉ giải phóng phòng khi đúng reservation đang giữ phòng; inbound không ghi đè phòng `OCCUPIED`, xử lý phòng `RESERVED`, chặn cập nhật cùng turnover đến sai thứ tự, đồng bộ cờ block và kiểm tra `schemaVersion`; reset bị từ chối ở Integrated Mode; xung đột đồng thời trả `409 CONCURRENCY_CONFLICT` thay cho `500`. Không đổi actor, technology stack, màn hình hay shape payload.
- Feature Lock boundary affected: Locked scope không đổi. Deferred work thêm "Early Check-in" để ghi rõ không triển khai.
- Material state-change classification: booking/room state transition (Reservation, Check-in, Walk-in, Cancellation), inbound integration state rule, error contract (5 mã lỗi mới), reset guard theo chế độ, concurrency error mapping.
- Downstream artifacts invalidated: `PLAN.md` (component responsibilities của CreateReservation, CheckIn, Cancel, ApplyInbound, ResetSimulation, UnitOfWork; consistency map; error catalogue), `TASKS.md` (cần task sửa lỗi mới, không làm lại T001..T020), mã nguồn `Domain/Entities/Room.cs`, `UseCase/Bookings/*`, `UseCase/Integration/ApplyInboundRoomStatusHandler.cs`, `UseCase/Simulation/ResetSimulationHandler.cs`, `UseCase/Rooms/RoomBoardQuery.cs`, `Infra/Persistence/UnitOfWork.cs`, `Shared/Errors/ErrorCodes.cs`, `Interface/Middleware/ErrorHandlingMiddleware.cs`, `Interface/Contracts/IntegrationContracts.cs`, `Program.cs` (enum dạng số); frontend action rules (Room Board, Booking Detail, Settings/Reset); unit test, SQL Server concurrency test và E2E `room-turnover-loop.spec.ts`.
- Required trace, test, and sync actions: sau khi Spec được duyệt chạy `/sdd-update --feature=booking-simulator --artifact=plan --bump=patch` và `/sdd-update --feature=booking-simulator --artifact=tasks --bump=minor`, cập nhật `@ears` cho REQ mới, `/sdd-trace --feature=booking-simulator`, chín exact verification command của `.sdd/architecture-profile.md`, `/sdd-sync` cho mã lỗi mới.
- Review follow-up: Human Final Review của `tranc (Project Owner)` cho `SPEC.md` v1.0.3, gồm xác nhận AS-06..AS-10; downstream execution bị chặn tới khi có `APPROVED`.

---

## 14. AI Agent Recommendation

### Scope

`SPEC.md` v1.0.3 (patch từ v1.0.2) cho feature `booking-simulator`. Thay đổi giới hạn ở FR-02, FR-03, FR-04, FR-07, FR-10, FR-14, NFR-011, NFR-017, §6.2, §7, §10.3 và Feature Lock deferred work. Recommendation v1.0.2 đã bị thay thế.

### Recommendation

Đề nghị Human reviewer phê duyệt v1.0.3 sau khi xác nhận AS-06..AS-10 và tên năm mã lỗi mới. HD-01 đã do Human cung cấp, Agent chỉ chuyển thành EARS. Trạng thái đề xuất: **`PENDING HUMAN REVIEW`**.

### Evidence

- Mâu thuẫn tái hiện bằng mã nguồn: `CreateReservationHandler` gọi `room.Reserve(now)` vô điều kiện khi ngày nhận ≤ hôm nay (kể cả phòng `DIRTY`), còn `CheckInHandler.EnsureRoomAcceptsCheckIn` chỉ chấp nhận `READY`; E2E T020 phải dùng reservation ngày mai cộng nhận phòng sớm.
- `CheckInHandler` không kiểm tra ngày nhận/ngày trả; `CancelBookingHandler` giải phóng phòng `RESERVED` mà không kiểm tra booking giữ phòng.
- `ApplyInboundRoomStatusHandler` không có guard cho phòng `OCCUPIED`/`RESERVED`, không so sánh `occurredAt`, không đồng bộ `isBlocked`; `InboundRoomStatusRequest.SchemaVersion` chỉ giới hạn độ dài.
- `ResetSimulationHandler` không kiểm tra chế độ; `UnitOfWork.ExecuteSerializableAsync` không xử lý deadlock nên `ErrorHandlingMiddleware` trả `500`.
- Biểu diễn reservation giữ phòng dùng `currentBookingId` đã có trong §5.2, không cần đổi schema vật lý.

### Risks and assumptions

| ID | Assumption | Ảnh hưởng nếu Human không chấp nhận |
| :--- | :--- | :--- |
| AS-06 | Từ chối reservation có ngày nhận trước hôm nay (`INVALID_DATE_RANGE`); hợp thức hóa việc từ chối reservation trên phòng block/`OUT_OF_SERVICE` (`ROOM_BLOCKED`) đã có trong mã nguồn | Phải định nghĩa cách giữ phòng cho reservation bắt đầu trong quá khứ và có cho phép đặt trước phòng đang block hay không |
| AS-07 | Inbound cho phòng `OCCUPIED` bị từ chối `409 ROOM_STATE_CONFLICT`; inbound cho phòng `RESERVED`: `READY` giữ nguyên hold, trạng thái khác hoặc `blocked = true` được áp dụng và gỡ hold | Phương án khác: chấp nhận `OUT_OF_SERVICE` cho phòng `OCCUPIED`; hoặc từ chối mọi inbound cho phòng `RESERVED` (rủi ro nhận khách vào phòng HotelOps báo chưa sẵn sàng) |
| AS-08 | Cùng `turnoverNo`, cập nhật có `occurredAt` cũ hơn cập nhật đã áp dụng bị từ chối `409 STALE_EVENT`; không áp thứ tự trạng thái cứng nên luồng inspection fail/rework hợp lệ vẫn đi qua | Phương án khác: dùng lại `STALE_TURNOVER`, hoặc giữ last-writer-wins (callback `READY` cũ có thể ghi đè `OUT_OF_SERVICE` mới) |
| AS-09 | Reset bị từ chối ở Integrated Mode theo brief §8; phòng nguồn `HOTELOPS` vẫn được giữ khi reset ở Standalone | Giữ hành vi v1.0.2 (cho reset ở Integrated, AC-038 cũ) |
| AS-10 | Xung đột đồng thời được thử lại tối đa 3 lần trong transaction mới, hết lượt trả `409 CONCURRENCY_CONFLICT` | Giữ `500 INTERNAL_ERROR` cho xung đột đồng thời |

Rủi ro còn lại: tích hợp HotelOps thật vẫn là external dependency; AC `[IN]` (AC-022, AC-023, AC-030..AC-033) giữ `BLOCKED` tới khi có HotelOps thật. Giữ `Math.Max(turnoverNo nhận, turnoverNo cục bộ)` vì tương đương "áp dụng giá trị nhận về khi không stale" theo AS-01; không đổi contract. `eventId` trùng với payload khác vẫn là duplicate theo REQ-056.

### Alternatives considered

| Phương án | Lý do không chọn |
| :--- | :--- |
| Giữ REQ-016 chỉ cho `READY`, không chuyển phòng sang `RESERVED` cho reservation hôm nay | Trái HD-01 §4.1 (booking hôm nay được giữ phòng) |
| Thêm Early Check-in để E2E chạy với reservation ngày mai | Trái HD-01 §4.2 ("Không bổ sung chức năng Early Check-in riêng") |
| Thêm cột "reservation giữ phòng" riêng | Không cần: `currentBookingId` §5.2 đủ biểu diễn, tránh migration |

### Required human decision

Phê duyệt hoặc yêu cầu chỉnh sửa `SPEC.md` v1.0.3, gồm xác nhận AS-06..AS-10 và tên mã lỗi mới. Ghi quyết định bằng:

```text
/sdd-review --feature=booking-simulator --artifact=spec --status=APPROVED --decision="<quyết định>" --reviewer="tranc (Project Owner)" --follow-up="/sdd-update --feature=booking-simulator --artifact=plan --bump=patch --reason=\"Align plan with SPEC 1.0.3\""
```

---

## 15. Human Final Review

- **Status**: APPROVED
- **Decision**: APPROVE SPEC v1.0.3: chấp nhận AS-06..AS-10 và năm mã lỗi `CHECK_IN_DATE_INVALID`, `ROOM_STATE_CONFLICT`, `STALE_EVENT`, `RESET_NOT_ALLOWED`, `CONCURRENCY_CONFLICT`. Điều kiện triển khai: (1) AS-07 — không ghi đè `OCCUPIED`, không mất `currentBookingId`; thông tin `blocked` từ HotelOps không bị bỏ qua (giữ trong bản ghi `REJECTED` hiển thị ở Integration Data), không triển khai incident/Housekeeping; (2) AS-08 — so sánh `occurredAt` theo UTC cùng `turnoverNo`; hai event khác nhau cùng `occurredAt` xử lý theo thứ tự đến, callback cũ không ghi đè dữ liệu mới, không chặn rework; (3) AS-10 — retry tối đa 3 lần chỉ cho deadlock/xung đột đồng thời an toàn, mỗi lần transaction và persistence state mới, không nhân đôi booking/event/turnover/outbound; (4) Reset chỉ kiểm thử trên dữ liệu test cô lập, không xóa dữ liệu người dùng hoặc HotelOps. Các điều kiện này là điều kiện triển khai trong PLAN/TASKS, không đổi requirement. Phạm vi đóng băng theo chỉ thị STRICT BUG FIX 2026-12-06
- **Reviewer**: tranc (Project Owner)
- **Reviewed at**: 2026-12-06T02:10:12+07:00
- **Follow-up**: /sdd-update --feature=booking-simulator --artifact=plan --bump=patch --reason="Align plan with SPEC 1.0.3"
- **Lịch sử**: v1.0.2 được `tranc (Project Owner)` APPROVED lúc 2026-12-05T23:28:32+07:00 (follow-up `/sdd-plan --feature=booking-simulator`); bản duyệt đó không áp dụng cho v1.0.3.
