# booking-simulator — SDD + ADD

Template khởi tạo dự án theo **Spec-Driven Development (SDD)** và **Agent-Driven Development (ADD)**. Quy trình đảm bảo: requirement rõ ràng → Human duyệt → Agent thực thi có evidence.

## Chạy Booking Simulator cùng HotelOps trên máy mới

Cần cài trước (Windows): [PowerShell 7.2+](https://aka.ms/powershell), [.NET SDK 10](https://dotnet.microsoft.com/download) (10.0.402 trở lên), [Node.js](https://nodejs.org) 22.12+ hoặc 20.19+, và SQL Server 2022+ (Developer hoặc Express) cho phép tài khoản Windows của bạn tạo database. SQL Server chỉ dùng cho HotelOps; Booking Simulator không có database.

```powershell
git clone https://github.com/chihe186169/booking.git
git clone https://github.com/tuananh65/HotelOps.git
```

Sau đó mở thư mục `booking` và **nhấp đúp**:

| File | Việc làm | Lệnh tương đương |
| :--- | :--- | :--- |
| `START.bat` | Cài phần còn thiếu, khởi động, kiểm tra kết nối rồi mở hai web trên trình duyệt mặc định | `pwsh -File scripts/start-integrated.ps1 -OpenBrowser` |
| `STOP.bat` | Dừng hai hệ thống | `... -Stop` |
| `RESTART.bat` | Dừng, khởi động lại và mở hai web | `... -Restart -OpenBrowser` |

Khi lỗi, cửa sổ giữ nguyên để đọc nguyên nhân; khi thành công, cửa sổ tự đóng và hai web vẫn chạy. Lần đầu có thể mất vài phút. Cách xử lý từng lỗi: [Sửa lỗi khi chạy START.bat trên máy khác](./docs/huong-dan-sua-loi-start-bat.md).

Script chọn database cho HotelOps theo thứ tự:

1. HotelOps đang chạy sẵn: chỉ kết nối qua API, không đụng tới database.
2. Database đã cấu hình cho HotelOps (biến môi trường hoặc User Secrets, không tính database mô phỏng).
3. Database HotelOps có tài khoản, tìm thấy trên SQL Server của máy (đăng nhập Windows). Script thử từng database bằng chính HotelOps hiện tại và bỏ database có schema cũ hơn code HotelOps. Còn một thì dùng; còn nhiều thì hỏi một lần (nhập số) rồi nhớ trong User Secrets của Booking.
4. Không có database nào: dựng database mô phỏng.

Ở bước 2 và 3, đăng nhập HotelOps bằng tài khoản sẵn có, và thao tác trên Booking ghi vào dữ liệu thật của database đó. Script không sửa schema. Chỉ định tay: `-ExistingDatabase <tên>`; dùng database mô phỏng: `-UseSimulationDatabase`. Nếu HotelOps từ chối database vì thiếu schema mới của HotelOps, script chỉ báo và gợi ý cách xử lý, không tự sửa database. Đang chạy rồi mà muốn đổi database thì dùng `RESTART.bat`.

Khi phải dựng database mô phỏng, lần đầu script tự cài dependencies, sinh API Key vào User Secrets của hai API, tạo database mô phỏng `HotelOpsCompactSimulationTest` cho HotelOps, rồi khởi động Booking và HotelOps (Booking chỉ có phòng sau khi HotelOps đẩy sang, xem mục "HotelOps đẩy phòng và đồng bộ yêu cầu"). Các lần sau dùng lại khóa và database đang có; riêng khi HotelOps đã đổi schema làm database mô phỏng cũ bị từ chối, script tạo database mô phỏng mới (tên thêm hậu tố thời gian) và giữ nguyên database cũ.

| Web | Địa chỉ | Đăng nhập |
| :--- | :--- | :--- |
| Booking Simulator | http://localhost:5174 | Không cần |
| HotelOps | http://localhost:5173 | Tài khoản sẵn có trong database HotelOps của máy. Với database mô phỏng: `sim_manager` (vận hành) hoặc `sim_admin` (quản trị), lấy mật khẩu của máy bằng `pwsh -File scripts/start-integrated.ps1 -CopySimulationPassword` |

Tham số dưới đây dùng với script, hoặc thêm sau tên file `.bat` khi chạy từ terminal.

| Tham số | Dùng khi |
| :--- | :--- |
| `-Stop` / `-Restart` | Dừng, hoặc khởi động lại sau khi đổi code backend. |
| `-HotelOpsRoot <đường dẫn>` | HotelOps không nằm cạnh thư mục này. |
| `-SqlServer <tên>` | Chỉ tìm hoặc dựng database trên instance này (mặc định script xét các instance cài trên máy và `localhost,1433`). |
| `-ExistingDatabase <tên>` | Chỉ định database HotelOps cần dùng. |
| `-UseSimulationDatabase` | Bỏ qua database có sẵn, dùng database mô phỏng (`sim_admin`, `sim_manager`). |
| `-HotelOpsBackup <file.bak>` | Khởi tạo database HotelOps từ backup thay vì dữ liệu mô phỏng. Chỉ restore vào database chưa tồn tại; SQL Server phải đọc được file. |

Script không reset, restore đè hay xóa database đã có, và giữ nguyên cấu hình đã đặt. Hai API Key khác nhau thì script dừng và chỉ cách xử lý. Tác vụ nền, email và AI của HotelOps luôn tắt khi chạy bằng script. Chỉ dùng cho môi trường phát triển (HTTP trên máy cục bộ). Chi tiết luật tích hợp: [tài liệu nghiệp vụ](./docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md).

### HotelOps đẩy phòng và đồng bộ yêu cầu

Chiều gọi **chỉ một hướng: HotelOps gọi sang Booking**. Booking không gọi HotelOps, không cần địa chỉ hay khóa của HotelOps (cấu hình `Integration:HotelOps:*` còn trên máy từ bản cũ bị bỏ qua). Booking không có database; phòng và yêu cầu nằm trong bộ nhớ của Booking API và mất khi API khởi động lại.

- HotelOps đẩy **toàn bộ** danh sách phòng; mỗi lần đẩy thay thế lần trước. Chưa đẩy lần nào thì Booking trả `503 ROOMS_NOT_SYNCED`; quá 60 giây (`Integration:BookingSync:StaleAfterSeconds`) không đẩy lại thì bảng phòng hiện cảnh báo và khóa mọi thao tác.
- Bấm "Đặt phòng" hoặc "Hủy phòng" tạo một yêu cầu `PENDING_SYNC` và phòng đổi trạng thái ngay trên Booking (không có thông báo chờ). HotelOps lấy yêu cầu, tự quyết định hợp lệ (kể cả kiểm tra `rowVersion`) rồi báo kết quả; bị từ chối thì phòng quay lại trạng thái cũ và hiện lý do. Phòng đang đồng bộ bị khóa nút.
- **Độ trễ đồng bộ 3 giây, hai chiều** (`Integration:BookingSync:DelaySeconds`, mặc định 3, `0` để tắt): thay đổi bên HotelOps chỉ hiện trên Booking sau 3 giây kể từ lúc HotelOps đẩy; thay đổi bên Booking chỉ lộ ra cho HotelOps (`GET /api/sync/requests`) sau 3 giây kể từ lúc bấm.

| Method | Đường dẫn trên Booking API | Việc |
| :--- | :--- | :--- |
| `PUT` | `/api/sync/rooms` | HotelOps đẩy toàn bộ phòng, body `{ "rooms": [ { "roomId", "branchCode", "code", "operationalStatus", "readiness", "rowVersion" } ] }`; thêm được `branchId`, `branchName`, `isBlocked`, `floor`, `floorNumber`, `roomTypeCode`, `roomTypeName`, `capacity`, `cleaningStatus`. `operationalStatus` và `readiness` là giá trị gốc của HotelOps, Booking tự quy đổi sang trạng thái hiển thị. Sai bất kỳ phòng nào thì `400` và Booking giữ nguyên lần đẩy trước |
| `GET` | `/api/sync/requests?status=PENDING_SYNC` | HotelOps lấy yêu cầu (bỏ `status` thì lấy các yêu cầu đang chờ; `APPLIED`, `REJECTED` để xem lại) |
| `PUT` | `/api/sync/requests/{requestId}/result` | HotelOps báo kết quả, body `{ "outcome": "APPLIED" }` hoặc `{ "outcome": "REJECTED", "errorCode": "...", "message": "..." }`; báo lặp đúng kết quả cũ vẫn trả `204` |

Cả ba endpoint đòi header `X-Booking-Sync-Key`. Khóa nằm ở User Secrets của Booking; chưa đặt thì Booking trả `503 SYNC_NOT_CONFIGURED` cho mọi lời gọi. Đặt một lần, rồi đưa đúng giá trị đó cho HotelOps:

```powershell
dotnet user-secrets set "Integration:BookingSync:ApiKey" "<chuỗi ngẫu nhiên từ 32 ký tự>" --project src/BookingSimulator.Api
```

Môi trường không phải Development đặt biến môi trường `Integration__BookingSync__ApiKey`. Đừng ghi khóa vào file trong repository.

**Phía HotelOps** (`BookingSyncWorker` trong repo HotelOps) tự chạy khi có cấu hình `BookingSync:BaseUrl` (địa chỉ Booking API, ví dụ `http://127.0.0.1:5220`) và `BookingSync:ApiKey` (đúng khóa trên), mỗi `BookingSync:PollSeconds` giây (mặc định 1): lấy yêu cầu đang chờ, áp dụng bằng lệnh PMS `reserve` hoặc `cancel-reservation` có sẵn (mã yêu cầu làm khóa thao tác nên không bao giờ áp dụng hai lần), báo kết quả, rồi đẩy toàn bộ phòng. Không cấu hình thì worker đứng yên. `START.bat` tự sinh khóa vào User Secrets của Booking (nếu chưa có) và đưa cho HotelOps qua biến môi trường của tiến trình nó khởi động; HotelOps đã chạy từ trước thì chạy `RESTART.bat` để nhận cấu hình.

## Bắt đầu ngay

Nếu bạn là người mới hoặc muốn triển khai feature đầu tiên, đi theo lộ trình:
**[Bắt đầu nhanh: làm feature đầu tiên](./docs/sdd-add-quickstart.md)**

## Catalog 26 skills

Mỗi command có contract chuẩn trong [`.claude/skills/`](./.claude/skills/); bảng dưới đây chỉ là bản đồ chọn route, không thay thế contract. Input bắt buộc được giữ ngắn; đọc contract trước khi chạy.

### Bootstrap và lifecycle

| Skill | Input chính | Route liên quan |
| :--- | :--- | :--- |
| [`/sdd-init`](./.claude/skills/sdd-init/SKILL.md) | `--project-name`, tùy chọn `--stack`, ownership/execution | [Quickstart](./docs/sdd-add-quickstart.md) |
| [`/sdd-adopt`](./.claude/skills/sdd-adopt/SKILL.md) | tùy chọn `--stack`, `--reverse-feature`, `--path` | [Quickstart](./docs/sdd-add-quickstart.md) |
| [`/sdd-context`](./.claude/skills/sdd-context/SKILL.md) | `--feature` | [Quickstart](./docs/sdd-add-quickstart.md#bước-1--chốt-ngữ-cảnh-context) |
| [`/sdd-spec`](./.claude/skills/sdd-spec/SKILL.md) | `--feature` | [Quickstart](./docs/sdd-add-quickstart.md#bước-2--viết-behavior-spec) |
| [`/sdd-lint`](./.claude/skills/sdd-lint/SKILL.md) | `--feature` | [Quickstart](./docs/sdd-add-quickstart.md#bước-2--viết-behavior-spec) |
| [`/sdd-plan`](./.claude/skills/sdd-plan/SKILL.md) | `--feature` | [Quickstart](./docs/sdd-add-quickstart.md#bước-4--lập-thiết-kế-plan) |
| [`/sdd-tasks`](./.claude/skills/sdd-tasks/SKILL.md) | `--feature` | [Quickstart](./docs/sdd-add-quickstart.md#bước-5--chia-task-tasks) |
| [`/sdd-review`](./.claude/skills/sdd-review/SKILL.md) | target hoặc `--feature` + `--artifact`, status, decision, reviewer, follow-up | [Hướng dẫn vận hành](./docs/sdd-add-guide.md) |
| [`/sdd-update`](./.claude/skills/sdd-update/SKILL.md) | `--feature`, `--artifact`, `--reason`; Spec thêm `--bump` | [Quickstart](./docs/sdd-add-quickstart.md#route-phụ-có-điều-kiện) |
| [`/sdd-trace`](./.claude/skills/sdd-trace/SKILL.md) | `--feature`, tùy chọn `--req`, `--diff` | [Tra cứu nhanh](./docs/sdd-add-field-guide.md) |
| [`/sdd-sync`](./.claude/skills/sdd-sync/SKILL.md) | tùy chọn `--feature`, `--reason` | [Tra cứu nhanh](./docs/sdd-add-field-guide.md) |
| [`/sdd-template-update`](./.claude/skills/sdd-template-update/SKILL.md) | `--check` hoặc `--review`, tùy chọn `--template` | [Sổ đăng ký](./.sdd/template-version.md) |

### Execution và recovery

| Skill | Input chính | Route liên quan |
| :--- | :--- | :--- |
| [`/add-execute`](./.claude/skills/add-execute/SKILL.md) | `--feature` và một `--task` hoặc `--all`; tùy chọn `--retry`/`--resume` | [Hướng dẫn execution](./docs/multi-agent-orchestration-guide.md) |
| [`/sdd-layer-edit`](./.claude/skills/sdd-layer-edit/SKILL.md) | `--feature`, `--action`, `--target` | [Hướng dẫn vận hành](./docs/sdd-add-guide.md) |
| [`/sdd-handoff`](./.claude/skills/sdd-handoff/SKILL.md) | tùy chọn `--feature` | [Sổ tay tình huống](./docs/sdd-add-scenario-playbook.md) |
| [`/sdd-resume`](./.claude/skills/sdd-resume/SKILL.md) | tùy chọn `--feature` | [Sổ tay tình huống](./docs/sdd-add-scenario-playbook.md) |

### Governance

| Skill | Input chính | Route liên quan |
| :--- | :--- | :--- |
| [`/sdd-agents-edit`](./.claude/skills/sdd-agents-edit/SKILL.md) | tùy chọn `--section`, bắt buộc `--reason` | [`AGENTS.md`](./AGENTS.md) |
| [`/sdd-claude-edit`](./.claude/skills/sdd-claude-edit/SKILL.md) | tùy chọn `--section`, `--reason` | [`CLAUDE.md`](./CLAUDE.md) |
| [`/sdd-rfc`](./.claude/skills/sdd-rfc/SKILL.md) | `--title` hoặc `--approve` | [`CONSTITUTION.md`](./CONSTITUTION.md) |

### Validation và delivery

| Skill | Input chính | Route liên quan |
| :--- | :--- | :--- |
| [`/sdd-audit`](./.claude/skills/sdd-audit/SKILL.md) | tùy chọn `--feature` | [Tra cứu nhanh](./docs/sdd-add-field-guide.md) |
| [`/git-validate`](./.claude/skills/git-validate/SKILL.md) | `--scope`; tùy chọn `--feature`, `--strict` | [Quickstart](./docs/sdd-add-quickstart.md#bước-7--validation-và-delivery) |
| [`/git-commit`](./.claude/skills/git-commit/SKILL.md) | tùy chọn message/type/scope/files | [Quickstart](./docs/sdd-add-quickstart.md#bước-7--validation-và-delivery) |
| [`/git-pr`](./.claude/skills/git-pr/SKILL.md) | tùy chọn `--base`, `--head`, `--feature`, `--draft` | [Sổ tay tình huống](./docs/sdd-add-scenario-playbook.md#8-delivery) |

### Technical audit

| Skill | Input chính | Route liên quan |
| :--- | :--- | :--- |
| [`/api-security-auditor`](./.claude/skills/api-security-auditor/SKILL.md) | `--file` hoặc `--feature`; tùy chọn `--owasp` | [Hướng dẫn vận hành](./docs/sdd-add-guide.md) |
| [`/error-handler-pattern`](./.claude/skills/error-handler-pattern/SKILL.md) | `--file` hoặc `--feature`; `--mode=audit\|scaffold` | [Hướng dẫn vận hành](./docs/sdd-add-guide.md) |
| [`/sql-performance-tuner`](./.claude/skills/sql-performance-tuner/SKILL.md) | `--file` hoặc `--query`; `--mode=audit\|fix\|index` | [Hồ sơ kiến trúc](./docs/architecture-profile-guide.md) |

Mọi route execution vẫn chịu gate trong artifact và skill contract. Không dùng catalog để bypass Human review, Architecture Profile hoặc exact command.

## Hệ thống tài liệu

Chọn tài liệu theo nhu cầu hiện tại, không cần đọc hết:

| Bạn cần làm gì? | Đọc tài liệu này | Mục tiêu |
| :--- | :--- | :--- |
| Đi từng bước làm feature | [Bắt đầu nhanh](./docs/sdd-add-quickstart.md) | Hoàn thành một feature từ ý tưởng đến Git delivery. |
| Hiểu artifact, gate, ownership và cách viết Spec | [Hướng dẫn vận hành](./docs/sdd-add-guide.md) | Hiểu vì sao cần Spec/Plan, ai duyệt, EARS và độ sâu Spec. |
| Tra cứu nhanh theo tình huống | [Tra cứu nhanh](./docs/sdd-add-field-guide.md) | Tìm đúng command và bảng quyết định cho tình huống cụ thể. |
| Xử lý lỗi, handoff, resume, ranh giới áp dụng | [Sổ tay tình huống](./docs/sdd-add-scenario-playbook.md) | Recovery khi bị block và biết khi nào không nên dùng full SDD. |
| Thiết lập tech stack, command và chọn công cụ | [Hồ sơ kiến trúc](./docs/architecture-profile-guide.md) | Định nghĩa binding, lệnh verify và tiêu chí chọn tool. |
| Điều phối nhiều Agent | [Hướng dẫn execution](./docs/multi-agent-orchestration-guide.md) | Route `direct` và `orchestrated` của `/add-execute`. |
| Kết nối Booking Simulator với HotelOps | [Tài liệu nghiệp vụ](./docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md) | Cấu hình khóa tích hợp một lần, khởi động hai web và hiểu luật tích hợp. |

## Chọn SDD hay ADD cho từng việc

SDD và ADD không loại trừ nhau. SDD bảo đảm *biết đúng việc cần làm*; ADD bảo đảm *thực thi hiệu quả*. Dùng SDD sâu cho phần đắt khi sai, dùng ADD cho phần lặp lại và dễ kiểm chứng.

| Loại việc | Độ sâu Spec | Ghi chú |
| :--- | :--- | :--- |
| Kiến trúc, public/shared contract, schema, bảo mật, thanh toán | Sâu nhất | Sai rất đắt; cần Spec đầy đủ và checkpoint. |
| Business logic cốt lõi của feature | Trung bình | Spec đủ 8 thành phần, EARS rõ ràng. |
| UI component, test, boilerplate, bug fix nhỏ | Nhẹ | Vẫn cần task boundary và exact command. |
| Prototype/throwaway, thăm dò chưa biết muốn gì | Không dùng full SDD | Xem [ranh giới áp dụng](./docs/sdd-add-scenario-playbook.md). |

Chi tiết cách chọn độ sâu theo rủi ro và độ phức tạp nằm trong [Hướng dẫn vận hành](./docs/sdd-add-guide.md).

## EARS trong một bảng

`SPEC.md` viết Functional Requirement bằng EARS để loại bỏ mơ hồ:

| Mẫu | Cú pháp | Dùng khi |
| :--- | :--- | :--- |
| Ubiquitous | `THE <system> SHALL <action>` | Luôn đúng, không điều kiện. |
| Event-driven | `WHEN <event>, THE <system> SHALL <action>` | Phản ứng tại một thời điểm. |
| State-driven | `WHILE <state>, THE <system> SHALL <action>` | Hành vi liên tục trong một trạng thái. |
| Optional | `WHERE <feature> IS ENABLED, THE <system> SHALL <action>` | Tính năng bật/tắt theo cấu hình. |
| Unwanted | `WHERE <error/condition>, THE <system> SHALL <response>` | Lỗi và edge case. |

`SHALL` là bắt buộc, `SHOULD` là khuyến nghị, `MAY` là tùy chọn. Giải thích đầy đủ và anti-pattern nằm trong [Hướng dẫn vận hành](./docs/sdd-add-guide.md).

## Nguồn chuẩn

Khi có mâu thuẫn, tin vào các tệp này thay vì prose trong docs:

- `.sdd/architecture-profile.md`: technology binding và exact verification command.
- `.claude/skills/`: contract của từng slash command.
- `.claude/skills/_shared/ai-review-protocol.md`: review, checkpoint, Action/Execution Record.
- `CONSTITUTION.md` và `AGENTS.md`: hard rule và quyền hạn Agent.
- `.sdd/shared_context.md`: `Project Ownership` và `Agent Execution`.
- `.sdd/constraints/`: global, business và safety constraints.

## Ba nguyên tắc sống còn

1. **Fix the Spec, not the Code.** Requirement thiếu hoặc sai thì update Spec, review lại, rồi mới đổi behavior.
2. **Không suy đoán kỹ thuật.** Chỉ dùng binding và command đã `APPROVED` trong Architecture Profile.
3. **Human quyết định.** Agent đề xuất và thực thi trong scope đã duyệt; chỉ Human ghi `APPROVED` và `git push`.

Các nguyên tắc này là quy ước governance, không phải enforcement: chúng không ràng buộc được một writer cố ý bỏ qua. Chỉ host-enforcement quan sát được mới được coi là đang áp dụng; nếu chưa có runtime evidence thì ghi `UNVERIFIED`.

## Giới hạn cần biết trước khi tin Agent

Agent mạnh trong phạm vi context được cung cấp, nhưng có điểm mù thật: context đầy thì bỏ quên chỉ dẫn, có thể lặp vòng sửa lỗi không hội tụ, và có thể bịa API của library ít phổ biến. Vì vậy template yêu cầu Shadow Plan, exact approved command, Action Record và Human checkpoint. Cách nhận biết và xử lý nằm trong [Hướng dẫn vận hành](./docs/sdd-add-guide.md).

## Tiện ích template

- `scripts/start-claude.sh` và `scripts/start-claude.ps1`: khởi chạy với permission mode mặc định. Bypass permission chỉ có khi truyền cờ explicit, bị khuyến cáo không dùng và không thuộc route chính của template.
- `scripts/self-heal.sh`: chạy một exact approved command để thu thập evidence; không sửa source, không retry.
- `scripts/template-smoke.sh` và `scripts/template-smoke.ps1`: static check file, token và link.
- `scripts/adopt.sh` và `scripts/adopt.ps1`: đưa template vào repository có sẵn.
- `scripts/update.sh` và `scripts/update.ps1`: nhận template-owned update; governance files được stage để Human review.
