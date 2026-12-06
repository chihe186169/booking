# T031 — Screenshot và bằng chứng UI (dữ liệu cô lập)

- Ngày chạy: 2026-12-06
- Môi trường: API `http://localhost:5230` (Development, STANDALONE, **không có** HotelOps API key) → DB test cô lập `BookingSimulatorDB_Test_e2e5996ab5d972f`; frontend `vite preview` `http://127.0.0.1:4173` proxy `/api` → 5230.
- `BookingSimulatorDB` **không** bị ghi: snapshot trước/sau trùng khớp; không gửi event nào sang HotelOps thật.
- Sau khi chạy: API 5230 và preview 4173 đã dừng, DB test đã `DROP`.
- Script điều khiển UI (Playwright, ngoài repo): `capture-t031.mjs`, `capture-t031-tail.mjs` trong scratchpad của phiên; kết quả kiểm tra ghi ở `check-log-*.txt`.

## Danh sách screenshot

| File | Nội dung | Điều được kiểm tra (API sau thao tác UI) |
| :--- | :--- | :--- |
| `00-room-board-eight-statuses.png` | Room Board hiện đủ 8 trạng thái + vùng "Thống kê trạng thái phòng" | READY, RESERVED, OCCUPIED, DIRTY, CLEANING, INSPECTION, MAINTENANCE, OUT_OF_SERVICE đều có trên board (`check-log-final.txt`) |
| `01-move-inspection_required-preview.png` / `01b-…-history.png` | Chuyển phòng nhánh "Cần kiểm tra": preview + lịch sử | Nguồn → INSPECTION, turnover nguồn +1; đích → OCCUPIED, turnover đích giữ nguyên |
| `02-move-unused_confirmed-preview.png` / `02b-…-history.png` | Nhánh "Chưa sử dụng (đã xác nhận)" có tick xác nhận | Nguồn → READY (STANDALONE, không khóa), turnover +1; đích OCCUPIED |
| `03-move-used-preview.png` / `03b-…-history.png` | Nhánh "Đã sử dụng" | Nguồn → DIRTY, turnover +1; đích OCCUPIED |
| `04a-move-maintenance_required-reason-required.png` | Gửi nhánh "Cần bảo trì" khi chưa nhập lý do | Form báo lỗi, không chuyển |
| `04-move-maintenance_required-preview.png` / `04b-…-history.png` | Nhánh "Cần bảo trì" có mô tả sự cố | Nguồn → MAINTENANCE, turnover +1; đích OCCUPIED |
| `05-maintenance-reserved-to-maintenance.png` | Integration Data: mô phỏng phòng RESERVED (đang giữ cho booking hôm nay) → MAINTENANCE | Phòng MAINTENANCE, nhả giữ; booking vẫn RESERVED (xem SQL bên dưới) |
| `06-maintenance-resolved-required.png` | Mô phỏng 203 MAINTENANCE → READY | Nút "Mô phỏng" bị vô hiệu cho tới khi tick `maintenanceResolved` |
| `07-integration-data.png` | Sau khi tick và gửi | 203 → READY (SIMULATED) |
| `08-room-board-maintenance-filter.png` | Room Board lọc "Đang bảo trì" | Chỉ phòng MAINTENANCE |
| `09-settings.png` | Settings panel ở STANDALONE | Reset hiển thị, yêu cầu gõ "RESET" (không thực hiện reset) |
| `10-room-board-mobile.png` | Room Board 390×844 | Bố cục mobile |

## Bốn nhánh Room Move — hai lượt PASS

Bốn nhánh được chạy **hai lượt**, cả hai đều PASS đầy đủ (mỗi bước kiểm tra trạng thái và turnover nguồn/đích qua API):

| Nhánh | Lượt 1 | Lượt 2 (lượt cuối, khớp screenshot 01–04 và `branch-results.json`) |
| :--- | :--- | :--- |
| INSPECTION_REQUIRED | 201 → 301, nguồn INSPECTION | 103 → 101, nguồn INSPECTION |
| UNUSED_CONFIRMED | 301 → 101, nguồn READY | 101 → 201, nguồn READY |
| USED | 101 → 102, nguồn DIRTY | 201 → 202, nguồn DIRTY |
| MAINTENANCE_REQUIRED | 102 → 103, nguồn MAINTENANCE | 202 → 302, nguồn MAINTENANCE |

Luồng Maintenance (screenshot 05–07) chạy ở lượt resume, dựa trên kết quả lượt 1: phòng được giữ rồi chuyển MAINTENANCE là **301** (nguồn nhánh UNUSED_CONFIRMED lượt 1, đang READY).

Ngoài ra kiểm tra: 4 dòng lịch sử cuối của booking đúng thứ tự 4 nhánh, và số lần chuyển = số event `ROOM_MOVE` của booking (đúng một event mỗi lần chuyển; booking đã có 1 lần chuyển USED từ E2E trước đó).

## Sự cố trong lúc chụp (ghi nhận trung thực)

1. **Lượt chạy đầu** fail ở kiểm tra "booking có đúng 4 lịch sử chuyển phòng" vì E2E đã thêm 1 lần chuyển. Sửa thành kiểm tra 4 lịch sử cuối + số chuyển = số event `ROOM_MOVE`. Đây là sai giả định của script, không phải lỗi sản phẩm.
2. **Lượt resume** bị Playwright strict-mode vì có 2 nút Settings (1 nút ẩn trên layout mobile). Sửa bằng selector `:visible`.
3. **Chế độ `tail`** của script chạy lại cả 4 nhánh do điều kiện bỏ qua chỉ áp cho `resume` → sinh lượt 2 ở bảng trên, ghi đè screenshot 01–04 và `branch-results.json`, rồi fail ở bước kiểm tra phòng bị nhả giữ (phòng đang giữ đã khác). Lượt 2 vẫn PASS đủ, nên giữ làm bằng chứng chính.
4. **Kiểm tra nhả giữ**: điều kiện UI `!currentBooking` yếu (board không phân biệt rõ giữ phòng), nên đã kiểm tra trực tiếp bằng SQL trên DB test:
   - Phòng 301: `Status = MAINTENANCE`, `CurrentBookingId = NULL`.
   - Booking `BK-2026-1A0AAF`: `Status = RESERVED` (vẫn là upcoming của 301).
   - Phòng 203: `Status = RESERVED`, `CurrentBookingId = 4` (đã giải quyết bảo trì → READY → đặt phòng hôm nay).
5. **Script tail riêng** (`capture-t031-tail.mjs`): kiểm tra "board có DIRTY" fail vì không còn phòng DIRTY → mô phỏng 102 MAINTENANCE → DIRTY (chuyển đổi hợp lệ). Lần chạy cuối exit 0, toàn bộ PASS (`check-log-final.txt`, `capture-final.json`).

Không có bước SKIP hoặc BLOCKED nào được tính là PASS.

## Board cuối trên DB cô lập

| Phòng | Trạng thái | Ghi chú |
| :--- | :--- | :--- |
| 101 | READY | t3 |
| 102 | DIRTY | t4 |
| 103 | INSPECTION | t2 |
| 104 | READY | khóa |
| 201 | CLEANING | t3 |
| 202 | MAINTENANCE | t2 |
| 203 | RESERVED | giữ cho booking hôm nay |
| 204 | OUT_OF_SERVICE | |
| 301 | MAINTENANCE | t2, đã nhả giữ |
| 302 | OCCUPIED | khách của chuỗi chuyển phòng |

## File dữ liệu

- `branch-results.json` — nguồn/đích/trạng thái nguồn sau chuyển của lượt 2 + log.
- `check-log-tail.txt` — log lượt tail lỗi (bước 3).
- `check-log-final.txt`, `capture-final.json` — lần chạy cuối, toàn bộ PASS.
