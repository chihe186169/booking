# Bootstrap Review — booking-simulator

- Command: `/sdd-init --project-name booking-simulator`
- Repository: `D:\FULearning\Booking`
- State trước bootstrap: thư mục rỗng, chưa có canonical `Project Ownership` / `Agent Execution` header
- Template nguồn: `sddadd-src` template-version `2.0.0`
- Git: local repository khởi tạo bằng `git init`; không có remote, không commit, không push

## Phạm vi bootstrap

Governance và cấu trúc tạo từ template canonical, không viết lại nội dung:

- SDD state: `.sdd/{README.md,architecture-profile.md,shared_context.md,mcp-config.yaml,template-version.md}`, `.sdd/constraints/{global,business,safety}.md`, `.sdd/{features,reviews,rfcs}/`.
- Governance: `CONSTITUTION.md` (v1.1.0 LOCKED), `AGENTS.md` (v2.0.0, 8 section canonical), `CLAUDE.md`, `README.md`, `.agentignore`, `.gitignore`.
- Skill contract: `.claude/skills/` gồm 26 skill + `_shared/{ai-review-protocol,architecture-profile-protocol}.md`.
- Tài liệu template-owned: 9 file trong `docs/` — 6 tài liệu bắt buộc, bổ sung `sdd-add-skills-cheatsheet.md`, `test-case-governance.md`, `testing-workflow.md`.
- Support scripts: `scripts/{adopt,update,self-heal,start-claude,template-smoke}.{sh,ps1}`.
- Clean Architecture skeleton: `src/{domain/entities,usecase,interface,infra,shared}/`, `tests/`.

## Hai trục governance

- `Project Ownership: solo` — Human project owner duy nhất; được phép Human-owned direct delivery sau validation và review, không bắt buộc PR.
- `Agent Execution: direct` — task chạy trong session hiện tại; không có runtime worker evidence nên `orchestrated` không hợp lệ.
- Quyết định ownership do Human project owner xác nhận cho dự án giả lập độc lập một người. Thay đổi chỉ chạm `.sdd/shared_context.md` (file user-owned, không thuộc template-managed); `CONSTITUTION.md` và các rule Layer 1/2 giữ nguyên, không cần RFC.

## Architecture Profile evidence

- Baseline `APPROVED`: TypeScript + Node.js + Clean Architecture (`src/domain` → `src/usecase` → `src/interface`/`src/infra`).
- Baseline này là core-only của template, **không** phải quyết định technology stack cho `booking-simulator`.
- Binding giữ `BLOCKED` theo quyết định Human. Human sẽ chọn sau khi hoàn thành phân tích Report và xây dựng Spec:
  - HTTP framework / transport
  - Database engine, ORM / query layer
  - Validation library
  - Test framework và exact test command
  - Build / lint command
- Hệ quả gate: `CONTEXT.md` và `SPEC.md` được phép tạo (technology-neutral); `PLAN.md`, `TASKS.md`, `/add-execute` và `/sdd-layer-edit` dừng cho tới khi binding và exact verification command được chọn.

## Validation

- `bash scripts/template-smoke.sh .` → `TEMPLATE SMOKE: PASS`: đủ file bắt buộc, 26 skill, canonical header hợp lệ, không route đã retire, không link Markdown gãy, không lỗi mã hoá.
- `scripts/template-smoke.ps1` lỗi `ParserError` tại dòng 116: backtick cuối trong `` `BLOCKED`" `` thoát dấu nháy đóng chuỗi. Bản copy giống hệt nguồn (SHA256 trùng), nên đây là lỗi tồn tại của canonical template `v2.0.0`, không phải lỗi sao chép.
- Human chấp nhận kết quả validation bằng Bash và không yêu cầu sửa canonical template nguồn.

## AI Agent Recommendation

- Status: PENDING HUMAN REVIEW
- Scope: Bootstrap governance `booking-simulator` theo template `2.0.0` — `.sdd/`, `AGENTS.md`, `CLAUDE.md`, `CONSTITUTION.md`, `.agentignore`, `.gitignore`, `.claude/skills/`, `docs/`, `scripts/`, `src/`, `tests/`, Git local repository.
- Recommendation: Approve bootstrap scope với `solo` + `direct`, giữ binding `BLOCKED`; sau approval mở feature đầu tiên bằng `/sdd-context --feature=booking-simulator`. Chưa lập Plan/Tasks trước khi Human chọn binding và exact command.
- Evidence: `bash scripts/template-smoke.sh .` trả `TEMPLATE SMOKE: PASS`; `.sdd/shared_context.md` có đúng một `# Project Ownership: solo` và một `# Agent Execution: direct`; repository không có manifest, lockfile, runtime bootstrap, DB config, CI config hoặc test runner.
- Risks and assumptions: `solo` cho phép direct delivery, nên kỷ luật validation và post-code review do Human owner tự giữ. Giữ binding `BLOCKED` khiến `PLAN.md`/`TASKS.md` bị chặn cho tới khi chọn stack. Lỗi parser của `template-smoke.ps1` vẫn tồn tại; validation PowerShell không dùng được cho tới khi template nguồn sửa.
- Alternatives considered: `team` (giữ default contract nhưng thêm thủ tục PR không cần cho dự án một người); chọn stack ngay ở bootstrap (bị Human từ chối vì cần Report và Spec trước).
- Required human decision: Chưa còn nội dung kỹ thuật cần quyết; chỉ còn ghi nhận Human Final Review bền vững, gồm decision, reviewer identity và Follow-up.

## Human Final Review

- Status: APPROVED
- Decision: Approve bootstrap scope: Project Ownership solo, Agent Execution direct, technology bindings remain BLOCKED pending Report and Spec; Bash smoke PASS accepted; template-smoke.ps1 ParserError accepted as canonical template v2.0.0 defect without fixing the source.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-05T21:52:59+07:00
- Follow-up: /sdd-context --feature=booking-simulator

## Command sau approval

```text
/sdd-review --target=.sdd/reviews/init.md --status=APPROVED --decision="<human decision>" --reviewer="<authorized human reviewer>" --follow-up="/sdd-context --feature=booking-simulator"
```
