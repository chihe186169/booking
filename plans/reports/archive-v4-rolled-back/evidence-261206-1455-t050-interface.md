# Evidence T050 — Interface: controller, DTO, OpenAPI và hồi quy backend

Ngày: 2026-12-06. Kiểm thử chỉ dùng bộ nhớ giả hoặc DB cô lập `BookingSimulatorDB_Test_<guid>`; không chạm `BookingSimulatorDB`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Phạm vi | Endpoint mới: ``GET api/rooms/{code}``, ``/history``, ``/support-requests``, ``GET api/rooms/support-catalog``; ``GET api/bookings/{code}/history``, ``/support-requests``, ``POST .../support-requests`` (header ``Idempotency-Key``), ``POST .../support-requests/{requestCode}/status`` và ``/cancel``; ``POST api/integration/guest-support-status`` (API Key); ``GET api/integration/events/{id}`` trả thêm ``resultByDimension`` cho inbound. Room Board lọc theo ``occupancy[]``, ``cleaning[]``, ``maintenance[]``, ``blocked``, ``outOfService``, ``openIssue``, ``openSupport``. Controller chỉ gọi use case; không truy cập DB. |
| Ghi chú | Test mới: ``RoomHistoryAndDetailQueryTests`` (8), ``InboundRequestValidationTests`` (15, gồm chấp nhận schema 1.0/1.1/1.2 và từ chối phiên bản khác). Kỳ vọng v3 đổi có chủ đích: ghi ở T046–T049; ``NOT_SENT`` không còn dùng; danh sách migration chờ cập nhật. |
| `dotnet build BookingSimulator.slnx` | PASS, 0 error |
| `dotnet test BookingSimulator.slnx` | 318 PASS, 0 fail, 2 SKIP (AC `[IN]` thật, vẫn BLOCKED, không tính PASS) |

## Post-code review

- Kiến trúc: Interface gọi UseCase, UseCase phụ thuộc port, Infra triển khai port; không có truy cập DB từ controller.
- Không thêm package, framework hay lệnh ngoài Architecture Profile.
- Không có mã kế hoạch, số pha hay mã phát hiện trong comment, tên test hoặc tên migration.
- Rủi ro còn lại: chưa kiểm trên `BookingSimulatorDB`; migration thật chặn tới Human Migration Gate.

Status: DONE.
