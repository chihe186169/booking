# Trace Report — booking-simulator REQ-144..REQ-252 (T056, 2026-12-06)

Spec 4.0.1 (APPROVED & LOCKED) · Plan 4.0.1 · Tasks 4.0.0 · phạm vi: 109 REQ (REQ-144..REQ-252), không có REQ nào ngoài dải.

## Phương pháp

- SPEC → code: tìm literal `REQ-NNN` trong `src/` và `web/src/` (bỏ `bin`, `obj`, `node_modules`, `Migrations`), tức comment `@ears` hoặc JSDoc tương ứng.
- SPEC → test: tìm literal `REQ-NNN`/`AC-NNN` trong `tests/` và `web/src/**/*.test.*`; ghi nhận theo nhóm qua ma trận FR→AC của SPEC và tên lớp test.
- Lệnh đếm: script chỉ đọc (PowerShell) chạy ngày 2026-12-06; kết quả bên dưới.

## Kết quả

| Chỉ số | Giá trị |
| :--- | ---: |
| REQ trong SPEC 4.0.1 (≥ 144) | 109 |
| REQ có tham chiếu literal trong mã nguồn (`@ears`) | 50 |
| REQ không có tham chiếu literal trong mã nguồn | 59 |
| Literal `REQ-144..252` trong test | 0 |
| REQ không có hành vi tương ứng ở mã nguồn (orphan hợp đồng) | không phát hiện theo nhóm; chưa kiểm từng REQ |

59 REQ không có literal: 144, 151, 153, 156–158, 161–163, 165, 166, 168–171, 180, 182, 187–193, 195–199, 201–203, 206–216, 219, 224, 229, 234, 237–240, 242–248, 250.

## Phân loại

- **COVERED theo literal (50 REQ):** có `@ears` trỏ về SPEC trong mã nguồn.
- **Chưa truy vết literal (59 REQ):** hành vi nằm trong các nhóm đã có test (xUnit 318 PASS, Vitest 87 PASS, Playwright 8 PASS) và ma trận FR→AC của SPEC, nhưng báo cáo này **không** khẳng định từng REQ được kiểm chứng riêng. Nhóm này gồm nhiều yêu cầu thuộc UI/UX, trình bày, nhãn tiếng Việt, migration/backfill (REQ-241..248) và hành vi chỉ kiểm bằng trình duyệt. Cần Human disposition (xem TRACE-T1).
- **TRACE-T1:** tên test không chứa literal `REQ-XXX`/`AC-XXX` nên không thể truy vết tự động test ↔ REQ; đã ghi nhận ở T042 (KI-T042-01), không refactor test trong T056.
- **Không tuyên bố COVERED cho 59 REQ trên.** Đề xuất xử lý không bắt buộc cho T056: bổ sung `@ears` hoặc ánh xạ REQ → test thành task riêng sau khi Human quyết định.

## AC `[IN]`

AC cần HotelOps thật (AC-022, 023, 030–033 và hai test `Real_hotelops_*`) giữ BLOCKED, không tính PASS.

## Kết luận

Trace không đạt mức "mọi REQ có literal"; 50/109 có literal, 59/109 chỉ theo nhóm. Đây là rủi ro còn lại cần Human disposition, không phải chặn kỹ thuật của migration hay chín command.
