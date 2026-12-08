# Vòng đời SDD và sổ đăng ký nhiều feature

> **Lần đầu dùng template?** Làm theo [Bắt đầu nhanh SDD + ADD](../docs/sdd-add-quickstart.md). Đây là lộ trình chính từ Context đến delivery.

## Governance dùng chung

- [`CONSTITUTION.md`](../CONSTITUTION.md): hard quality/security rules.
- [`AGENTS.md`](../AGENTS.md): phạm vi và quyền của Agent.
- [`CLAUDE.md`](../CLAUDE.md): bộ nhớ kiến trúc cho con người.
- [`architecture-profile.md`](./architecture-profile.md): tech binding, evidence và exact verification command canonical.
- [`shared_context.md`](./shared_context.md): shared contract/state.
- [`constraints/`](./constraints/): global, business và safety constraints.
- [`mcp-config.yaml`](./mcp-config.yaml): MCP/worker-execution policy, không phải runtime enforcement evidence.

## Sổ đăng ký feature

| Feature slug | Tên feature | Owner | Status | Path |
| :--- | :--- | :--- | :--- | :--- |
| `booking-simulator` | Lightweight Booking Simulator — Room Board giả lập thao tác đặt phòng trên HotelOps | Human project owner (`solo`) | **SPEC 5.3.0 (8 REQ: 203..210), APPROVED & LOCKED**: chỉ còn Room Board với bốn thao tác trên HotelOps, không database; T080..T089 xong, T084 Human đã nghiệm thu 2026-12-08. Lịch sử trước đó: SPEC — v3.0.1 APPROVED & LOCKED; PLAN — v3.0.0 APPROVED; TASKS — v3.0.0 APPROVED; DELIVERY — T001..T042 DONE, Human Final Review T042 APPROVED (tranc, 2026-12-06T12:46:00+07:00); migration `BookingInformation` đã áp; AC `[IN]` BLOCKED; REQ-112 chờ kiểm tra thủ công. **v4 (SPEC 4.0.1 / PLAN 4.0.1 / TASKS 4.0.0, T043–T056): ROLLED BACK — NOT ACCEPTED** (đã triển khai kỹ thuật, chưa đạt Human Final Review), lưu tại `.sdd/features/booking-simulator/archive-v4-rolled-back/`; xem `plans/reports/rollback-v4-to-v3-261206-1830.md` | `.sdd/features/booking-simulator/` (SPEC, PLAN, TASKS) |

## Cấu trúc feature

Mỗi feature nằm trong `.sdd/features/{feature-slug}/`:

- `CONTEXT.md`: Intent Packet, Describe-back, Methodology Profile, glossary và question disposition.
- `SPEC.md`: executable requirements, Feature Lock và review/lock.
- `PLAN.md`: architecture/data flow, profile evidence, consistency và risk.
- `TASKS.md`: atomic tasks, owner, command, checkpoint, sizing và delivery trigger.

Context/Spec có thể core-only. Plan/Tasks cần binding/command liên quan từ Architecture Profile đã `APPROVED`.

## Cập nhật artifact

Dùng `/sdd-update --feature=<slug> --artifact=<context|spec|plan|tasks> --bump=<patch|minor|major> --reason="..."` để cập nhật artifact đã approved. `--bump` bắt buộc khi `--artifact=spec`. Update material invalidate review bị ảnh hưởng, tạo recommendation mới và cần Human review trước downstream work.
