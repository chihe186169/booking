# Lint — booking-simulator SPEC v2.0.0

- Ngày: 2026-12-06
- Đối tượng: `.sdd/features/booking-simulator/SPEC.md` v2.0.0 (`DRAFT` — `PENDING HUMAN REVIEW`)
- Phạm vi: kiểm tra giới hạn theo chỉ đạo của Human (không full audit)

## Kết quả

| Kiểm tra | Kết quả |
| :--- | :--- |
| REQ ID duy nhất, liên tục | PASS — REQ-001..REQ-116, không trùng |
| AC ID duy nhất, liên tục | PASS — AC-001..AC-072, không trùng |
| Truy vết REQ↔AC (§7.5) | PASS — mọi REQ/AC có trong bảng (đã mở rộng range) |
| EARS cho REQ-098..REQ-116 | PASS — đều có `SHALL` và mẫu EARS |
| 8 RoomStatus nhất quán | PASS — §5.1, REQ-098, AC-054, §10.3 |
| 4 nhánh Room Move | PASS — §5.1, REQ-035, REQ-100..REQ-106, §10.2, AC-059..AC-065 |
| Migration / ánh xạ enum | PASS — §5.4 bước 0–5 + Rollback, AC-055; v1.0.3 lưu tại `history/SPEC-v1.0.3.md` |
| Readiness / integration contract | PASS — REQ-059, REQ-110, REQ-115, §10.2 (schema 1.1), §10.3 (1.0/1.1) |
| Ghi nhận Human Decision | PASS — HD-01, HD-02, HD-03.1..HD-03.5 tại §0 |
| `AVAILABLE` không còn là trạng thái hoạt động | PASS — tham chiếu còn lại chỉ cho migration, lịch sử, từ chối inbound, lý do |

## Sửa tối thiểu trong phạm vi khi lint

1. §10.2: lịch sử sự kiện Standalone phản ánh đúng trạng thái thực tế; dữ liệu mô phỏng không gửi sang HotelOps thật (HD-03.5).
2. AC-067: thêm trường hợp Cancellation không ghi đè `MAINTENANCE`/`DIRTY` (HD-03.4).

## Rủi ro còn lại

- AS-01..AS-10 (v1.0.x) giữ nguyên disposition cũ; không kiểm tra lại (ngoài phạm vi giới hạn).
- AC `[IN]` giữ `BLOCKED` tới khi có HotelOps thật.

## Human Final Review

- Status: PENDING
