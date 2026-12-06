# Evidence T049 — Tích hợp: schema 1.2 đề xuất, ContractCompatibility, inbound hỗ trợ

Ngày: 2026-12-06. Kiểm thử chỉ dùng bộ nhớ giả hoặc DB cô lập `BookingSimulatorDB_Test_<guid>`; không chạm `BookingSimulatorDB`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Phạm vi | Outbound mặc định 1.1, 1.2 PROPOSED qua cấu hình ``Integration:OutboundSchemaVersion``; ``ContractCompatibility`` + ``CONTRACT_INCOMPATIBLE`` giữ payload 1.2 đầy đủ, không gửi, không tự retry, gửi lại thủ công chỉ khi cấu hình 1.2; inbound nhận 1.0/1.1/1.2 và ``guest-support-status``. |
| Ghi chú | Dưới cấu hình 1.1: Room Move ``MAINTENANCE_REQUIRED``/``CLEANING_AND_MAINTENANCE_REQUIRED``, CHECK_OUT còn nghĩa vụ bảo trì/OOS và mọi sự kiện hỗ trợ trở thành ``CONTRACT_INCOMPATIBLE``. ``CONTRACT_INCOMPATIBLE`` ánh xạ HTTP 409. Standalone không bao giờ gửi tới HotelOps. |
| `dotnet build BookingSimulator.slnx` | PASS, 0 error |
| `dotnet test BookingSimulator.slnx` | 318 PASS, 0 fail, 2 SKIP (AC `[IN]` thật, vẫn BLOCKED, không tính PASS) |

## Post-code review

- Kiến trúc: Interface gọi UseCase, UseCase phụ thuộc port, Infra triển khai port; không có truy cập DB từ controller.
- Không thêm package, framework hay lệnh ngoài Architecture Profile.
- Không có mã kế hoạch, số pha hay mã phát hiện trong comment, tên test hoặc tên migration.
- Rủi ro còn lại: chưa kiểm trên `BookingSimulatorDB`; migration thật chặn tới Human Migration Gate.

Status: DONE.
