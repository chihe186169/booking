# Lint TASKS — booking-simulator v4.0.0

Ngày: 2026-12-06. Phạm vi: Nhóm 10 (T043..T056) so với SPEC v4.0.1 và PLAN v4.0.1.

| Kiểm tra | Kết quả |
| :--- | :--- |
| Đủ 13 trường bắt buộc cho mỗi task | PASS (14/14 task) |
| Dependency chỉ trỏ tới task đứng trước, không vòng | PASS |
| Mọi REQ được trích dẫn tồn tại trong SPEC; REQ-144..REQ-252 đều được ít nhất một task tham chiếu | PASS (0 thiếu) |
| Mọi AC được trích dẫn tồn tại trong SPEC; AC-092..AC-138 đều được tham chiếu | PASS (0 thiếu) |
| Không task nào áp migration thật trước T056 (`database update` chỉ ở T056) | PASS |
| Human Checkpoint: T043, T055, T056 | PASS |
| Task frontend dùng `ak:frontend-design`; Playwright `workers: 1`, DB cô lập | PASS |

Errors: 0. Warnings: 0. Chưa có lỗi cần sửa wording/dependency.

Ghi chú: kiểm tra phủ REQ/AC theo tham chiếu trong task (khoảng `A..B` được mở rộng); phủ ở mức test/code do `/sdd-trace` ở T056 xác nhận.
