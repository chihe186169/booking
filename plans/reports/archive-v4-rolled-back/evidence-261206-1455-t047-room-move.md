# Evidence T047 — Room Move năm nhánh và lịch sử có liên kết

Ngày: 2026-12-06. Kiểm thử chỉ dùng bộ nhớ giả hoặc DB cô lập `BookingSimulatorDB_Test_<guid>`; không chạm `BookingSimulatorDB`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Phạm vi | Năm giá trị ``sourceRoomCondition``; ``reason`` 1–500 ký tự bắt buộc cho cả năm nhánh; lịch sử phòng ghi ``RoomHistoryLink`` tường minh. |
| Ghi chú | Kỳ vọng v3 đổi có chủ đích: ``reason`` bắt buộc cho mọi nhánh. Lịch sử booking dùng ``RoomHistoryEvent`` làm nguồn duy nhất (``RoomMoveHistory`` không có mã riêng). |
| `dotnet build BookingSimulator.slnx` | PASS, 0 error |
| `dotnet test BookingSimulator.slnx` | 318 PASS, 0 fail, 2 SKIP (AC `[IN]` thật, vẫn BLOCKED, không tính PASS) |

## Post-code review

- Kiến trúc: Interface gọi UseCase, UseCase phụ thuộc port, Infra triển khai port; không có truy cập DB từ controller.
- Không thêm package, framework hay lệnh ngoài Architecture Profile.
- Không có mã kế hoạch, số pha hay mã phát hiện trong comment, tên test hoặc tên migration.
- Rủi ro còn lại: chưa kiểm trên `BookingSimulatorDB`; migration thật chặn tới Human Migration Gate.

Status: DONE.
