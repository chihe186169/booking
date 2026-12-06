# Evidence T046 — Vòng đời phòng, Room Board, mô phỏng và inbound cho phòng OCCUPIED

Ngày: 2026-12-06. Kiểm thử chỉ dùng bộ nhớ giả hoặc DB cô lập `BookingSimulatorDB_Test_<guid>`; không chạm `BookingSimulatorDB`.

| Hạng mục | Kết quả |
| :--- | :--- |
| Phạm vi | Room Board có bộ lọc theo chiều (AND giữa chiều, OR trong chiều) và bộ đếm theo chiều; mô phỏng dạng hành động; phòng OCCUPIED nhận mô phỏng/inbound hợp lệ về vệ sinh và bảo trì mà không thành READY; ``ROOM_STATE_CONFLICT`` chỉ cho OOS trên phòng OCCUPIED (AS-26). |
| Ghi chú | Kỳ vọng v3 đổi có chủ đích: bỏ cổng READY-only của mô phỏng; inbound MAINTENANCE/DIRTY trên OCCUPIED được áp dụng; READY legacy xóa OOS. |
| `dotnet build BookingSimulator.slnx` | PASS, 0 error |
| `dotnet test BookingSimulator.slnx` | 318 PASS, 0 fail, 2 SKIP (AC `[IN]` thật, vẫn BLOCKED, không tính PASS) |

## Post-code review

- Kiến trúc: Interface gọi UseCase, UseCase phụ thuộc port, Infra triển khai port; không có truy cập DB từ controller.
- Không thêm package, framework hay lệnh ngoài Architecture Profile.
- Không có mã kế hoạch, số pha hay mã phát hiện trong comment, tên test hoặc tên migration.
- Rủi ro còn lại: chưa kiểm trên `BookingSimulatorDB`; migration thật chặn tới Human Migration Gate.

Status: DONE.
