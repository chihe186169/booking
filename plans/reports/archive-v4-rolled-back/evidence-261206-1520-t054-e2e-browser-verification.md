# Evidence — T054 E2E và kiểm tra trình duyệt

Ngày: 2026-12-06. Phạm vi: `web/e2e`, ảnh chụp trình duyệt. Không chạm `BookingSimulatorDB`: API chạy cổng 5230 trên database cô lập `BookingSimulatorDB_Test_*` (đã xóa sau khi chạy).

## Thay đổi

- `web/e2e/support/e2e-helpers.ts`: `RoomSummary` thêm `occupancy`, `cleaning`, `maintenance`.
- `web/e2e/booking-information.spec.ts`: bỏ drawer; kiểm tra trang `/bookings/:code` với tab và vùng thông tin; dữ liệu khách tạo trước v3.0.0 điền thêm cột chiều trạng thái; kiểm tra không cuộn ngang ở 1440/390 cho Room Board, Bookings, hai form, Booking Detail, Room Detail, Integration Data.
- `web/e2e/room-turnover-loop.spec.ts`: viết lại một kịch bản tuần tự: walk-in → hỗ trợ (kiểm tra hợp lệ, tạo yêu cầu, hộp thoại xác nhận "Tiếp nhận", phòng vẫn OCCUPIED) → trả phòng (VACANT/DIRTY, turnover +1) → mô phỏng dọn ở Room Detail (Bắt đầu dọn → Gửi kiểm tra → Kiểm tra đạt, READY/CLEAN) → đặt phòng hôm nay → nhận phòng → chuyển phòng "Đã sử dụng" (nguồn VACANT/DIRTY turnover +2, đích OCCUPIED turnover giữ nguyên).
- Lỗi selector duy nhất khi chạy lần đầu: "Tiếp nhận" mở hộp thoại xác nhận, test chưa bấm nút xác nhận; đã sửa trong spec, không đổi mã nguồn ứng dụng.

## Lệnh và kết quả (thư mục `web`)

| Lệnh | Kết quả |
| :--- | :--- |
| `npx tsc -b` | 0 lỗi |
| `npx oxlint` | 0 error (chỉ warning có sẵn) |
| `npx vitest run` | 12 file, 87 test PASS |
| `npx playwright test` (API 5230, DB cô lập, preview 4173) | 8 PASS, 0 skip |

Lần chạy thứ hai chạy trên DB dựng lại từ đầu (migration + seed) để kịch bản vòng quay phòng không phụ thuộc dữ liệu còn lại của lần chạy lỗi trước.

## Ảnh chụp

Thư mục `plans/reports/screenshots-t054/`, mỗi màn hình ở 1440 và 390 (16 ảnh): `room-board`, `booking-detail`, `booking-support-list`, `booking-history`, `guest-support-dialog`, `room-move-dialog`, `room-detail`, `integration-data`. Script đo `scrollWidth > clientWidth` cho cả 16 ảnh: không có cuộn ngang.

## Post-code review

- Chỉ đổi `web/e2e`; không đổi mã nguồn ứng dụng, backend hay database thật.
- E2E từ chối chạy khi `E2E_ISOLATED_DB` không có tiền tố `BookingSimulatorDB_Test_`; không có API key HotelOps, dữ liệu khách là dữ liệu giả.
- Không còn tham chiếu `?booking=` hay drawer trong `web/e2e`.
- Ghi nhận: ở chế độ Standalone, booking đã trả phòng vẫn hiện nút chuyển bước cho yêu cầu hỗ trợ còn mở (mô phỏng phản hồi HotelOps); đúng với quy tắc "Standalone mô phỏng mọi bước", backend là nguồn quyết định cuối.

## Dọn dẹp tiến trình

Đã dừng API cổng 5230, preview 4173 và xóa database `BookingSimulatorDB_Test_*`. Còn Vite PID 22940 (cổng 5173) của phiên trước, sẽ dừng ở T055.
