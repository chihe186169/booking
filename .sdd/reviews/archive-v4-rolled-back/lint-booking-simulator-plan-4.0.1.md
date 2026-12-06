# Lint PLAN — booking-simulator v4.0.1

- Phạm vi: `PLAN.md` §18 (REQ-144..REQ-252) và các dòng bị ảnh hưởng bởi HD-09 (AS-26, R27); không audit toàn project.
- Kết quả: 0 lỗi, 0 cảnh báo (lint chạy một lần).
- Độ phủ: REQ-251 (phòng `OCCUPIED` nhận cập nhật vệ sinh/bảo trì) ánh xạ `Room`, `SimulateRoomStatusHandler`, `ApplyInboundRoomStatusHandler`, nhãn thẻ; REQ-252/REQ-201 ánh xạ `HistoryLinker`, `HistoryQuery`; AC-132..AC-138 có trong §18.8; R27 sửa, R28 thêm; Q19 ghi thư mục baseline đã duyệt; bước 0 nêu manifest SHA-256, không ghi đè baseline, không Git, không bí mật, `RESTORE.md`.
- Nhất quán với SPEC 4.0.1: không còn câu "chặn OCCUPIED" trong §18 (dòng v2 ở §16 bị §18 ghi đè theo quy ước "§18 thắng"); chín exact command và Human Migration Gate giữ nguyên; không thêm controller, package hay module quản lý.
- Rủi ro còn lại: liên kết kế thừa của `HistoryLinker` phụ thuộc thứ tự sự kiện (RR-17, AC-138); AC `[IN]` BLOCKED.
- Trạng thái: PLAN được ghi nhận APPROVED qua `/sdd-review` theo ủy quyền của Human (tranc (Project Owner)) vì lint đạt.
