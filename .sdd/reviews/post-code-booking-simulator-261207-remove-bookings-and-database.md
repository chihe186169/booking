# Post-code review — booking-simulator: bỏ trang Booking và database (2026-12-07)

| Trường | Giá trị |
| :--- | :--- |
| Spec | `SPEC.md` v5.3.0 (DRAFT) |
| Architecture Profile | v2.0.0 (PENDING HUMAN REVIEW) |
| Branch | `feat/booking-update-20261208`, trên commit `a4aa3c9` |

## Ranh giới thay đổi

- Backend: gỡ persistence, migration, booking, tích hợp hai chiều và chế độ độc lập; còn `GET /api/rooms` và `POST /api/rooms/{roomId}/actions`. Đây là thay đổi phá vỡ contract cũ.
- Web: chỉ còn Room Board.
- Script: `start-integrated.ps1` không tạo hay kết nối database Booking.
- Không thay đổi database nào.
- HotelOps (repository riêng, branch `feat/pms-integration-20261208`, trên `2e914702`): chỉ sửa web để tự cập nhật tình trạng phòng, gồm `frontend/src/compact/rooms.tsx`, `frontend/src/compact/ui.tsx`, `frontend/tests/compact-pms-integrated.mjs`. Không sửa API, schema hay phân quyền.

## Coverage

| REQ | Bằng chứng |
| :--- | :--- |
| 203, 205, 206, 207 | `tests/BookingSimulator.Api.Tests/Rooms/RoomUseCaseTests.cs`, `web/src/pages/RoomBoardPage.test.tsx` |
| 204 | Hai file trên và `Integration/HotelOpsGatewayTests.cs` |
| 208 | `Integration/HotelOpsGatewayTests.cs`, `Http/RunningApiTests.cs` (TLS, chuyển hướng) |
| 209 | `Rooms/RoomUseCaseTests.cs`, `web/src/pages/RoomBoardPage.test.tsx` |
| 210 | `Http/RunningApiTests.cs` |

## Kết quả kiểm tra

| Lệnh | Kết quả |
| :--- | :--- |
| `dotnet test BookingSimulator.slnx -c Release` | 22 pass, 0 fail (cấu hình Release vì API đang chạy giữ file Debug) |
| `npm run typecheck` | pass |
| `npm run lint` | pass, 2 cảnh báo có sẵn ở `use-resource.ts` |
| `npm run test` | 3 file, 7 test pass |
| `npm run build` | pass |
| `npm run test:e2e` | 2 pass |
| Chạy thật bằng script khởi động | Đọc được 96 phòng ở 2 chi nhánh; kiểm tra giao diện chỉ đọc, không lỗi console |

Số test giảm mạnh so với đợt trước vì test của các chức năng đã bỏ bị xóa theo.

Đã chạy `/sdd-lint`, `/sdd-audit`, `/sdd-trace`, `/sdd-sync` ngày 2026-12-08: xem `lint-audit-trace-booking-simulator-261208.md`.

## Rủi ro còn lại

- API Simulator không xác thực người gọi; chỉ an toàn khi bind loopback.
- Không còn theo dõi lệnh không rõ kết quả hay đối soát booking.
- Web HotelOps ở chế độ tích hợp vẫn ẩn nút chuyển phòng và chỉ sang Booking Simulator, nên không web nào chuyển phòng được.
- `docs/test-case-governance.md`, `docs/testing-workflow.md` và các file Report `.docx` chưa được rà theo phạm vi mới.

## Bổ sung v5.1.0 — tình trạng phòng theo HotelOps

- Spec `SPEC.md` v5.1.0 (DRAFT), REQ-204, AC-149, AC-150. API đổi giá trị `status` (`DIRTY`, `CLEANING`, `INSPECTION` gộp thành `NEEDS_CLEANING`) và thêm `secondaryStatus`.
- Kết quả: `dotnet test -c Release` 30 pass; web typecheck, build pass; lint còn 2 cảnh báo có sẵn; `npm run test` 8 pass; `npm run test:e2e` 2 pass.
- Đọc thật sau khi khởi động lại API Booking: Chi nhánh Bùi Viện 48 phòng, Sẵn sàng 37, Đã đặt 0, Có khách 1, Cần dọn dẹp 9, Bảo trì 1.
- Chưa có dữ liệu thật cho nhãn thứ hai và phòng ngưng sử dụng; mới kiểm bằng test.

- v5.2.0 (AC-151): `secondaryStatus` được thay bằng `secondaryReadiness` (mã chi tiết của HotelOps). Chạy lại: `dotnet test -c Release` 31 pass, `npm run test` 9 pass, e2e 2 pass, typecheck và build pass.

## Kết quả mới nhất (2026-12-08, Spec 5.2.1)

- Booking: `dotnet build -c Release` 0 warning, 0 error; `dotnet test -c Release` 31 pass; `npm run typecheck`, `npm run build` pass; `npm run lint` pass với 2 cảnh báo có sẵn; `npm run test` 9 pass; `npm run test:e2e` 2 pass.
- HotelOps web: test mới fail trước khi sửa và pass sau khi sửa; typecheck và prettier pass; `npm test` 3857 test, 3851 pass, 5 fail, 1 skipped. Năm test fail thuộc `hotel-router-integration`, `shift-planning-vietnamese`, `workday-router`, không dùng phần web đã sửa; chưa so với baseline.

## Hoàn thiện sau nghiệm thu (2026-12-08, Spec 5.3.0)

- **T084:** Human xác nhận: "Tôi đã nghiệm thu trực tiếp T084, cả sáu bước đều đạt và trạng thái hai web đồng bộ đúng."
- **Sửa:** thông báo lặp chữ "phòng"; `VALIDATION_ERROR` lộ tên kiểu nội bộ và lẫn câu tiếng Anh của framework (REQ-210).
- **Test mới:** `RunningApiTests` chạy API thật với HotelOps giả trên loopback, không dùng User Secrets hay khóa thật.
- **Kết quả:** `dotnet build -c Release` 0 warning, 0 error; `dotnet test -c Release` 41 pass; command đã duyệt `dotnet build` và `dotnet test` với `-c Debug` cũng đạt (41 pass); `npm run typecheck`, `build` pass; `lint` pass với 2 cảnh báo có sẵn; `npm run test` 9 pass; `npm run test:e2e` 2 pass.
- **`STOP.bat`, `START.bat`, `RESTART.bat`:** chạy thật, thoát mã 0; sau khi khởi động đọc được 96 phòng ở 2 chi nhánh; không tạo hay kết nối database Booking. `BookingSimulatorDB` không bị xóa.
- **Loopback:** kết nối qua địa chỉ mạng nội bộ tới cả bốn cổng bị từ chối.
- **Ghi lên HotelOps:** Agent không gửi thao tác nghiệp vụ nào; chỉ đọc phòng và gửi input sai bị chặn tại Simulator.

### So 5 test fail của HotelOps với baseline

Chạy ba file `hotel-router-integration`, `shift-planning-vietnamese`, `workday-router` trên ba bản: đang sửa, commit `2e914702` chưa sửa, và `main` `0be6ce6c`.

| Lần | Đang sửa | `2e914702` | `main` |
| :--- | :--- | :--- | :--- |
| 1 | 102 pass, 1 fail | 98 pass, 5 fail | 98 pass, 5 fail |
| 2 | 98 pass, 5 fail | 99 pass, 4 fail | không chạy |
| 3 | 98 pass, 5 fail | 98 pass, 5 fail | không chạy |

Cùng một nhóm năm tên test fail, số lượng đổi giữa các lần chạy. Kết luận: **không phải regression** do thay đổi mới; đây là lỗi có sẵn và không ổn định theo thời gian chạy. Chưa sửa vì ngoài phạm vi.

### Sai lệch quy trình

Code được làm trước khi `PLAN.md` và Architecture Profile v2.0.0 được duyệt; một số task thiếu Action Record. Chi tiết trong `lint-audit-trace-booking-simulator-261208.md`.

## AI Agent Recommendation

- **Status:** PENDING HUMAN REVIEW
- **Recommendation:** Approve để commit và push hai branch ngày 2026-12-08. Việc chuyển phòng ở HotelOps để quyết định riêng.
- **Scope:** thay đổi code của Booking và ba file web HotelOps nêu ở "Ranh giới thay đổi"
- **Evidence:** các bảng kết quả ở trên
- **Risks and assumptions:** mục "Rủi ro còn lại"; T084 được Human nghiệm thu trước hai chỉnh sửa thông báo lỗi và thông báo kết quả.
- **Alternatives considered:** sửa năm test HotelOps có sẵn; không chọn vì ngoài phạm vi.
- **Required human decision:** duyệt thay đổi code để commit và push.

## Human Final Review

- Status: APPROVED
- Decision: "Tôi là tranc (Project Owner), chính thức đồng ý duyệt các tài liệu và thay đổi code đã báo cáo, đồng thời cho phép commit và push cả hai repository."
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-08T00:49:16+07:00
- Follow-up: `/git-validate --scope=commit --feature=booking-simulator`
