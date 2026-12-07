# Delta tích hợp HotelOps (2026-12-07)

Khảo sát: Booking `1013aca`, HotelOps `0be6ce6c` (chỉ đọc). Chờ phê duyệt; chưa đổi code, schema, dữ liệu.

## Hiện trạng

- HotelOps chạy backend Compact (`/api/v2`, Database First, đăng nhập lấy Bearer token). Không có webhook, API key hay endpoint PMS; không đẩy dữ liệu ra ngoài.
- `SPEC.md` §10 (PROPOSED) gọi `api/integration/booking-events` và chờ HotelOps đẩy `room-status`: cả hai không tồn tại phía HotelOps.
- DB HotelOps đang cấu hình đạt SchemaGate 3.0.0 (57 bảng): không cần migration HotelOps.
- DB Booking thật: 10 phòng `HCM`, 2 booking `IN_HOUSE`, 25 sự kiện gửi đi `PENDING` từ Standalone.

## Contract đề xuất (thay §10, không sửa HotelOps)

Booking là API client của HotelOps bằng một tài khoản RECEPTION. Gửi: gọi thẳng khi thao tác. Nhận: Booking đọc `GET /api/v2/rooms?branchId=` khi mở/làm mới sơ đồ phòng và khi bấm "Đồng bộ" (giữ REQ-062, không background worker).

| Thao tác Booking | Gọi HotelOps `POST /api/v2/rooms/{id}/actions/…` | Ghi chú |
| :--- | :--- | :--- |
| Đặt phòng giữ trong hôm nay | `reserve` | Đặt trước ngày khác chỉ lưu ở Booking |
| Hủy booking đang giữ phòng | `cancel-reservation` | |
| Nhận phòng | `reserve` (nếu chưa giữ) → `check-in` | |
| Walk-in | `reserve` → `check-in` | |
| Trả phòng | `check-out` | HotelOps chuyển `DIRTY`; giám sát tạo/giao việc dọn |
| Chuyển phòng | `move` | Cùng chi nhánh; lý do 10–2000 ký tự |

Độ tin cậy: `operationKey` suy ra từ `eventId`; đọc lại `rowVersion` trước mỗi lần gửi/gửi lại; `409 OPERATION_ALREADY_APPLIED` tính là đã nhận; gửi theo thứ tự từng phòng; lỗi giữ `FAILED` kèm mã lỗi để gửi lại. Sự kiện tạo ở Standalone không bao giờ gửi. Mất kết nối: báo rõ, không tự chuyển Standalone.

## Mapping Master Data

| HotelOps | Booking | Ghi chú |
| :--- | :--- | :--- |
| `roomId` | `Rooms.HotelOpsRoomId` (mới) | Khóa mapping duy nhất |
| `branchId`, branch `code`/`name` | `HotelOpsBranchId` (mới), `BranchCode`, `BranchName` (mới) | `DVBV`, `DVCT`; mã phòng trùng giữa chi nhánh |
| `code` (phòng) | `RoomCode` | |
| `floor` (tên location) | `FloorName` (mới), `Floor` | |
| `roomTypeName`, catalog room-type code | `RoomTypeName` (mới), `RoomTypeCode` | |
| `capacity` | `Capacity` | |
| (không có giá) | `RoomRates` trong cấu hình | `DEMO-STD` 500.000, `DEMO-SUITE` 1.000.000 (giả định) |
| (không có tên khách sạn, tòa nhà) | — | BLOCKED |

Đồng bộ chỉ thêm/cập nhật theo `HotelOpsRoomId`, không xóa phòng. 10 phòng `HCM` và booking của chúng giữ nguyên, chỉ hiện ở Standalone.

## Mapping trạng thái

| HotelOps | Booking |
| :--- | :--- |
| `operationalStatus` `RESERVED` / `OCCUPIED` | `RESERVED` / `OCCUPIED` |
| `readiness` `PENDING_CLEANING`, `REWORK_REQUIRED` | `DIRTY` |
| `CLEANING_IN_PROGRESS` | `CLEANING` |
| `PENDING_INSPECTION` | `INSPECTION` |
| `READY` | `READY` |
| `BLOCKED` | `MAINTENANCE`, `IsBlocked` theo `isBlocked`, vẫn hiện `cleaningStatus` |
| `INACTIVE` | `OUT_OF_SERVICE` |

Trạng thái lưu trú của booking không bị đồng bộ thay đổi; lệch (Booking `IN_HOUSE` nhưng HotelOps không `OCCUPIED`) thì cảnh báo.

## BLOCKED (HotelOps không biểu diễn được)

- Yêu cầu hỗ trợ khách: không có khái niệm tương ứng (lễ tân chỉ báo hỏng thiết bị).
- Chuyển phòng "chưa sử dụng" / "cần bảo trì": HotelOps luôn để phòng nguồn `DIRTY`; không gửi lý do bảo trì thành phiếu.
- Lý do chặn và tiến độ bảo trì chi tiết: lễ tân không có quyền xem.
- Sửa ngày/thông tin reservation, chuyển khác chi nhánh, giá phòng, tên khách sạn, tòa nhà.
- Thao tác tại `DVCT` cho tới khi HotelOps xếp và bắt đầu ca lễ tân (hiện chỉ xem được).

## Tasks

1. Port + adapter `/api/v2` (đăng nhập, danh mục, đọc phòng, 5 lệnh); secret qua User Secrets.
2. Migration Booking: cột nullable mapping trên `Rooms`, `BranchCode` trên `BookingEvents`, unique index `HotelOpsRoomId`.
3. Đồng bộ danh mục và trạng thái; gửi/gửi lại theo contract trên.
4. UI: chọn chi nhánh, trạng thái kết nối, lần đồng bộ cuối, trang Integration Data.
5. Unit test; chạy thật trên bản sao DB cô lập; regression Standalone.
6. Cập nhật SPEC/PLAN/TASKS theo contract đã duyệt.

## AI Agent Recommendation

- Status: PENDING HUMAN REVIEW
- Scope: tích hợp hai chiều chỉ bằng thay đổi trong Booking Simulator.
- Recommendation: duyệt contract và migration trên.
- Evidence: đọc source hai repo và truy vấn chỉ đọc DB dev; chưa gọi API nghiệp vụ nào, chưa chạy kịch bản tích hợp.
- Risks and assumptions: phụ thuộc ca lễ tân đang mở; giá phòng là giả định; `RoomCode` trùng giữa chi nhánh nên mọi truy vấn phải kèm chi nhánh; API Booking tự chạy migration khi khởi động.
- Alternatives considered: thêm endpoint tích hợp vào HotelOps — loại ở bước này vì phải sửa HotelOps.
- Required human decision: APPROVED / REVISE / REJECTED.

## Human Final Review

- Status: APPROVED
- Decision: Duyệt phương án tích hợp với điều kiện: (1) dùng API thực tế của HotelOps; polling mặc định 5 giây, cấu hình được, không chồng lấn; cập nhật ngay sau thao tác thành công; lý do chuyển phòng tối thiểu 10 ký tự; không gửi lại sự kiện Standalone; không tự retry lệnh ghi khi chưa rõ kết quả; không báo thành công giả; xử lý trường hợp HotelOps thành công nhưng Booking chưa lưu. (2) Migration additive, nullable; ánh xạ theo ID HotelOps; backup và rehearsal trên DB cô lập; chưa áp dụng lên `BookingSimulatorDB` trước khi duyệt migration gate. (3) Test bằng bản sao DB HotelOps, API riêng cổng 7444; không đổi dữ liệu, source, schema HotelOps hiện tại. (4) Dev cert và User Secrets do Human tự thiết lập; không tắt kiểm tra TLS; chỉ ghi lên DB HotelOps dev sau khi test cô lập đạt và Human cho phép. (5) Giá mô phỏng `DEMO-STD` 500.000, `DEMO-SUITE` 1.000.000 VNĐ/đêm. (6) Guest Request giữ ở Standalone; Room Move tích hợp chỉ cho tình trạng HotelOps hỗ trợ; không bịa Master Data; không sửa ngày reservation khi HotelOps không hỗ trợ; chi nhánh chưa có ca chỉ xem.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-07
- Follow-up: Cập nhật SPEC, PLAN, TASKS, chạy SDD lint và triển khai; không dừng duyệt từng tài liệu nếu không đổi phạm vi; không commit hoặc push.

Điều kiện đã duyệt thay thế hai điểm trong đề xuất ở trên: có tiến trình polling nền (thay "không background worker"), và thao tác ghi không tự gửi lại.
