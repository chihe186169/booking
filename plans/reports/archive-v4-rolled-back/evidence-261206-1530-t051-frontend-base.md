# Evidence T051 — Frontend nền: kiểu API, nhãn tiếng Việt, HistoryTimeline

Ngày: 2026-12-06. Chỉ chạm mã trong `web/`; không chạy API, không chạm `BookingSimulatorDB`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Phạm vi | `api-client.ts`: kiểu và hằng cho bốn chiều trạng thái, Guest Support, lịch sử, mô phỏng theo hành động; các hàm `room`, `roomHistory`, `bookingHistory`, `supportCatalog`, `supportRequests`, `createSupportRequest` (header `Idempotency-Key`), `transitionSupport`, `simulateRoomStatus(roomCode, action)`. Mảng tham số (`group`, `occupancy`…) gửi dạng khóa lặp (`indexes: null`) để ASP.NET bind được. `labels.ts`: nhãn và tone cho occupancy, cleaning, maintenance, cờ, danh mục/ưu tiên/trạng thái/hành động hỗ trợ, nhóm lịch sử, hành động mô phỏng, điều kiện phòng nguồn mới, trạng thái gửi mới (`NOT_SENT`, `CONTRACT_INCOMPATIBLE`), loại sự kiện mới. `HistoryTimeline`: mới nhất trước; lọc nhóm, khoảng ngày (giờ Việt Nam), lượt phòng, nguồn; phân trang. `IntegrationDataPage`: bỏ bảng chuyển trạng thái và panel mô phỏng kiểu v3 (mô phỏng chuyển về trang phòng/yêu cầu hỗ trợ); payload mở bằng modal giữa. |
| Giữ lại có chủ đích | `BookingDetailDrawer` và biến thể `drawer` của `Modal` vẫn còn tới khi trang Booking Detail thay thế. Route Room Detail / Booking Detail được thêm cùng trang tương ứng, không tạo trang rỗng. |
| Kiểm thử mới | `labels-v4.test.ts` (phủ nhãn mọi enum, không dùng cụm "phòng bẩn", mô tả giá trị lịch sử), `HistoryTimeline.test.ts` (dựng bộ lọc). Đã xóa `IntegrationDataPage.test.ts` vì bảng chuyển v3 không còn. |
| `npx tsc -b` | PASS |
| `npx vitest run` | 9 file, 67 test PASS |
| `npx oxlint` | 0 error (chỉ cảnh báo fast-refresh có sẵn theo mẫu hiện tại) |

## Post-code review

- Không có hằng danh mục vật tư trong frontend; catalog lấy từ `GET api/rooms/support-catalog`.
- Không dùng cụm "Phòng bẩn"; chiều dọn dùng "Cần dọn".
- Không có mã kế hoạch, số pha hay mã phát hiện trong comment hoặc tên test.
- Rủi ro còn lại: giao diện chưa được kiểm trên trình duyệt thật; thực hiện ở T054.

Status: DONE.
