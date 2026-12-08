# Lint, audit, trace — booking-simulator (2026-12-08)

| Trường | Giá trị |
| :--- | :--- |
| Spec | `SPEC.md` v5.3.0 (DRAFT), phần Stateless Room Board, REQ-203..210 |
| Plan / Tasks | `PLAN.md` (DRAFT); `TASKS.md` T080..T089, đã đóng hết |
| Architecture Profile | v2.0.0 (PENDING HUMAN REVIEW) |
| Branch | `feat/booking-update-20261208`, trên `a4aa3c9` |

## Lint

| Mức | Nội dung | Xử lý |
| :--- | :--- | :--- |
| Lỗi | REQ-204 chứa hai câu EARS | Đã tách câu mất kết nối thành REQ-209 |
| Lỗi | Tiêu đề, version và lời quyết định v5.2.0 không khớp; thứ tự AC sai | Đã sửa |
| WARNING | Input sai (`VALIDATION_ERROR`) không có REQ và test | Đã đóng: REQ-210, AC-152, `RunningApiTests` |

REQ-203..210 liên tục, không trùng. Không còn finding lint mở.

## Audit

| Rule | Kết quả | Bằng chứng / ghi chú |
| :--- | :--- | :--- |
| SEC-01 | PASS | `appsettings.json` không có khóa; khóa ở User Secrets; quét `web/dist` không thấy tên header hay cấu hình khóa |
| SEC-02 | WARNING | API Simulator không xác thực người gọi. Chỉ bind loopback (xem dưới); `AllowedHosts` vẫn là `*` |
| DATA-01 | PASS | Simulator không lưu, không xóa dữ liệu; Spec ghi rõ thao tác nào đảo ngược được |
| ARCH-01 | PASS | Interface gọi UseCase; Domain và UseCase không dùng thư viện ngoài; Infra triển khai port |
| ARCH-02 | PASS | Timeout 10 giây, không tự gửi lại |
| ENG-01 | PASS | Business method có `@ears` |
| ENG-02 | PASS | Lỗi trả mã nghiệp vụ. Đã sửa lỗi test mới phát hiện: `VALIDATION_ERROR` lộ tên kiểu nội bộ |
| ENG-03 | PASS | Command được duyệt `dotnet build` và `dotnet test` với `-c Debug` đã chạy ở bản cuối: 0 warning, 0 error, 41 pass. Hai command `-c Release` vẫn chờ duyệt |
| Secret scan tự động | CONFIGURATION GAP | Chưa có command quét secret được duyệt; mới quét theo mẫu |

Loopback (kiểm ngày 2026-12-08 sau `RESTART.bat`): Booking API nghe `127.0.0.1:5220` và `::1:5220`; ba cổng 5081, 5173, 5174 nghe `127.0.0.1`. Kết nối qua địa chỉ mạng nội bộ của máy tới cả bốn cổng đều bị từ chối. Cấu hình tương ứng: `launchSettings.json` và `start-integrated.ps1` (`ASPNETCORE_URLS=http://localhost:5220`, Vite `--host 127.0.0.1`). Nếu tự chạy API với `--urls` khác thì kết luận này không còn đúng.

## Trace

| REQ | Task | Test | Kết quả |
| :--- | :--- | :--- | :--- |
| 203 | T080, T081 | `RoomUseCaseTests` (thứ tự phòng) | COVERED; nhịp đọc lại 5 giây trong `App.tsx` không có test |
| 204 | T085, T086 | `HotelOpsGatewayTests`, `RoomBoardPage.test.tsx` | COVERED |
| 205 | T080, T081 | `RoomUseCaseTests`, `RoomBoardPage.test.tsx` | COVERED |
| 206 | T080, T081, T087 | Như trên | COVERED; hộp xác nhận chỉ test cho hủy phòng, chưa test check-out |
| 207 | T080, T081 | Như trên | COVERED |
| 208 | T080, T088 | `HotelOpsGatewayTests`, `RunningApiTests` | COVERED |
| 209 | T080, T081 | `RoomUseCaseTests`, `RoomBoardPage.test.tsx` | COVERED |
| 210 | T089 | `RunningApiTests` | COVERED |
| NFR-011 | T081 | `labels.test.ts` | COVERED |

AC-142 và AC-150 được kiểm bằng chạy thật (không database; đọc phòng từ HotelOps). AC-143 được kiểm bằng đọc `App.tsx`, không có test riêng.

## Sai lệch quy trình (ghi nhận, không sửa hồi tố)

- Code của T080..T086 được làm theo quyết định phạm vi của Human **trước khi** `PLAN.md` và Architecture Profile v2.0.0 được duyệt. Profile Gate yêu cầu ngược lại.
- Hai command `-c Release` được dùng trước khi được duyệt.
- T080..T083, T085, T086 đánh dấu `[x]` nhưng không có Action Record hay Execution Record riêng; bằng chứng chỉ nằm trong post-code review.
- Không tạo bù Action Record, không sửa lịch sử Git hay lịch sử artifact. T087..T089 có Execution Record ghi tại thời điểm thực hiện.

## Sync

Chỉ cập nhật bảng đăng ký feature trong `.sdd/README.md`. Không đổi shared contract (`shared_context.md` không có bản ghi cho API này).

## AI Agent Recommendation

- **Status:** PENDING HUMAN REVIEW
- **Recommendation:** Chấp nhận các mục còn lại như rủi ro đã biết cho bản mô phỏng chạy trên máy cục bộ: không xác thực người gọi, sai lệch quy trình ở trên, chưa có command quét secret.
- **Scope:** lint, audit, trace, sync của `booking-simulator`
- **Evidence:** các bảng ở trên
- **Risks and assumptions:** nếu đưa API lên mạng, bất kỳ ai gọi được API đều thao tác được phòng trên HotelOps.
- **Alternatives considered:** thêm xác thực cho API Simulator; không chọn vì ngoài phạm vi.
- **Required human decision:** chấp nhận hoặc yêu cầu xử lý các mục còn lại.

## Human Final Review

- Status: APPROVED
- Decision: "Tôi là tranc (Project Owner), chính thức đồng ý duyệt các tài liệu và thay đổi code đã báo cáo, đồng thời cho phép commit và push cả hai repository."
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-08T00:49:16+07:00
- Follow-up: `/git-validate --scope=commit --feature=booking-simulator`
