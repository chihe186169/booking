# Evidence T052 — Room Board, Room Detail, Room Move, Simulation

Ngày: 2026-12-06. Chỉ chạm mã trong `web/`; không chạy API mới, không chạm `BookingSimulatorDB`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Phạm vi | Room Board lọc theo bốn chiều (chip có số đếm, lưu trong URL: `occupancy`, `cleaning`, `maintenance`, `flag`); ô phòng hiện badge từng chiều; mã phòng liên kết tới `/rooms/:roomCode`. Trang Room Detail: bốn chiều, booking hiện tại/sắp tới, yêu cầu hỗ trợ đang mở, lịch sử phòng. `RoomMoveDialog` (modal giữa): phòng đích, 5 điều kiện phòng nguồn, xác nhận chưa dùng, lý do bắt buộc 1–500, xem trước kết quả. `SimulationDialog`: chỉ liệt kê hành động hợp lệ theo trạng thái; nút mô phỏng bị vô hiệu kèm giải thích ở chế độ Integrated. |
| Thay thế | `MovePanel` trong `BookingDetailDrawer` được thay bằng `RoomMoveDialog`; test cũ của drawer về quy tắc chuyển phòng v3 đã xóa vì quy tắc v4 thay thế (lý do bắt buộc ở mọi nhánh). |
| Kiểm thử mới | `simulation-actions.test.ts`, `room-move.test.ts`, `room-filters.test.ts` (gồm vòng URL). |
| `npx tsc -b` | PASS |
| `npx oxlint` | 0 error (chỉ cảnh báo fast-refresh có sẵn) |
| `npx vitest run` | 11 file, 80 test PASS |
| `npm run build` | PASS (2380 module) |

## Post-code review

- Không dùng cụm "Phòng bẩn"; chiều dọn hiển thị "Cần dọn" (cả hộp xác nhận trả phòng).
- Danh mục vật tư không hard-code; lấy từ backend.
- Không có mã kế hoạch, số pha hay mã phát hiện trong comment hoặc tên test.
- Bảng hành động mô phỏng phản chiếu bảng chuyển hợp lệ của backend; backend vẫn là nơi quyết định cuối.
- Liên kết `/bookings/:code` chưa có trang tới khi hoàn thành Booking Detail; route catch-all tạm chuyển về `/`.
- Rủi ro còn lại: chưa kiểm trên trình duyệt thật; thực hiện ở bước kiểm thử E2E.

Status: DONE.
