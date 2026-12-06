# Claude Memory Edit — `booking-simulator`

## AI Agent Recommendation

- **Status:** PENDING HUMAN REVIEW
- **Scope:** `CLAUDE.md` (bộ nhớ kiến trúc cho con người) đang mô tả baseline TypeScript + Node.js, không còn khớp `.sdd/architecture-profile.md` v1.2.0 `APPROVED`. Đề nghị đồng bộ tối thiểu, không viết lại toàn bộ file.
- **Recommendation:** Chỉ sửa các mục sau: (1) `## Mục đích` — nêu rõ repository chỉ triển khai Booking Simulator, HotelOps/Housekeeping là external system; (2) thêm khối `## Ranh giới phạm vi` chứa nguyên văn quy tắc dài hạn; (3) `### Clean Architecture` — thay layout TypeScript bằng layout thật `src/BookingSimulator.Api/{Domain,UseCase,Interface,Infra,Shared}`; (4) thêm `### Tech stack` với binding đã approved (ASP.NET Core Web API, C#, React + TypeScript, SQL Server, monolith, REST hai chiều); (5) `### Cấu trúc chính` — cập nhật `src/`, `tests/`, `web/`, `BookingSimulator.slnx`; (6) `## Quy ước và anti-pattern` — sửa quy ước đặt tên và `@ears` cho đúng C#/TypeScript. Không đổi các mục governance còn lại.
- **Evidence:** `.sdd/architecture-profile.md` v1.2.0 APPROVED (2026-12-05T23:47:10+07:00); scaffold thật `BookingSimulator.slnx`, `src/BookingSimulator.Api/`, `tests/BookingSimulator.Api.Tests/`, `web/`; `CONSTITUTION.md` ARCH-01; `SPEC.md` v1.0.2 APPROVED & LOCKED (phạm vi Simulator, Out-of-Scope cấm module Housekeeping).
- **Risks and assumptions:** (a) Sửa lan sang governance ngoài phạm vi sẽ làm mất hiệu lực các rule không liên quan — nên giới hạn đúng danh sách trên; (b) `CLAUDE.md` chỉ là bộ nhớ cho người đọc, không cấp quyền thực thi; Agent vẫn đọc Architecture Profile; (c) quy ước `kebab-case` cho mọi tệp xung đột với convention C# — cần nêu ngoại lệ cho `.cs`; (d) mục `Template lifecycle` và bảng `docs/` vẫn còn mô tả template nhưng không thuộc phạm vi sửa của thay đổi này.
- **Alternatives considered:** (1) Viết lại toàn bộ `CLAUDE.md` theo project mới — bị loại vì xóa governance còn hiệu lực và vượt scope; (2) giữ nguyên `CLAUDE.md` và chỉ dựa vào Architecture Profile — bị loại vì drift đã được xác nhận và gây hiểu nhầm cho người đọc; (3) tách `CLAUDE.md` thành nhiều file theo folder — bị loại vì over-engineering cho repository một feature.
- **Required human decision:** Xác nhận danh sách sáu thay đổi trên là toàn bộ phạm vi sửa `CLAUDE.md`, kèm nguyên văn quy tắc ranh giới phạm vi.

## Human Final Review
- Status: APPROVED
- Decision: Phê duyệt đồng bộ `CLAUDE.md` đúng sáu thay đổi nêu trên và không mở rộng: chỉ cập nhật ASP.NET Core Web API, C#, React + TypeScript, SQL Server, monolith, REST hai chiều và phát biểu phạm vi dự án; gỡ mô tả backend Node.js/TypeScript; thêm nguyên văn quy tắc dài hạn "Repository này chỉ triển khai Booking Simulator. HotelOps và Housekeeping là external systems. Không tái triển khai nghiệp vụ nội bộ của HotelOps trong repository này."; không viết lại toàn bộ `CLAUDE.md` và không đổi governance không liên quan. Quyết định này do Human nêu trực tiếp trong yêu cầu thực thi; Agent chỉ ghi nhận, không tự phê duyệt nội dung mới.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-05T23:48:01+07:00
- Follow-up: `/sdd-plan --feature=booking-simulator`
