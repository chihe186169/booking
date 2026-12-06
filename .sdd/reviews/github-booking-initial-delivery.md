# Đưa Booking lên GitHub — 2026-12-06

## Shadow Plan

- Outcome: repository GitHub private `chihe186169/booking`, code và database hiện có trên nhánh `feat/booking-initial`; không push `main`.
- Phạm vi: snapshot mã nguồn, tests, cấu hình không chứa secret, tài liệu, migrations và bản sao lưu đầy đủ `BookingSimulatorDB`.
- Không bao gồm: database HotelOps, credential, dữ liệu cá nhân chưa được cho phép theo policy, dependencies đã cài, build output, private key và dotenv.
- Acceptance: xác minh repository private; nhánh remote trùng commit local; backup hiện tại được kiểm tra bằng `RESTORE VERIFYONLY` và SHA-256; có hướng dẫn khôi phục; không có secret trong commit hoặc backup được upload.
- Bước thực hiện: giải quyết review code hiện có; chuẩn bị GitHub CLI và authentication; xác định SQL Server/configuration mechanism được duyệt; tạo backup COPY_ONLY mới và kiểm tra dữ liệu/secret; chuẩn bị ignore rules và hướng dẫn restore; scan snapshot; chạy git validation; commit; tạo repository private và push duy nhất nhánh đã chọn; xác minh remote.
- Không dùng các backup trước migration làm snapshot hiện tại.

## Evidence

- Git chưa có commit hoặc remote trước task.
- Đã tạo nhánh `feat/booking-initial`, xác minh bằng `git symbolic-ref --short HEAD`.
- GitHub CLI `gh` chưa có trên PATH hoặc hai vị trí cài đặt thông dụng đã kiểm tra; chưa xác minh authentication GitHub.
- `.gitignore` hiện chưa loại trừ `bin/` và `obj/`; danh sách untracked có các binary trong `src/BookingSimulator.Api/bin/`.
- Schema/seed: `src/BookingSimulator.Api/Infra/Persistence/Migrations/`, `SeedData.cs`; có script `plans/reports/migration-v4-idempotent-261206.sql`.
- `.sdd/reviews/post-code-booking-simulator-261206-t056.md` có Human Final Review `PENDING`; báo cáo ghi TRACE-T1, integration chưa kiểm chứng và sync chưa chạy. Không đủ điều kiện tuyên bố git validation READY.
- Người dùng đã yêu cầu repository private, giao Agent chọn nhánh, upload code và cả dữ liệu hiện có. Không coi yêu cầu này là approval thay cho review code đang pending.

## Action Record

- Approved scope: yêu cầu hội thoại về tạo repository/nhánh và upload code/database; review code và material checkpoint bền vững còn thiếu.
- File boundary: báo cáo này; Git branch metadata. Chưa sửa source, chưa stage hoặc commit.
- Exact commands/result: `git switch -c feat/booking-initial` — exit 0 sau escalation quyền ghi Git; `git symbolic-ref --short HEAD` — `feat/booking-initial`.
- Checkpoint: external side effect (tạo repo/push) chưa thực hiện; database backup/export chưa thực hiện.
- Residual blockers: post-code review PENDING, GitHub CLI/authentication chưa sẵn sàng, database export/configuration/secret scan chưa thực hiện, validation chưa READY.
- Sync-back decision: không đổi behavior/schema/public contract; không tự sửa feature approvals hoặc tuyên bố các kiểm tra cũ là kết quả hiện tại.

## AI Agent Recommendation

- Status: PENDING HUMAN REVIEW
- Scope: delivery private `chihe186169/booking`, nhánh `feat/booking-initial`, code và snapshot dữ liệu hiện có của `BookingSimulatorDB`.
- Recommendation: hoàn tất review code hiện có và checkpoint delivery trước remote side effects; dùng backup COPY_ONLY hiện tại có kiểm tra, kèm migrations và hướng dẫn restore.
- Evidence: các nguồn và command ở trên.
- Risks and assumptions: chưa kiểm tra nội dung database để loại trừ secret/PII; repo private vẫn không thay thế secret scan. Backup hiện hữu được ghi nhận là backup trước migration, không đại diện mặc định cho dữ liệu hiện tại.
- Alternatives considered: chỉ migrations/seed không đáp ứng lựa chọn của người dùng; push main trái yêu cầu; dùng backup cũ có nguy cơ thiếu dữ liệu/schema hiện tại.
- Required human decision: review báo cáo post-code hiện có; checkpoint cho tạo repository private, backup/export được kiểm tra và push nhánh nêu trên; cung cấp identity reviewer cho persisted review. Không tự approve hoặc bỏ qua validation.

## Human Final Review

- Status: PENDING
- Decision:
- Reviewer:
- Reviewed at:
- Follow-up: giải quyết các blocker nêu trên trước commit/push.

## Action Record — tiếp tục theo yêu cầu upload

- Người dùng tiếp tục yêu cầu đẩy code/database; xác nhận toàn bộ dữ liệu hiện có là dữ liệu thử nghiệm.
- Workspace hiện tại là v3 đã rollback từ v4, theo `TASKS.md` và `plans/reports/rollback-v4-to-v3-261206-1830.md`. Review `.sdd/reviews/post-code-booking-simulator-261206-t042.md` có Human Final Review APPROVED; review v4 pending chỉ còn là lịch sử, không phải blocker của snapshot v3.
- Đã cài GitHub CLI 2.106.1. Authentication chưa hoàn tất; đang chờ người dùng xác thực bằng browser. Không lưu mã đăng nhập/token vào repository.
- Đã thêm ignore rules cho bin, obj, tsbuildinfo, playwright-report, test-results. Chưa thay đổi mã nghiệp vụ.
- Scan file candidate: hai match trong `docs/testing-workflow.md` là example/test và type annotation, không phải credential thật; không in giá trị. Database IntegrationSettings chỉ chứa tham chiếu `HOTELOPS_API_KEY`.
- Database: Windows authentication vào `lpc:.\CHI` thành công ngoài sandbox. `sqlcmd` tạo backup bằng `BACKUP DATABASE [BookingSimulatorDB] ... WITH COPY_ONLY,CHECKSUM`; `RESTORE VERIFYONLY ... WITH CHECKSUM` thành công. Thử đầu tiên sai separator đường dẫn, không tạo backup; đã sửa đường dẫn, không sửa dữ liệu nghiệp vụ.
- Backup: `docs/database/BookingSimulatorDB-github-20261206-v3.bak`, 5.689.344 byte; SHA-256 `9ED001E1CFE63906A9C44CB081FB539B60B4E98DE8E714133CBE08F07676E559`. Hướng dẫn tại `docs/database/README.md`.
- Snapshot: 10 phòng, 7 booking, 45 booking event, 8 lịch sử chuyển phòng, 4 migrations, 1 integration setting, 0 inbound receipt. Không truy xuất nội dung tên/điện thoại/giấy tờ ra tool output.
- Frontend: `npm run test` PASS 58/58; `npm run lint` exit 0, 14 warning có disposition trong review v3; `npm run typecheck` PASS; `npm run build` PASS.
- Backend: `dotnet test BookingSimulator.slnx -c Debug --nologo` lần đầu bị sandbox chặn NuGet (NU1301). Lần chạy ngoài sandbox restore thành công nhưng build FAIL MSB3027/MSB3021 vì API PID 23436 đang khóa executable. Không tự tắt process của người dùng; đã hỏi quyền tạm dừng và khởi động lại, đang chờ trả lời.
- Remaining blockers: GitHub authentication, quyền tạm dừng API để hoàn tất backend validation. Chưa tuyên bố git validation READY; chưa commit, chưa tạo remote repository, chưa push. Không có process dev mới được tạo; auth CLI đang chờ người dùng.

## Action Record — GitHub đã xác thực và tạo repository

- Authentication CLI kết thúc exit 0, `Logged in as chihe186169`; `gh api user --jq .login` ngoài sandbox xác nhận `chihe186169`. Lỗi `auth status` trong sandbox là network access denied, không phải bằng chứng token thực sự invalid.
- Sau yêu cầu tiếp tục của người dùng, `gh repo create chihe186169/booking --private --description ...` exit 0, trả `https://github.com/chihe186169/booking`.
- Remote local được liên kết với `https://github.com/chihe186169/booking.git`.
- API PID 23436 vẫn đang chạy. Chưa nhận câu trả lời cho câu hỏi riêng về quyền tạm dừng API; không coi việc hoàn tất login là quyền dừng process.
- Chưa commit/push, chưa tuyên bố validation READY; frontend và backup đã có kết quả ở trên. Repository remote hiện chưa có source hoặc backup.

## Action Record — kiểm tra và chuẩn bị initial commit

- Người dùng đã cho phép tạm dừng API và yêu cầu tiếp tục upload project/database. Không thay đổi review code v3 hoặc tự approve recommendation.
- Đã xác minh PID 23436 là executable của project rồi tạm dừng. `dotnet test BookingSimulator.slnx -c Debug --nologo` ngoài sandbox: PASS 255, SKIP 2 HotelOps thật, FAIL 0.
- `dotnet build BookingSimulator.slnx -c Debug --nologo`: lần đầu bị sandbox chặn NuGet; chạy lại ngoài sandbox PASS, 0 warning, 0 error.
- `npm run test:e2e`: lần đầu sandbox treo ở teardown, đã dừng đúng cây runner/preview của task sau khi dừng thường thất bại. Chạy lại ngoài sandbox exit 0, PASS 1 app shell, SKIP 7 vì thiếu cấu hình API/database cô lập. Không tuyên bố đây là 8 test nghiệp vụ PASS; evidence đầy đủ v3 vẫn ở review T042 đã APPROVED.
- API được khởi động lại bằng `dotnet run --no-build --project D:/FULearning/Booking/src/BookingSimulator.Api --launch-profile http`; launcher PID 25512, cổng 5220, workspace D:/FULearning/Booking; log stdout/stderr tại plans/reports/github-delivery-api.*.log được gitignore. Đây là khôi phục API theo yêu cầu người dùng, không phải dev process tạm còn sót.
- Scan staged snapshot 373 file: 0 match credential value-shaped; không có dotenv, private key, node_modules, dist, bin, obj trong staged scope. Backup SHA-256 không đổi.
- Validation scope: initial commit của snapshot v3 đã có Human code review APPROVED. SPEC 3.0.1 APPROVED & LOCKED; trace T042 APPROVED có disposition TRACE-T1; baseline Constitution không bị sửa nội dung trong task; không đổi behavior, dependency, schema hoặc public contract. Archived v4 là hồ sơ lịch sử đã rollback, không cấp execution authority.
- GIT VALIDATION: READY cho initial commit snapshot v3 và backup thử nghiệm. Tests/lint/typecheck/build hiện tại exit 0 với các SKIP và warning được ghi rõ; không claim tích hợp HotelOps đã được kiểm chứng. Quyền upload nhánh private được người dùng yêu cầu explicit, không mở quyền push mặc định cho task khác.
- Commit dự kiến: `feat: import booking simulator with database snapshot`; remote `https://github.com/chihe186169/booking.git`; branch `feat/booking-initial`. Không tạo hoặc push main.

## Delivery Result

- `git commit -m 'feat: import booking simulator with database snapshot'`: exit 0; commit `cd397f76a95fbc27931d6b5857b84522dbb3cbdd`, 373 file.
- `gh auth setup-git` và `git push -u origin feat/booking-initial`: exit 0.
- `git ls-remote --heads origin` xác nhận nhánh `feat/booking-initial` trùng commit local; không có nhánh main. GitHub chọn nhánh đầu tiên này làm default branch.
- GitHub API xác nhận `isPrivate: true` và backup remote kích thước 5.689.344 byte. Blob SHA remote `a98f25edd6ef9eef35eb6b55a7c3c91d3d5df4df` trùng `git hash-object` local.
- Repository: https://github.com/chihe186169/booking/tree/feat/booking-initial . Hướng dẫn restore và backup ở `docs/database/`.
- Worktree sạch sau upload đầu tiên; record này bổ sung evidence delivery. Không còn blocker cho yêu cầu upload. Các giới hạn kiểm thử tích hợp/E2E đã nêu vẫn giữ nguyên; không tự approve review hoặc thay đổi acceptance nghiệp vụ.
