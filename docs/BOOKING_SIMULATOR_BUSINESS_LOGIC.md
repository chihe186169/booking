# Booking Simulator — Tài liệu nghiệp vụ

> Mô tả hành vi hiện có trong code, theo `.sdd/features/booking-simulator/SPEC.md` v5.2.0. Bản mô tả đầy đủ của phiên bản có booking và database nằm trong lịch sử Git, commit `a4aa3c9`.

## 1. Simulator làm gì

Simulator là một màn hình Room Board đóng vai hệ thống đặt phòng bên ngoài (PMS) của HotelOps. HotelOps lưu mọi dữ liệu phòng; Simulator chỉ đọc và gửi lệnh. Simulator không có database, không đăng nhập và không nhập thông tin khách.

## 2. Thao tác theo trạng thái

| Trạng thái trên Booking | Nút |
| :--- | :--- |
| Sẵn sàng (không bị block) | Đặt phòng |
| Đã đặt | Check-in, Hủy phòng |
| Có khách | Check-out |
| Cần dọn dẹp, Bảo trì, Ngưng sử dụng | Không có |

Tên, nhóm lọc và cách đếm giống màn "Tình trạng phòng" của lễ tân HotelOps. "Cần dọn dẹp" gồm mọi bước từ chờ dọn đến chờ kiểm tra. Chọn một chi nhánh để đối chiếu số đếm với HotelOps. Phòng đã đặt hoặc có khách mà chưa sẵn sàng có thêm nhãn thứ hai ghi chi tiết (ví dụ "Đang dọn phòng", "Chờ kiểm tra").

- Hủy phòng hỏi xác nhận trước khi gửi yêu cầu.
- Đặt hoặc hủy phòng tạo yêu cầu đồng bộ và phòng đổi trạng thái ngay trên Simulator, không hiện thông báo chờ; HotelOps lấy yêu cầu, xử lý rồi báo kết quả. Phòng đang đồng bộ bị khóa nút; bị từ chối thì phòng quay lại trạng thái cũ và hiện lý do.
- Độ trễ đồng bộ mô phỏng 3 giây theo cả hai chiều (`Integration:BookingSync:DelaySeconds`, `0` để tắt): trạng thái HotelOps đẩy sang chỉ hiện sau 3 giây, yêu cầu của Simulator chỉ lộ ra cho HotelOps sau 3 giây.
- Bảng tự cập nhật theo danh sách phòng HotelOps đẩy sang; không có nút làm mới.
- Việc dọn phòng và kiểm tra phòng làm trên HotelOps.
- Không chuyển phòng được trên Simulator. Web HotelOps ở chế độ tích hợp hiện cũng ẩn nút chuyển phòng.

## 3. Khi có lỗi

| Thông báo | Ý nghĩa | Nên làm |
| :--- | :--- | :--- |
| HotelOps từ chối (hiện trên phòng, 10 phút) | HotelOps không đổi gì, thường do phòng vừa thay đổi | Đặt lại sau khi bảng cập nhật |
| HotelOps chưa đẩy danh sách phòng | Booking chưa nhận phòng nào kể từ khi chạy | Kiểm tra HotelOps đang chạy và đã cấu hình đẩy phòng sang Booking |
| HotelOps đã lâu chưa cập nhật phòng | Quá 60 giây không nhận được danh sách mới; mọi nút bị khóa | Kiểm tra HotelOps còn đẩy phòng |
| (phòng tạm khóa nút, không có thông báo) | Yêu cầu trước của phòng này chưa có kết quả | Chờ HotelOps báo kết quả; sau đó phòng mở lại hoặc hiện lý do bị từ chối |

## 4. Kết nối với HotelOps

- Một chiều: HotelOps gọi API `/api/sync` của Simulator bằng header `X-Booking-Sync-Key`; Simulator không gọi HotelOps. Khóa là `Integration:BookingSync:ApiKey` trong User Secrets hoặc biến môi trường của Simulator. Chi tiết endpoint: README.
- Khởi động: nhấp đúp `START.bat` (`STOP.bat`, `RESTART.bat`).
- Ai có khóa đồng bộ đều ghi được danh sách phòng và kết quả yêu cầu. HTTP chỉ dùng cho loopback; qua mạng phải dùng HTTPS.

## 5. API của Simulator

| Method | Path | Mô tả |
| :--- | :--- | :--- |
| `GET` | `/api/rooms` | Danh sách phòng HotelOps đã đẩy, kèm thao tác khả dụng và yêu cầu đang chờ |
| `POST` | `/api/rooms/{roomId}/actions` | Body `{ action, rowVersion }`; `action`: `RESERVE`, `CANCEL`; trả `202` kèm yêu cầu chờ đồng bộ |
| `PUT` | `/api/sync/rooms` | HotelOps đẩy toàn bộ danh sách phòng (cần khóa đồng bộ) |
| `GET` | `/api/sync/requests` | HotelOps lấy yêu cầu đang chờ (cần khóa đồng bộ) |
| `PUT` | `/api/sync/requests/{requestId}/result` | HotelOps báo `APPLIED` hoặc `REJECTED` (cần khóa đồng bộ) |
