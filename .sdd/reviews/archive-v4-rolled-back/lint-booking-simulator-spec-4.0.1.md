# Lint report — booking-simulator SPEC 4.0.1

- Target: `.sdd/features/booking-simulator/SPEC.md` (v4.0.1, Architecture Profile v1.2.0)
- Baseline: SPEC 4.0.0 (bản sao `history/SPEC-v4.0.0.md`)
- Recommendation: **PENDING HUMAN REVIEW** (lint chạy một lần sau khi áp dụng HD-09; đạt, không blocker)

## Kết quả lint

| Kiểm tra | Kết quả |
| :--- | :--- |
| REQ duy nhất/liên tục | PASS — REQ-001..REQ-252, không trùng, không thiếu |
| Mẫu EARS | PASS — REQ-251 (State-driven), REQ-252 (Ubiquitous) và các REQ sửa đúng mẫu |
| Cụm từ mơ hồ | PASS — không phát hiện |
| AC | PASS — AC-001..AC-138 liên tục; AC `[IN]` mới BLOCKED tới khi có HotelOps thật |
| Tham chiếu | PASS — REQ-093/149/220 trỏ REQ-251; REQ-201 trỏ REQ-252; §3.25 có dòng REQ-093 |
| Mâu thuẫn | PASS — không còn câu "từ chối mọi thay đổi khi OCCUPIED" (rà soát §3, §5, §6, §7, §10) |
| Metadata | PASS — SemVer 4.0.1 (patch), Status PENDING HUMAN REVIEW |
| Unwanted coverage | PASS — REQ-093 và REQ-220 giữ nhánh IF/THEN; REQ-251/252 có AC-132..AC-138 |

Error: 0. Warning: 0.

## Residual risk

- RR-17: liên kết lịch sử kế thừa sai booking khi hai booking liên tiếp hoặc sự kiện sai thứ tự; giảm nhẹ bằng liên kết ghi lúc phát sinh và AC-134..AC-138.
- Hai REQ cũ dùng "SHALL NOT" (REQ-053, REQ-061) là kế thừa v3, không đổi.
- AC `[IN]` mới vẫn BLOCKED. Migration vẫn qua Human Migration Gate 7 bước.

Agent không tự approve SPEC; Human đã cho phép ghi nhận approval qua `/sdd-review` (HD-09).
