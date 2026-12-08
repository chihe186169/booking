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

- Check-out và Hủy phòng hỏi xác nhận trước khi gửi.
- Bảng tự đọc lại mỗi 5 giây; nút "Làm mới" đọc ngay.
- Việc dọn phòng và kiểm tra phòng làm trên HotelOps.
- Không chuyển phòng được trên Simulator. Web HotelOps ở chế độ tích hợp hiện cũng ẩn nút chuyển phòng.

## 3. Khi có lỗi

| Thông báo | Ý nghĩa | Nên làm |
| :--- | :--- | :--- |
| HotelOps từ chối yêu cầu | HotelOps không đổi gì, thường do phòng vừa thay đổi | Làm mới rồi thử lại |
| Không kết nối được HotelOps | Lệnh chưa gửi hoặc không đọc được phòng; các nút bị khóa | Kiểm tra HotelOps đang chạy và khóa tích hợp |
| Chưa rõ kết quả | Lệnh đã gửi nhưng không nhận được phản hồi | Làm mới và xem trạng thái phòng trước khi bấm lại |

Simulator không tự gửi lại lệnh.

## 4. Kết nối với HotelOps

- Simulator gọi `/api/v2/pms` bằng header `X-Pms-Api-Key`. Cấu hình `Integration:HotelOps:BaseUrl` và `Integration:HotelOps:ApiKey` nằm trong User Secrets hoặc biến môi trường.
- Thiết lập và chạy: nhấp đúp `START.bat` (`STOP.bat`, `RESTART.bat`). Script `scripts/set-hotelops-integration.ps1` ghi cùng một khóa cho hai hệ thống và không in khóa ra.
- Ai có khóa đều đổi được trạng thái lưu trú của mọi chi nhánh. HTTP chỉ dùng cho loopback; qua mạng phải dùng HTTPS.

## 5. API của Simulator

| Method | Path | Mô tả |
| :--- | :--- | :--- |
| `GET` | `/api/rooms` | Danh sách phòng kèm thao tác khả dụng |
| `POST` | `/api/rooms/{roomId}/actions` | Body `{ action, rowVersion }`; `action`: `RESERVE`, `CHECK_IN`, `CHECK_OUT`, `CANCEL` |
