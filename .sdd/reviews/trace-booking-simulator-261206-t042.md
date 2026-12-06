# Trace Report — booking-simulator REQ-117..REQ-143 (T042, 2026-12-06)

Spec 3.0.1 · Plan 3.0.0 · Tasks 3.0.0 · read-only trace (chỉ thêm comment `@ears`, không đổi logic).

## Kết quả

| Kiểm tra | Kết quả |
| :--- | :--- |
| REQ trong Spec | 143 (REQ-117..143 = 27 mục FR-15) |
| REQ-117..143 có `@ears` trong `src/` hoặc `web/src` | 27/27 COVERED |
| `@ears` tham chiếu REQ không tồn tại (orphan) | 0 |
| Plan/Tasks tham chiếu REQ-117..143 | Có, theo dải (`REQ-117..REQ-143`) và theo từng REQ |
| `@ears` bổ sung ở T042 | REQ-130 (BookingGuestInfo.Validate, WalkInHandler), REQ-134 (CreateReservationHandler, WalkInHandler), REQ-135 (RoomMove/Cancel/CheckOut), REQ-137 (OutboundEventFactory.Create), REQ-138 (BookingQuery.GetByCodeAsync, BookingsPage), REQ-143 (migration BookingInformation) |
| Sửa tham chiếu sai | `BookingDetailDrawer.tsx`: `#REQ-143` → `#REQ-138` (drawer hiển thị chi tiết, không phải migration) |
| Build sau khi thêm comment | PASS, 0 warning, 0 error |

## Phát hiện (không chặn nhưng cần Human disposition)

- **TRACE-T1 (test → REQ):** tên test không chứa literal `REQ-XXX` hoặc `AC-073..091`; liên kết test ↔ REQ dựa trên tên test, file test theo task và evidence trong `plans/reports/`. Không có REQ nào bị xác định là MISSING TEST theo evidence chạy test (255 PASS backend, 58 Vitest, 8 E2E), nhưng truy vết tự động theo literal id chưa đạt. Không refactor trong T042 (ngoài phạm vi).
- Không có STALE/DRIFT mới; AC `[IN]` vẫn BLOCKED.

## Human Final Review

- Status: APPROVED
- Decision: TRACE-T1 được chấp nhận như giới hạn truy vết literal-ID; không refactor test (theo quyết định Human Final Review T042)
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-06T12:46:00+07:00
- Follow-up: Xem post-code-booking-simulator-261206-t042.md; đóng giai đoạn v3, không đổi code thêm
