# Evidence T038..T041 — frontend thông tin booking và E2E trên DB cô lập (2026-12-06)

Dữ liệu khách trong test là dữ liệu giả; không có đầy đủ số giấy tờ, điện thoại hay email trong tài liệu này.

## Môi trường
- API Booking Simulator cổng 5230, `ConnectionStrings__BookingSimulator` trỏ tới `BookingSimulatorDB_Test_e2e<hex>`, không có API key HotelOps.
- `vite preview` cổng 4173 proxy `/api` tới `http://localhost:5230`; Playwright `--workers=1`.
- Mỗi lần chạy dùng một DB cô lập mới; DB, API và preview đã dừng/xóa sau khi xong. Cổng 5230 và 4173 trống.
- `BookingSimulatorDB` (thật): không migrate, không reset, không chạy API trên DB đó; Vite của người dùng (5173) không bị đụng.

## Kết quả
| Lệnh (thư mục `web`) | Kết quả |
| :--- | :--- |
| `npm run typecheck` | exit 0 |
| `npm run lint` | 0 error; chỉ còn warning `react(only-export-components)` cùng loại đã chấp nhận |
| `npm run test` | 8 file / 58 test PASS |
| `npm run build` | exit 0 |
| `npx playwright test --workers=1` (DB cô lập) | 8/8 PASS |

## E2E trên DB cô lập (8 test)
1. `app-shell` — shell build.
2. `booking-information` — Reservation đủ trường → năm nhóm thông tin (Thông tin khách, Nguồn đặt, Phòng và lưu trú, Tài chính (mô phỏng), Ghi chú), giấy tờ không hiện đầy đủ, nhận phòng không bị hỏi lại.
3. Reservation thiếu giấy tờ → `GuestIdDialog` chỉ hỏi giấy tờ, submit rỗng báo lỗi, phòng giữ `RESERVED` đến khi đủ.
4. Walk-in thiếu giấy tờ → lỗi client, phòng giữ `READY`; đủ giấy tờ → `OCCUPIED`.
5. Khách tạo trước v3.0.0 (chèn trực tiếp vào DB cô lập) → "Chưa có thông tin"; dialog hỏi cả giấy tờ và điện thoại; sau khi bổ sung chỉ hiện giấy tờ đã che.
6. Không cuộn ngang ở 1440px.
7. Không cuộn ngang ở 390px.
8. `room-turnover-loop` — vòng quay phòng với thông tin bắt buộc mới.

## Lỗi do code mới và cách xử lý
- Spec E2E ban đầu chọn số khách vượt sức chứa phòng → sửa test (phòng STD sức chứa 2).
- Assertion "Chưa có thông tin" sau khi nhận phòng sai vì email chưa có → đổi sang kiểm tra giấy tờ đã che.
- **Lỗi bố cục thật ở 390px:** `<span class="sr-only">` trong khung `overflow-x-auto` không có `relative` làm `scrollWidth` của trang thành 697px. Sửa: thêm `relative` cho khung cuộn ở `BookingsPage.tsx` và `IntegrationDataPage.tsx`.

## Ghi chú phạm vi
- `web/src/components/Modal.tsx` thêm `size: 'xl'` cho form đặt phòng (ngoài danh sách file T039, cần Human xem lúc post-code review).
- Outbound `schemaVersion` giữ `1.1`. AC `[IN]` vẫn BLOCKED, không tính PASS.
