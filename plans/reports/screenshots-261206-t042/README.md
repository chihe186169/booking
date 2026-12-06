# Screenshot nghiệm thu T042 — Booking Information (SPEC 3.0.1)

Chụp 2026-12-06 bằng Playwright (Chromium headless) trên **database test cô lập** `BookingSimulatorDB_Test_*` (đã drop sau khi chụp) và vite preview 4173 tạm thời (đã dừng). Toàn bộ dữ liệu khách là dữ liệu giả (`Khach Mau Nguyen`, `0901234567`, `AB123456`, `example.test`); không dùng `BookingSimulatorDB` thật.

Mỗi ảnh có hai bản: `1440-*` (desktop 1440x900) và `390-*` (mobile 390x844).

| Tệp | Nội dung |
| :--- | :--- |
| `01-reservation-day-du` | Popup Reservation đủ năm nhóm, tài chính (mô phỏng) |
| `02-reservation-nguon-ota` | Reservation với kênh Booking.com và mã OTA |
| `03-walk-in` | Popup Walk-in (nguồn cố định, CCCD bắt buộc) |
| `04-guest-id-dialog` / `04b-...-loi` | GuestIdDialog khi nhận phòng thiếu giấy tờ; và báo lỗi khi bấm xác nhận để trống |
| `05-booking-detail-day-du` | Booking Detail đủ năm nhóm, số CCCD đã che |
| `06-booking-detail-booking-cu` | Booking tạo trước v3.0.0: "Chưa có thông tin", không dữ liệu giả (AdultCount/ChildCount ghi tay vì DB test không chạy backfill) |
| `07-validation-sai` | Walk-in nhập sai điện thoại/email, thiếu CCCD |
| `08-danh-sach-bookings` | Danh sách Bookings |

## Kiểm tra bố cục (overflow-check.txt)
18/18 ảnh: không cuộn ngang toàn trang (`scrollWidth <= clientWidth`); 16/16 ảnh có dialog: dialog không tràn ngang (2 ảnh danh sách không có dialog). Đã xem trực quan các ảnh chính: giữ phong cách hiện có (màu teal, fieldset, nút). Kiểm tra tự động tương ứng cũng nằm trong E2E `booking-information.spec.ts` (1440px và 390px).
