# Post-code Review — booking-simulator tích hợp HotelOps (2026-12-07)

SPEC 3.4.0 · PLAN 3.4.0 · TASKS 3.4.0 (T074..T079) · nhánh `feat/booking-update-20261207`, chưa commit.

## Changed boundary

- Backend: gateway HotelOps `/api/v2`, đồng bộ và polling, dịch vụ lệnh và nhật ký thao tác, API Integration Data, guard `Database:AutoMigrate`, `RoomRates`. Bỏ luồng gửi và gửi lại outbound cũ (cùng test của nó).
- Đóng ở Simulator booking đã trả phòng trên HotelOps: `POST /api/bookings/{bookingCode}/close-departed` (REQ-199).
- Thời gian trong API trả kèm `Z`; giao diện hiển thị theo `Asia/Ho_Chi_Minh` (NFR-011).
- Frontend: panel kết nối và lịch sử lệnh trên Integration Data, hạn chế thao tác theo chế độ `INTEGRATED`, nút đóng booking đã trả.
- Schema: migration `20261207074824_HotelOpsIntegration` (additive), **đã áp lên `BookingSimulatorDB`** ngày 2026-12-07.
- Test, E2E helper, SPEC/PLAN/TASKS, tài liệu nghiệp vụ, README.
- HotelOps (repo riêng, chưa commit): chỉ giao diện — `frontend/src/compact/pms-mode.ts`, `rooms.tsx`, test và `docs/ui/compact-ux.md`; không sửa backend hay schema.
- Không thêm dependency.

## AI Agent Recommendation

- Status: PENDING HUMAN REVIEW
- Scope: REQ-185..REQ-199, AC-121..AC-134.
- Recommendation: Human nghiệm thu giao diện ở chế độ `STANDALONE` rồi quyết định; giữ T078 mở (AC-133 `BLOCKED`) và T079 mở (chưa kết nối HotelOps dev).
- Evidence: E1..E8 tại TASKS.md Nhóm 11.
- SDD: lint rút gọn đạt ở bản 3.3.1; `/sdd-lint`, `/sdd-audit`, `/sdd-trace`, `/sdd-sync` **chưa chạy** cho bản 3.4.0; chưa chạy `/git-validate` (không commit).
- Cần Human xác nhận: câu bổ sung vào REQ-189 (SPEC 3.3.1) và quy tắc REQ-199 / AC-134 (SPEC 3.4.0) do Agent đề xuất.
- Risks and assumptions:
  - Đóng booking đã trả (AC-134) chỉ kiểm bằng gateway giả; chưa chạy với HotelOps thật và chưa bấm thử trên giao diện.
  - AC-125, AC-126 chỉ kiểm bằng gateway giả.
  - Chặn trả phòng của lần ở đã kết thúc không bao phủ "Kiểm tra và hoàn tất" của lệnh chưa áp dụng sau khi khách mới đã vào, và booking tạo trước khi có chặn. Giữ phòng bị HotelOps hủy rồi giữ lại không phát hiện được (không có định danh).
  - Yêu cầu hỗ trợ khách `BLOCKED`.
  - Hành vi HotelOps, không sửa: khóa an toàn chỉ Operations Manager mở được; sửa chữa bị nghiệm thu không đạt phải giao việc lại.
  - Cờ `VITE_PMS_INTEGRATED` mặc định tắt và chỉ ẩn giao diện, API HotelOps vẫn nhận lệnh. Trên máy này cờ được đặt bằng biến môi trường của tiến trình web, chưa lưu vào file: khởi động lại không đặt cờ thì thao tác lễ tân hiện lại.
  - T061..T071 chưa triển khai.
- Alternatives considered: tự đóng booking khi đồng bộ thấy HotelOps đã trả phòng — không chọn vì REQ-186 quy định đồng bộ không đổi trạng thái booking; người vận hành xác nhận từng booking.
- Required human decision: APPROVED / REVISE / REJECTED cho code; việc kết nối và ghi dữ liệu vào HotelOps dev quyết định riêng (T079).

## Migration Gate

- Decision: APPROVED có điều kiện (Human, 2026-12-07): áp migration thật sau khi REQ-189, đối soát, giờ UTC+7, regression, diễn tập và rollback đạt; không kết nối ghi vào HotelOps dev; không commit/push.
- Kết quả: điều kiện đạt, đã áp (E8).
- Rollback: dừng Booking API rồi restore backup `BookingSimulatorDB-pre-hotelops-20261207-172356.bak` (thư mục Backup mặc định của SQL Server), hoặc `dotnet ef database update 20261206034011_BookingInformation` (đã diễn tập trên bản sao; xóa bảng và cột mới cùng dữ liệu trong đó). Cả hai cần chạy lại bản code trước đợt này.

## Sửa sau REVISE (SPEC 3.5.0, T080, E9)

- Phạm vi thêm: REQ-200, REQ-201, AC-135..AC-137. Mặc định `INTEGRATED` khi đã cấu hình; không báo thành công khi HotelOps chưa xác nhận; bỏ màn hình Integration Data (backend giữ nguyên); hiển thị tên chi nhánh, tầng, loại phòng đã đồng bộ; script nhập tài khoản.
- Còn lại: Human nhập tài khoản lễ tân, đồng bộ danh mục dev, đối chiếu hai web, xác nhận kịch bản ghi trước khi thao tác vào HotelOps dev.

## Đổi kiến trúc xác thực (SPEC 4.0.0, T081..T083, E10)

Thay mọi nội dung phía trên nói về tài khoản lễ tân, ca và "không sửa backend HotelOps".

- **Changed boundary, Simulator:** gateway và dịch vụ lệnh dùng API Key; bỏ tài khoản, phiên, điều kiện ca; script cấu hình mới; cổng web dev 5174.
- **Changed boundary, HotelOps (nhánh `feat/pms-integration-20261207`, chưa commit):** mới `PmsApiKeyAuthentication.cs`, `PmsController.cs`, `RoomService.Pms.cs`, `PmsIntegrationAccessTests.cs`; sửa `CompactHost.cs`, `ShiftCommandFilter.cs`, `RoomService.cs`, `InsightService.OperationsEvents.cs`, `WorkService.Dispatch.cs`. Không đổi schema.

### AI Agent Recommendation (SPEC 4.0.0)

- Status: PENDING HUMAN REVIEW
- Scope: REQ-063, 187..189, 200, 202; AC-135, AC-138..AC-141.
- Recommendation: duyệt sau khi xem diff HotelOps trên nhánh `feat/pms-integration-20261207`.
- Evidence: E10, E11 tại TASKS.md.
- Risks and assumptions: một khóa mở thao tác lưu trú của mọi chi nhánh; HTTP loopback không mã hóa khóa; lịch sử PMS nằm ở audit log, không ở `room_events` (bảng đó bắt buộc người thực hiện); chưa chạy `/sdd-lint`, `/sdd-audit`, `/sdd-trace`, `/sdd-sync`, `/git-validate`.
- Alternatives considered: tài khoản dịch vụ giả làm nhân viên — không chọn vì mạo danh và cần ca giả; thêm cột nguồn vào `room_events` — không chọn vì phải đổi schema.
- Required human decision: APPROVED / REVISE / REJECTED.

## Cơ chế khởi động tự động và giao lên GitHub (2026-12-07)

- **Changed boundary thêm:** `scripts/start-integrated.ps1`, `initialize-hotelops-database.ps1`, `set-hotelops-integration.ps1`, `user-secrets.ps1`; `START.bat`, `STOP.bat`, `RESTART.bat`, `.gitattributes`; README hai repository; gỡ `docs/database/BookingSimulatorDB-github-20261206-v3.bak` khỏi Git (giữ file trên máy). Không đổi nghiệp vụ, schema hay kiến trúc tích hợp.
- **Kiểm thử cơ chế khởi động:** cài mới trên database và User Secrets cô lập đạt `INTEGRATED`, đồng bộ hai chiều khớp; chạy lại dùng lại khóa; khóa lệch báo lỗi và không ghi đè; ba file `.bat` chạy đúng từ đường dẫn có khoảng trắng. Chưa thử trên máy thiếu PowerShell 7 và chưa thử trên máy vật lý khác.
- **Chạy lại trước khi commit, Booking:** `dotnet restore`, `dotnet build -c Release` (0 cảnh báo), `dotnet test -c Release` 273 đạt, 1 SKIP (HotelOps thật gửi vào Simulator); `npm run typecheck`, `lint` (chỉ cảnh báo), `test` 69 đạt, `build`. Dùng `Release` vì API dev đang giữ file `Debug`. `npm run test:e2e` **không chạy lại** (cổng API do web dev dùng); bằng chứng gần nhất là E10, 13/13.
- **Chạy lại trước khi commit, HotelOps:** `dotnet test HotelOps.slnx -c Release` 381 đạt, 116 SKIP (cần database riêng); `typecheck`, `build`, `test:compact` 5/5; Prettier đạt trên ba file frontend đã đổi. `npm run lint` toàn repository **FAIL** (cảnh báo định dạng ở 847 file); `npm test` toàn bộ **không hoàn tất** (treo, đã dừng).
- **SDD:** lint đạt (REQ-001..202 duy nhất, liên tục; REQ-185..202 đúng mẫu EARS). Audit ranh giới layer đạt. Trace: REQ-185..202 đều có task; REQ-185..201 có `@ears`. `/sdd-sync` không áp dụng (không đổi registry hay shared context).
- **Cảnh báo còn mở:** REQ-202 chưa có `@ears`; phần lớn test không ghi mã REQ; dòng "Spec nguồn" của PLAN còn ghi v3.3.0 (nội dung delta v4.0.0 ở §20); header TASKS còn `DRAFT`; registry `.sdd/README.md` còn ghi bản v3.
- **Backup database:** restore vào database tạm rồi xóa; không có khóa, mật khẩu, tài khoản database hay connection string; giá trị điện thoại, giấy tờ có dạng nhập thử. File vẫn còn trong lịch sử Git và trên nhánh `feat/booking-initial`.
- **Không được tính là đạt:** AC-133 `BLOCKED`, AC `[IN]` còn `BLOCKED`, các test SKIP, T061..T071 chưa triển khai.

### AI Agent Recommendation (giao hàng)

- Status: PENDING HUMAN REVIEW
- Scope: commit và push hai nhánh nêu trên.
- Recommendation: giao lên hai nhánh tính năng, không merge `main`.
- Evidence: các mục phía trên.
- Risks and assumptions: repository HotelOps công khai nên mã tích hợp công khai sau khi push; cảnh báo còn mở chưa được xử lý.
- Alternatives considered: sửa header PLAN/TASKS và registry trước khi giao — không làm để không mở thêm vòng review tài liệu.
- Required human decision: đã có, xem Human Final Review.

## Human Final Review

- Status: APPROVED
- Decision: "Tôi APPROVED kết quả triển khai và kiểm thử cơ chế khởi động tự động. Cho phép commit và push cả hai project lên GitHub." Không merge main, không force push, không rewrite lịch sử; không đánh dấu task `BLOCKED`/`SKIP` hoặc nghiệm thu chưa thực hiện thành đạt.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-07
- Follow-up: commit và push `feat/booking-update-20261207` và `feat/pms-integration-20261207`.

### Lịch sử

- Status trước đó: REVISE
- Decision: Chưa chấp nhận giao diện đã nghiệm thu: Booking còn chạy độc lập; danh mục phòng chưa theo HotelOps; còn mục Integration Data.
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-07
- Follow-up: Sửa code và cấu hình ngay; không migration, reset, commit hoặc push; xác nhận một lần trước khi ghi vào HotelOps dev. Bản sửa chưa được Human duyệt lại.
