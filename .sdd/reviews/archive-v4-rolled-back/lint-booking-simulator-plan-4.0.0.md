# Lint PLAN — booking-simulator v4.0.0

- Phạm vi: `PLAN.md` §18 (REQ-144..REQ-250) và phần v3 bị ảnh hưởng trực tiếp; không audit toàn project.
- Kết quả: 0 lỗi, 0 cảnh báo sau khi sửa (xem "Đã điều chỉnh").
- Độ phủ: REQ-144..REQ-250 đều được ánh xạ trong §18.1/§18.2/§18.8; Q14–Q19 và R18–R27 đầy đủ; chín exact command của Architecture Profile giữ nguyên; Human Final Review ở `PENDING`.
- Đã điều chỉnh: §18.2 thay drawer, trang Support toàn cục và mục sidebar bằng `BookingDetailPage`, `RoomDetailPage` và modal theo SPEC FR-21; bỏ endpoint thao tác khai thác và `SupportRequestsController` không có trong SPEC; Room Move là một nhóm radio năm lựa chọn; §18.6 thêm ma trận tương thích và bất biến hợp đồng (không rollback, không tự retry, cùng `eventId`, lý do tiếng Việt); §18.7 thêm bước 0 bảo toàn baseline v3 ngoài repository.
- Rủi ro còn lại: nhãn lý do `CONTRACT_INCOMPATIBLE` tiếng Việt cần Human đọc lại khi nghiệm thu giao diện; baseline v3 phụ thuộc thư mục do Human chỉ định (Q19); AC `[IN]` BLOCKED.
- Trạng thái: PENDING HUMAN REVIEW (Agent không tự phê duyệt PLAN).
