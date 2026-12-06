# Evidence — T053 Booking Detail, Guest Support, Integration

Ngày: 2026-12-06. Phạm vi: `web/src` (frontend). Không chạm backend, không chạm `BookingSimulatorDB`.

## Thay đổi

- Trang riêng `/bookings/:bookingCode` (`BookingDetailPage`), tab trong URL `?tab=information|support|history`. Thao tác: nhận phòng, trả phòng, hủy, chuyển phòng (`?action=move` mở sẵn hộp thoại).
- Tab Hỗ trợ: `SupportRequestDialog` (hộp thoại căn giữa, catalog lấy từ backend, `Idempotency-Key` sinh một lần mỗi lần mở form) và `SupportRequestList` (nút chuyển bước theo `allowedSupportActions`; Standalone mô phỏng đủ bước, Integrated chỉ tạo và hủy; lý do bắt buộc cho từ chối/hủy, tối đa 500 ký tự).
- Tab Lịch sử: `HistoryTimeline`, danh sách chuyển phòng, danh sách bản ghi tích hợp liên kết sang trang chi tiết.
- Trang `/integration/:direction/:eventId` (`IntegrationEventView`): trạng thái, schema, cảnh báo `CONTRACT_INCOMPATIBLE` kèm `requiredSchemaVersion`, kết quả theo chiều, phân loại trường, payload, tải JSON.
- `IntegrationDataPage`: nút "Chi tiết" thay modal payload; hiển thị schema và ghi chú không gửi/không tự thử lại.
- `BookingsPage`: mã booking và nút mở là liên kết tới trang chi tiết; tạo booking xong chuyển thẳng tới trang chi tiết. Room Board chuyển phòng dùng `/bookings/:code?action=move`.
- Xóa `BookingDetailDrawer`; bỏ biến thể `drawer` khỏi `Modal` (chỉ còn hộp thoại căn giữa).

## Lệnh và kết quả (thư mục `web`)

| Lệnh | Kết quả |
| :--- | :--- |
| `npx tsc -b` | 0 lỗi (đã sửa import `SUPPORT_QUANTITY_MAX` trong `SupportRequestDialog`) |
| `npx oxlint` | 0 error (chỉ warning `only-export-components`/hook có sẵn) |
| `npx vitest run` | 12 file, 87 test PASS |
| `npm run build` | PASS |

## Post-code review

- Không còn chuỗi "Phòng bẩn"; không có mã task/plan/finding trong mã nguồn `web/src`.
- Catalog hỗ trợ không hard-code: danh mục vật phẩm đến từ `api.supportCatalog`; các chuỗi "Vệ sinh" còn lại là nhãn chiều Cleaning.
- Tạo yêu cầu chỉ bật khi booking IN_HOUSE; backend là nguồn quyết định cuối (`SUPPORT_NOT_ELIGIBLE`).
- Standalone mô phỏng mọi bước; Integrated chỉ tạo và hủy; tạo yêu cầu không đổi trạng thái phòng.
- Không còn tham chiếu `?booking=` trong `web/src`. Còn 3 chỗ trong `web/e2e/booking-information.spec.ts` (dòng 123, 146, 178) dùng URL cũ; cập nhật ở T054.

## Còn lại

- Kiểm tra trình duyệt thật (Playwright, ảnh chụp 1440/390) thực hiện ở T054.
