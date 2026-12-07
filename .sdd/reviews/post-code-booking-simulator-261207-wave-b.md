# Post-code Review — booking-simulator đợt B (2026-12-07)

SPEC 3.2.0 (`APPROVED & LOCKED`) · PLAN 3.2.0 (`APPROVED`) · TASKS 3.2.0 (T059, T060)

Đây là snapshot tại thời điểm hoàn thành đợt B, không phải bản hoàn thành toàn bộ v3.2.0.

## Changed boundary

Chỉ frontend và artifact SDD; không đổi backend, API, payload, database, migration hay dependency.

- `web/src/`: `App.tsx`, `components/AppLayout.tsx`, `components/BookingDetailDrawer.tsx` (+test), `pages/BookingDetailPage.tsx` (mới), `pages/BookingsPage.tsx`, `pages/RoomBoardPage.tsx`, `lib/labels.ts`.
- Test và cấu hình test: `web/e2e/app-shell.spec.ts`, `booking-information.spec.ts`, `room-turnover-loop.spec.ts`; `web/vite.config.ts` (Vitest `pool: vmThreads`).
- `.sdd/`: SPEC, PLAN, TASKS, `history/` v3.1.0, review này và báo cáo delivery.

## AI Agent Recommendation

- Status: PENDING HUMAN REVIEW
- Scope: REQ-166, REQ-167, REQ-182..REQ-184; AC-094, AC-095, AC-118..AC-120.
- Recommendation: chấp thuận phần `[SA]` của đợt B; giữ phần `[IN]` của AC-094, AC-095 ở BLOCKED.
- Evidence:

| Kiểm tra (`web/`) | Kết quả |
| :--- | :--- |
| `npm run typecheck` | PASS |
| `npm run lint` | PASS, 0 error; warning `only-export-components` |
| `npm run test` | 61/61 PASS (8 file) |
| `npm run build` | PASS |
| `npm run test:e2e` (DB cô lập, đã DROP) | 12/12 PASS |
| `npm run test:e2e -- app-shell` (thêm test REQ-184, không cần DB) và `typecheck` | 2/2 PASS; PASS |
| `dotnet build` / `dotnet test` | N/A — backend không đổi, không chạy lại |
| AC `[IN]` (HotelOps thật) | BLOCKED — không tính PASS |

Các lệnh trên (trừ dòng REQ-184) chạy sau lần sửa source cuối; source ứng dụng không đổi từ đó.

- Trace: AC-094/095 → `BookingDetailDrawer.test.ts`, `room-turnover-loop.spec.ts`; AC-118..120 → `booking-information.spec.ts`; REQ-184 → `app-shell.spec.ts`. `/sdd-lint` PASS cho SPEC 3.2.0. `/sdd-sync` N/A (registry và shared context không đổi).
- Audit: không thấy secret, connection string, token hay file cấm trong diff; không đổi ranh giới layer hay quyền truy cập dữ liệu.
- Risks and assumptions:
  - WARNING: REQ-182..REQ-184 chưa có `@ears` trong code.
  - Một số nhánh chỉ được Human nghiệm thu thủ công, chưa có test tự động: mở booking từ danh sách (AC-118), hai lựa chọn "chưa sử dụng"/"bảo trì" qua giao diện (AC-094), chỉ báo chế độ khi sidebar thu gọn (AC-120).
  - `.sdd/README.md` (registry) vẫn mô tả mốc v3.0.x.
  - T061..T071 (đợt C, D) chưa triển khai.
- Alternatives considered: chạy lại toàn bộ test — không cần vì source ứng dụng không đổi.
- Required human decision: APPROVED / REVISE / REJECTED cho đợt B.

## Human Final Review

- Status: APPROVED
- Decision: APPROVED Wave B. Đã nghiệm thu giao diện và đồng ý các thay đổi hiện tại; phần `[IN]` giữ BLOCKED.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-07T13:45:22+07:00
- Follow-up: Đóng T060, chạy git-validate, commit và push lên `feat/booking-update-20261207`; không push main, không merge; đợt C/D giữ nguyên trạng thái.
