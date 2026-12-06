# Lint report — booking-simulator SPEC 4.0.0

- Target: `.sdd/features/booking-simulator/SPEC.md` (v4.0.0, Architecture Profile v1.2.0)
- Baseline: SPEC 3.0.1 (bản sao `history/SPEC-v3.0.1.md`)
- Recommendation: **PENDING HUMAN REVIEW** (lint chạy lại sau khi áp dụng HD-08; đạt, không blocker)

## Kết quả lint

| Kiểm tra | Kết quả |
| :--- | :--- |
| REQ duy nhất/liên tục | PASS — REQ-001..REQ-250, không trùng |
| Mẫu EARS | PASS — không REQ sai mẫu |
| Cụm từ mơ hồ | PASS — không phát hiện |
| AC | PASS — AC-001..AC-131 liên tục; AC `[IN]` mới ở trạng thái BLOCKED |
| Tham chiếu | PASS — không tham chiếu treo |
| Metadata | PASS — SemVer 4.0.0, Status PENDING HUMAN REVIEW |
| Unwanted coverage | PASS — mỗi luồng WHEN mới có IF/THEN (lỗi §6.2) |

Error: 0. Warning: 0.

## Residual risk

- HD-08 đã quyết định AS-19..AS-25 và AS-28; AS-26, AS-27 giữ như SPEC (không nằm trong HD-08).
- Hệ quả của AS-23/24: với `outboundSchemaVersion = "1.1"`, Room Move `MAINTENANCE_REQUIRED`, `CLEANING_AND_MAINTENANCE_REQUIRED` và yêu cầu hỗ trợ được ghi `CONTRACT_INCOMPATIBLE`, không gửi (SPEC §10.5.5). HotelOps chưa xác nhận `1.2`; AC `[IN]` giữ `BLOCKED`.
- Migration là breaking change: bắt buộc Human Migration Gate 7 bước trước khi áp lên `BookingSimulatorDB`.
- Hai REQ cũ dùng "SHALL NOT" (REQ-053, REQ-061) là kế thừa v3 đã duyệt, không đổi.

Agent không tự approve SPEC; Human đã cho phép ghi nhận approval qua `/sdd-review` (HD-08).
