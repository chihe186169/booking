# Evidence T048 — Guest Support

Ngày: 2026-12-06. Kiểm thử chỉ dùng bộ nhớ giả hoặc DB cô lập `BookingSimulatorDB_Test_<guid>`; không chạm `BookingSimulatorDB`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Phạm vi | Tạo (Idempotency-Key 24 giờ), chuyển trạng thái theo ma trận, hủy, mô phỏng Standalone, truy vấn; lỗi ``SUPPORT_NOT_ELIGIBLE``/``SUPPORT_REQUEST_STATE_INVALID``/``SIMULATION_NOT_ALLOWED`` (409) và ``SUPPORT_REQUEST_NOT_FOUND`` (404). Không tự hủy khi chuyển/trả phòng; tạo yêu cầu không đổi trạng thái phòng; không gửi PII. |
| Ghi chú | Integrated chỉ cho tạo và hủy; lỗi mô phỏng ở Integrated là ``SIMULATION_NOT_ALLOWED``. |
| `dotnet build BookingSimulator.slnx` | PASS, 0 error |
| `dotnet test BookingSimulator.slnx` | 318 PASS, 0 fail, 2 SKIP (AC `[IN]` thật, vẫn BLOCKED, không tính PASS) |

## Post-code review

- Kiến trúc: Interface gọi UseCase, UseCase phụ thuộc port, Infra triển khai port; không có truy cập DB từ controller.
- Không thêm package, framework hay lệnh ngoài Architecture Profile.
- Không có mã kế hoạch, số pha hay mã phát hiện trong comment, tên test hoặc tên migration.
- Rủi ro còn lại: chưa kiểm trên `BookingSimulatorDB`; migration thật chặn tới Human Migration Gate.

Status: DONE.
