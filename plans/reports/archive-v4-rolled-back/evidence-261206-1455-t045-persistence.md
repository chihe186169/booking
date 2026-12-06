# Evidence T045 — Persistence: EF mapping và migration MultiDimensionalRoomStatus

Ngày: 2026-12-06. Kiểm thử chỉ dùng bộ nhớ giả hoặc DB cô lập `BookingSimulatorDB_Test_<guid>`; không chạm `BookingSimulatorDB`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Phạm vi | Mapping EF cho các chiều mới, bảng hỗ trợ và lịch sử; migration ``20261206073156_MultiDimensionalRoomStatus`` kèm backfill từ ``RoomStatus`` cũ. |
| Ghi chú | Test ``MultiDimensionalRoomStatusMigrationTests`` kiểm backfill mọi trạng thái cũ và bảo toàn dữ liệu trên DB cô lập. Diễn tập trên bản khôi phục của backup thật và script idempotent nằm trong báo cáo Migration Gate; migration KHÔNG áp lên ``BookingSimulatorDB``. |
| `dotnet build BookingSimulator.slnx` | PASS, 0 error |
| `dotnet test BookingSimulator.slnx` | 318 PASS, 0 fail, 2 SKIP (AC `[IN]` thật, vẫn BLOCKED, không tính PASS) |

## Post-code review

- Kiến trúc: Interface gọi UseCase, UseCase phụ thuộc port, Infra triển khai port; không có truy cập DB từ controller.
- Không thêm package, framework hay lệnh ngoài Architecture Profile.
- Không có mã kế hoạch, số pha hay mã phát hiện trong comment, tên test hoặc tên migration.
- Rủi ro còn lại: chưa kiểm trên `BookingSimulatorDB`; migration thật chặn tới Human Migration Gate.

Status: DONE.
