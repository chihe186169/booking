# Architecture Profile
# Version: 1.2.0
# Status: APPROVED
# Ghi chú: binding mục 3.1/3.2 giữ nguyên approval từ v1.1.0; v1.2.0 bổ sung bố cục scaffold và exact verification command đã Approved.
# Mục đích: Nguồn sự thật tech stack và kiến trúc canonical cho artifact do SDD/ADD sinh ra.
# Supersedes: 1.1.0 — bổ sung scaffold thật và exact verification command đã thực thi (RR-04).
# Supersedes: 1.0.0 — core-only baseline TypeScript + Node.js đã bị Human bác bỏ.
# Feature đang áp dụng: `booking-simulator`

---

## 1. Thứ tự chọn binding

Skill resolve quyết định công nghệ theo thứ tự:

1. Profile này khi `Human Final Review.Status: APPROVED` (header `Status` được đồng bộ theo kết quả review).
2. Repository evidence rõ ràng: manifest, lockfile, runtime config, source layout.
3. Input explicit của command, ví dụ `/sdd-init --stack="..."`.
4. Core-only starter baseline (TypeScript + Node.js + Clean Architecture) — **chỉ còn là fallback cho repository không có profile approved**; không áp dụng cho `booking-simulator`.

Mâu thuẫn giữa các nguồn là **blocking configuration gap**. Skill phải lưu AI recommendation và yêu cầu Human reviewer có thẩm quyền quyết định; không được chọn một bên hoặc sinh artifact adapter-specific.

---

## 2. Baseline đã approved

| Mối quan tâm | Giá trị đã chọn | Status | Evidence |
| :--- | :--- | :--- | :--- |
| Backend framework | ASP.NET Core Web API | APPROVED | Human Decision 2026-12-05 |
| Ngôn ngữ backend | C# | APPROVED | Human Decision 2026-12-05 |
| Frontend | React + TypeScript | APPROVED | Human Decision 2026-12-05 |
| Database | Microsoft SQL Server | APPROVED | Human Decision 2026-12-05 |
| Cơ chế tích hợp | REST hai chiều (Simulator ⇄ HotelOps) | APPROVED | Human Decision 2026-12-05 |
| Kiến trúc | Monolith đơn giản, tách trách nhiệm rõ ràng theo Clean/Hexagonal layering | APPROVED | Human Decision 2026-12-05; `CONSTITUTION.md` ARCH-01 |
| Backend project | `src/BookingSimulator.Api/` — một project ASP.NET Core Web API duy nhất | APPROVED | Scaffold đã chạy: `dotnet new webapi --use-controllers` |
| Domain layer | `src/BookingSimulator.Api/Domain/` — entity, value object, domain event thuần C#, không tham chiếu third-party package | APPROVED | Human Decision; `CONSTITUTION.md` ARCH-01 |
| Use-case layer | `src/BookingSimulator.Api/UseCase/` — application workflow và port | APPROVED | Human Decision |
| Interface layer | `src/BookingSimulator.Api/Interface/` — controller, DTO, presenter | APPROVED | Human Decision |
| Infrastructure layer | `src/BookingSimulator.Api/Infra/` — EF Core DbContext, repository, external-service adapter | APPROVED | Human Decision |
| Shared layer | `src/BookingSimulator.Api/Shared/` — error, logger, security, common utility | APPROVED | Human Decision |
| Backend test | `tests/BookingSimulator.Api.Tests/` — xUnit | APPROVED | Scaffold đã chạy: `dotnet new xunit` |
| Frontend | `web/` — Vite + React + TypeScript; unit test đặt cạnh source (`web/src/*.test.tsx`), e2e tại `web/e2e/` | APPROVED | Scaffold đã chạy: `npm create vite@latest web -- --template react-ts` |
| Solution file | `BookingSimulator.slnx` tại repository root | APPROVED | `dotnet new sln -n BookingSimulator` trên .NET SDK 10 |

Ranh giới layer được giữ bằng folder/namespace trong **một** project backend (monolith), không tách class library riêng cho từng layer — tránh over-engineering. Repo hiện có: `BookingSimulator.slnx`, `src/BookingSimulator.Api/`, `tests/BookingSimulator.Api.Tests/`, `web/`. Project chưa có booking business logic và chưa có database vật lý/migration.

---

## 3. Technology binding

### 3.1 Đã chọn

| Mối quan tâm | Giá trị đã chọn | Status | Evidence / Human Decision |
| :--- | :--- | :--- | :--- |
| HTTP framework / transport | ASP.NET Core Web API | APPROVED | Human Decision 2026-12-05 |
| Database engine | Microsoft SQL Server | APPROVED | Human Decision 2026-12-05 |
| Tên database | `BookingSimulatorDB` (database riêng; được dùng chung instance SQL Server cục bộ với HotelOps nhưng **không** dùng chung bảng) | APPROVED | Human Decision 2026-12-05 |
| ORM / query layer | EF Core + LINQ | APPROVED | Human Decision 2026-12-05 |
| Schema evolution | EF Core Migrations | APPROVED | Human Decision 2026-12-05 |
| Seed data | EF Core seed data | APPROVED | Human Decision 2026-12-05 |
| Dependency injection | ASP.NET Core built-in DI | APPROVED | Human Decision 2026-12-05 |
| API documentation | Swagger / OpenAPI | APPROVED | Human Decision 2026-12-05 |
| Validation library | Data Annotations **hoặc** FluentValidation — chọn đúng một tại `PLAN.md` | APPROVED (chọn một khi lập Plan) | Human Decision 2026-12-05 |
| Test framework (backend) | xUnit | APPROVED | Human Decision 2026-12-05 |
| Frontend framework | React + TypeScript | APPROVED | Human Decision 2026-12-05 |
| Frontend build tool | Vite | APPROVED | Human Decision 2026-12-05 |
| Frontend styling | Tailwind CSS | APPROVED | Human Decision 2026-12-05 |
| Frontend routing | React Router | APPROVED | Human Decision 2026-12-05 |
| HTTP client (frontend) | Axios | APPROVED | Human Decision 2026-12-05 |
| Icon set | Lucide React | APPROVED | Human Decision 2026-12-05 |
| Test framework (frontend) | Vitest | APPROVED | Human Decision 2026-12-05 |
| End-to-end test | Playwright | APPROVED | Human Decision 2026-12-05 |

### 3.2 Bị loại bỏ (không được dùng)

| Mối quan tâm | Giá trị bị loại | Status |
| :--- | :--- | :--- |
| Backend runtime | Node.js / Express | REJECTED — Human Decision 2026-12-05 |
| Database | SQLite | REJECTED — Human Decision 2026-12-05 |
| Database | PostgreSQL | REJECTED — Human Decision 2026-12-05 |
| Database | MongoDB | REJECTED — Human Decision 2026-12-05 |
| Message broker | Kafka, RabbitMQ, Redis queue | REJECTED — Human Decision 2026-12-05; `SPEC.md` cấm broker/worker |
| Kiến trúc phân tán | Microservices, Kubernetes, CQRS, Event Sourcing | REJECTED — Human Decision 2026-12-05 |

### 3.3 Chưa chọn

| Mối quan tâm | Giá trị đã chọn | Status | Evidence / Human Decision |
| :--- | :--- | :--- | :--- |
| Cache | Chưa chọn | OPTIONAL | Chỉ chọn khi feature cần caching; MVP không cần |
| Deployment environment | Chưa chọn | OPTIONAL | MVP chạy cục bộ; chọn khi lập kế hoạch deployment |
| Exact verification command | Chín command tại mục 7 | APPROVED | Đã thực thi thật, quan sát exit code — xem mục 7 |

---

## 4. Artifact generation gate

| Artifact / skill | Có thể dùng binding này? | Điều kiện |
| :--- | :--- | :--- |
| `CONTEXT.md` / `/sdd-context` | Có | Reference profile, chỉ ghi unknown liên quan feature. |
| `SPEC.md` / `/sdd-spec` | Có | Requirement framework-/ORM-neutral; không sinh ORM decorator, EF migration, package hay CLI command. |
| `PLAN.md` / `/sdd-plan` | Có | Binding và exact verification command tại mục 7 đã approved (v1.2.0). `PLAN.md` chỉ được dùng đúng command ở mục 7, vẫn phải qua Human Final Review riêng. |
| `TASKS.md` / `/sdd-tasks` | Có sau khi `PLAN.md` approved | Không sinh task nếu `PLAN.md` chưa có Human Final Review `APPROVED`. |
| `/add-execute`, `/sdd-layer-edit` | Có sau khi `TASKS.md` approved | Chỉ chạy command ở mục 7; không thêm framework, package hay migration ngoài binding đã approved. |
| Technical skill adapter guidance | Có, có điều kiện | Chỉ dùng binding ở mục 3.1; không suy đoán binding ngoài danh sách. |

---

## 5. Quyết định bắt buộc khi bị block

```text
AI RECOMMENDATION: PENDING HUMAN REVIEW
HUMAN DECISION REQUIRED: Select <missing binding(s)> for <feature/task> in .sdd/architecture-profile.md.
EVIDENCE: <files inspected and absence/conflict found>.
NEXT STEP: Record an APPROVED Human Final Review on the architecture profile, then regenerate the affected artifact.
```

Dùng `/sdd-review --target=.sdd/architecture-profile.md ...` để ghi approval. Sau approval, cập nhật `PLAN.md` và `TASKS.md` bị ảnh hưởng; technical recommendation cũ mất hiệu lực.

---

## 6. Governance liên quan

- `CONSTITUTION.md` là thẩm quyền cho hard security và architecture constraint. Với `booking-simulator`, ARCH-01 áp dụng nguyên vẹn: interface → usecase → port; domain không phụ thuộc third-party package; interface không truy cập DB trực tiếp.
- `CLAUDE.md` là bộ nhớ kiến trúc dành cho con người; phải phản ánh profile đã approved. Drift của baseline TypeScript + Node.js được đồng bộ qua `/sdd-claude-edit` sau khi v1.2.0 được phê duyệt.
- `.sdd/constraints/` quản lý global, business và safety constraint. Constraint chỉ áp dụng adapter-specific khi Architecture Profile đã chọn binding tương ứng.
- `.sdd/mcp-config.yaml` kiểm soát quyền tool, không chọn công nghệ.
- Ràng buộc cách ly Database (Human Decision 2026-12-05): database riêng `BookingSimulatorDB`; không shared bảng nghiệp vụ, không cross-database FK, không ghi trực tiếp vào DB HotelOps, không đổi schema HotelOps, Reset không được xóa dữ liệu HotelOps.

---

## 7. Approved verification commands

Quy ước thư mục: command backend chạy tại repository root `D:\FULearning\Booking`; command frontend chạy tại `D:\FULearning\Booking\web`. Mọi dòng dưới đây đã được thực thi trong phiên scaffold và exit code đã được quan sát trực tiếp.

| Command | Status | Evidence |
| :--- | :--- | :--- |
| `dotnet restore BookingSimulator.slnx` | APPROVED | Exit 0; "All projects are up-to-date for restore" cho 2 project |
| `dotnet build BookingSimulator.slnx -c Debug --nologo` | APPROVED | Build succeeded, 0 Warning(s), 0 Error(s) |
| `dotnet test BookingSimulator.slnx -c Debug --nologo` | APPROVED | Exit 0; hiện **0 test nghiệp vụ** (placeholder `UnitTest1` của template đã xóa) — không được tính là bằng chứng test nghiệp vụ |
| `npm install` | APPROVED | Chạy tại `web/`; exit 0, 0 vulnerabilities |
| `npm run typecheck` | APPROVED | `tsc -b`, exit 0 |
| `npm run lint` | APPROVED | `oxlint`, exit 0 |
| `npm run test` | APPROVED | `vitest run`, exit 0, 1 file / 1 test pass (smoke khởi động app) |
| `npm run build` | APPROVED | `tsc -b && vite build`, exit 0 |
| `npm run test:e2e` | APPROVED | `playwright test`, exit 0, 1 test pass; Playwright tự khởi động `vite preview` tại `http://127.0.0.1:4173`; máy đã có Chromium headless shell |

Định nghĩa script frontend đã approved (`web/package.json`): `dev`, `build`, `typecheck`, `lint`, `test`, `test:e2e`, `preview`.

Ghi chú thực thi:
- Backend chưa có test nghiệp vụ. Khi bắt đầu implement, test mới phải chạy bằng chính hai command `dotnet build` và `dotnet test` ở trên; không thêm runner khác.
- Test frontend dùng `vitest run` với môi trường `jsdom`; file test khớp `src/**/*.test.{ts,tsx}`.
- Playwright dùng `preview` server trên port cố định `4173` với `--strictPort`. Nếu port bận, phải dừng process chiếm port, không đổi port.
- Lint frontend là **oxlint** (mặc định của template Vite hiện tại), không phải ESLint. Không thêm ESLint khi chưa có Human Decision.
- Không command nào trong bảng này tạo database vật lý hay chạy migration.

---

## AI Agent Recommendation

- **Status:** PENDING HUMAN REVIEW
- **Scope:** `.sdd/architecture-profile.md` v1.2.0 — ghi nhận scaffold thật đã tạo và approve exact verification command đã thực thi, giải quyết RR-04. Không thay đổi binding nào so với v1.1.0.
- **Recommendation:** Approve mục 2 (bố cục thật: `BookingSimulator.slnx`, `src/BookingSimulator.Api/`, `tests/BookingSimulator.Api.Tests/`, `web/`), mục 3.3 (exact command đã resolve) và mục 7 (chín command với evidence exit code quan sát được). Với approval này, mục 4 mở `/sdd-plan`; `/sdd-tasks` và `/add-execute` vẫn cần Human Final Review riêng của `PLAN.md`/`TASKS.md`.
- **Evidence:** Scaffold thực tế trên máy: `dotnet new sln -n BookingSimulator` → `BookingSimulator.slnx`; `dotnet new webapi --use-controllers --no-https` → `src/BookingSimulator.Api/`; `dotnet new xunit` → `tests/BookingSimulator.Api.Tests/` (placeholder `UnitTest1` đã xóa); `npm create vite@latest web -- --template react-ts` + `npm install` → `web/`. Kết quả đã chạy: `dotnet restore` exit 0; `dotnet build` Build succeeded 0 warning 0 error; `dotnet test` exit 0 với 0 test nghiệp vụ; `npm run typecheck`, `npm run lint`, `npm run test` (1/1 pass), `npm run build`, `npm run test:e2e` (1/1 pass) đều exit 0. Không có database vật lý, migration hay business logic nào được tạo.
- **Risks and assumptions:** (a) `dotnet test` hiện pass nhưng không có test nghiệp vụ — không được dùng làm bằng chứng chất lượng nghiệp vụ hay evidence tích hợp; (b) `npm run lint` dùng oxlint theo template Vite hiện tại, không phải ESLint — nếu Human muốn ESLint thì cần quyết định riêng; (c) `npm run test:e2e` phụ thuộc Chromium đã cài trên máy và port cố định `4173`; máy khác cần `npx playwright install chromium` trước; (d) chuỗi khóa API tích hợp chưa cấu hình — sẽ resolve ở `PLAN.md` với `user-secrets`/biến môi trường, không hardcode; (e) chọn Data Annotations hay FluentValidation vẫn còn mở, phải chốt đúng một tại `PLAN.md`.
- **Alternatives considered:** (1) Giữ mục 7 `BLOCKED` và để Plan tự khám phá command — bị loại vì `ENG-03` chỉ cho chạy command đã approved; (2) approve command suy đoán chưa chạy — bị loại vì vi phạm yêu cầu không ghi PASS cho command chưa thực thi; (3) giữ nguyên v1.1.0 và mở Plan bằng một ngoại lệ tạm thời — bị loại vì tạo hai nguồn sự thật trái nhau.
- **Required human decision:** Xác nhận bố cục mono-project và chín exact command tại mục 7 là command canonical cho `booking-simulator`. Ghi bằng `/sdd-review --target=.sdd/architecture-profile.md --status=APPROVED --decision="..." --reviewer="..." --follow-up="/sdd-plan --feature=booking-simulator"`.

## Human Final Review
- Status: APPROVED
- Decision: Phê duyệt `.sdd/architecture-profile.md` v1.2.0. Xác nhận bố cục scaffold thật của monolith: solution `BookingSimulator.slnx` tại repository root, backend một project `src/BookingSimulator.Api/` (ASP.NET Core Web API dạng controller) với ranh giới layer Domain/UseCase/Interface/Infra/Shared giữ bằng folder và namespace thay vì tách class library, test backend `tests/BookingSimulator.Api.Tests/` (xUnit), frontend `web/` (Vite + React + TypeScript, unit test cạnh source, e2e tại `web/e2e/`). Phê duyệt chín exact verification command tại mục 7 — `dotnet restore`, `dotnet build`, `dotnet test` trên `BookingSimulator.slnx`, và `npm install`, `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build`, `npm run test:e2e` trong `web/` — với thư mục làm việc đã ghi. Ghi nhận trung thực rằng `dotnet test` hiện chạy 0 test nghiệp vụ và kết quả đó không phải bằng chứng chất lượng nghiệp vụ hay tích hợp. Xác nhận lint frontend là oxlint theo template Vite hiện tại; không thêm ESLint khi chưa có quyết định riêng. Xác nhận không có database vật lý, EF migration, business logic hay cấu hình credential nào được tạo trong bước scaffold. Approval này giải quyết RR-04 và mở `/sdd-plan`; `/sdd-tasks` và `/add-execute` vẫn cần Human Final Review riêng của `PLAN.md` và `TASKS.md`. Chọn Data Annotations hay FluentValidation tiếp tục để chốt tại `PLAN.md`.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-05T23:47:10+07:00
- Follow-up: `/sdd-claude-edit` đồng bộ `CLAUDE.md`, sau đó `/sdd-plan --feature=booking-simulator` theo `SPEC.md` v1.0.2 `APPROVED & LOCKED`, dùng đúng binding và command tại mục 7, không mở rộng phạm vi.
