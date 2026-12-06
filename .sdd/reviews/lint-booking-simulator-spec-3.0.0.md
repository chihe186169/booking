# Lint — booking-simulator SPEC v3.0.0 (DRAFT)

- Ngày: 2026-12-06
- Phạm vi: delta v3.0.0 (REQ-117..REQ-143, NFR-018/019, AC-073..AC-091, §5.6/§5.7, RR-09..RR-11). Không lint lại nội dung v2.0.0 đã PASS (`lint-booking-simulator-spec-2.0.0.md`).

## Kết quả

| Kiểm tra | Kết quả |
| :--- | :--- |
| Header | Version `3.0.0`, Status `DRAFT` |
| REQ liên tục, duy nhất | REQ-001..REQ-143, 143 định nghĩa, không trùng, không thiếu; không có tham chiếu REQ > 143 |
| AC duy nhất | 91 dòng AC, không trùng |
| EARS (REQ-117..REQ-143) | Mỗi REQ có `SHALL`; Unwanted đều `IF … THEN`; Event-driven đều `WHEN`; Ubiquitous đều `The Booking Simulator SHALL`. 0 vi phạm |
| Cụm từ mơ hồ | 0 |
| Unwanted coverage | Happy path có Unwanted tương ứng: REQ-117→118, 119→120, 121→122, 123→124, 125→126, 127→128, 129→130, 131→132, 133→134 |
| Bảng tổng hợp §3.15, traceability §7.5 | Đã thêm FR-15 |
| Migration, rollback, risk (major) | §5.7, RR-09..RR-11 |

## Cảnh báo (không chặn)

- W-1 (đã xử lý): AS-12..AS-18 được Human xác nhận tại HD-05.
- Sửa sau lint lần 2: REQ-132 nêu thứ tự lỗi (trạng thái/phòng/ngày trước lỗi giấy tờ); REQ-138 làm rõ response chỉ trả giá trị đã che.
- W-2: Thứ tự mục §7.4b đứng trước §7.5 (đặt tên để không đổi số mục cũ).
- W-3: Chưa có REQ riêng cho nội dung nhãn tiếng Việt từng trường (được bao bởi REQ-139..REQ-141); PLAN sẽ chi tiết hóa.

## AI Recommendation — PENDING HUMAN REVIEW

- Scope: delta SPEC v3.0.0.
- Recommendation: không có lỗi EARS/metadata; có thể chuyển Human review.
- Residual risk: AS-12..AS-18 chưa được xác nhận; AC `[IN]` vẫn BLOCKED.

## Human Final Review

- Status: PENDING
- Decision: —
- Reviewer: —
- Reviewed at: —
- Follow-up: —

## Cập nhật sau lint (SPEC 3.0.1, HD-06)

- Patch REQ-131, REQ-132, REQ-136, AC-082, AC-084: nhận phòng booking cũ có thể bổ sung số điện thoại còn thiếu. Kiểm lại: 143 REQ liên tục không trùng, 91 AC không trùng; REQ-131 (WHEN…SHALL) và REQ-132 (IF…THEN…SHALL) đúng EARS. Human xác nhận patch khi duyệt TASKS v3.0.0.
