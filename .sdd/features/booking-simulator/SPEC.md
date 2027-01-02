# SPEC — Lightweight Booking Simulator

## v6.x — HotelOps chủ động: đẩy phòng và đồng bộ yêu cầu sang Booking (một chiều)

| Trường | Giá trị |
| :--- | :--- |
| Version | `6.0.0` |
| Status | `DRAFT — PENDING HUMAN REVIEW` (code đã làm theo bản nháp này; chưa được Human duyệt) |
| Hiệu lực | Bổ sung và thay thế một phần mục v5.x bên dưới: **thay thế** REQ-203 (nguồn đọc phòng), REQ-206, REQ-207, REQ-208, REQ-209 (điều kiện lỗi), câu "Simulator không lưu dữ liệu" của Phạm vi và mọi nội dung về "gọi HotelOps"; REQ-204, 205, 210 còn hiệu lực. Mục v5.x giữ nguyên làm tham chiếu |
| Architecture Profile | `.sdd/architecture-profile.md` v2.0.0 không thêm package hay database, **nhưng dòng "Tích hợp: REST một chiều gọi đi từ Simulator tới HotelOps" và mục "Dữ liệu HotelOps" của profile không còn đúng**; cần Human cập nhật profile và `CLAUDE.md` |
| Breaking change | Booking không còn gọi HotelOps; bỏ cấu hình `Integration:HotelOps:*`; `POST /api/rooms/{roomId}/actions` trả `202` thay vì `204`; `RoomBoard` thêm `stale`, `readAt` là lúc HotelOps đẩy; bỏ `turnoverNo` khỏi phòng; mã lỗi `HOTELOPS_UNREACHABLE`, `HOTELOPS_REJECTED`, `HOTELOPS_RESULT_UNKNOWN` bị thay bằng mã mới |

### Quyết định của Human (nguyên văn)

- "hiện tại tôi muốn hotelops call api sang booking để lấy trạng thái, không cho booking gửi post sang Hotelops nữa"
- "Viết api bên con booking. Rồi con hotel ops call api của con booking đồng bộ trạng thái"
- "Khi tạo book thì cần chờ con hotel ops đồng bộ nữa"
- "chuyển hẳn sang HotelOps đẩy cả danh sách phòng sang Booking, Booking không được phép gọi sang HotelOps"
- "xóa cả những phần được khoanh đỏ, các số lần ở từng phòng xóa hết cho tôi" (bỏ dòng mô tả dưới tiêu đề, nút "Làm mới", chỉ báo "Đã kết nối HotelOps" ở thanh bên và số "Lượt" ở từng phòng)

### Phạm vi

Mọi lời gọi giữa hai hệ thống do **HotelOps** khởi xướng. Simulator không mở kết nối ra ngoài, không giữ địa chỉ hay khóa của HotelOps. HotelOps đẩy toàn bộ danh sách phòng sang Simulator; người vận hành đặt hoặc hủy phòng chỉ tạo một **yêu cầu chờ đồng bộ**; HotelOps lấy yêu cầu, tự quyết định hợp lệ (kể cả kiểm tra `rowVersion`) rồi báo kết quả. HotelOps vẫn là nơi duy nhất quyết định trạng thái phòng.

Simulator giữ **danh sách phòng và yêu cầu đồng bộ trong bộ nhớ tiến trình**: không database, không file, mất khi API khởi động lại (giả định của Agent, chưa được Human xác nhận; Human chưa trả lời câu hỏi chọn nơi lưu). Phần code phía HotelOps gọi API này nằm ngoài repository này.

### Functional Requirements

**REQ-211** — *Event-driven*

> **WHEN** người vận hành chọn "Đặt phòng" hoặc "Hủy phòng", **the Booking Simulator SHALL** tạo một yêu cầu `PENDING_SYNC` mang mã yêu cầu, mã phòng, thao tác và `rowVersion` đang hiển thị, trả `202` kèm yêu cầu đó, và không gửi bất kỳ yêu cầu nào sang HotelOps.

> **IF** phòng đã có một yêu cầu `PENDING_SYNC`, **THEN the Booking Simulator SHALL** từ chối yêu cầu mới bằng `409` `SYNC_PENDING` và không tạo thêm.

**REQ-212** — *Event-driven*

> **WHEN** HotelOps gọi `GET /api/sync/requests`, **the Booking Simulator SHALL** trả các yêu cầu theo thứ tự tạo, cũ trước; không chỉ định `status` thì chỉ trả yêu cầu `PENDING_SYNC`, chỉ định `PENDING_SYNC`, `APPLIED` hoặc `REJECTED` thì trả đúng nhóm đó. Yêu cầu `PENDING_SYNC` chỉ được trả sau khi đã tạo đủ độ trễ đồng bộ (REQ-219).

**REQ-213** — *Event-driven*

> **WHEN** HotelOps gọi `PUT /api/sync/requests/{requestId}/result` với `outcome` là `APPLIED` hoặc `REJECTED` (kèm `errorCode` tối đa 64 ký tự và `message` tối đa 300 ký tự khi từ chối), **the Booking Simulator SHALL** ghi kết quả, mở lại phòng cho yêu cầu mới và trả `204`.

- Báo lặp đúng kết quả đã ghi trả `204`, không đổi gì.
- `outcome` thiếu, là `PENDING_SYNC` hoặc không đọc được, hoặc chuỗi quá dài: `400` `VALIDATION_ERROR`, yêu cầu vẫn `PENDING_SYNC`.
- Yêu cầu không tồn tại: `404` `SYNC_REQUEST_NOT_FOUND`. Yêu cầu đã có kết quả khác: `409` `SYNC_RESULT_CONFLICT`, giữ kết quả cũ.
- Kết quả `APPLIED` không mang `errorCode` hay `message`.

**REQ-214** — *State-driven*

> **WHILE** phòng có yêu cầu đang đồng bộ, **the Booking Simulator SHALL** không cho thao tác nào trên phòng đó và **SHALL NOT** hiện nhãn, dòng chữ hay thông báo "chờ HotelOps đồng bộ" nào; yêu cầu `REJECTED` hiện lý do trong 10 phút sau khi nhận kết quả, phòng trở về trạng thái HotelOps và được thao tác lại; yêu cầu `APPLIED` không hiện gì.

**REQ-215** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ phục vụ API đồng bộ (`/api/sync/*`) cho người gửi đúng khóa trong header `X-Booking-Sync-Key` (so sánh thời gian cố định), lấy khóa từ cấu hình phía server (`Integration:BookingSync:ApiKey`), không đưa khóa vào giao diện, response hay log; thiếu hoặc sai khóa thì trả `401` `SYNC_KEY_REJECTED`, chưa cấu hình khóa thì trả `503` `SYNC_NOT_CONFIGURED` cho mọi lời gọi.

**REQ-216** — *Event-driven*

> **WHEN** HotelOps gọi `PUT /api/sync/rooms` với danh sách `rooms`, **the Booking Simulator SHALL** thay toàn bộ danh sách phòng đang giữ bằng danh sách mới, ghi lại lúc nhận, quy đổi `operationalStatus` và `readiness` gốc của HotelOps sang trạng thái hiển thị theo REQ-204, và trả `204`.

- Mỗi phòng bắt buộc có `roomId` (số dương), `branchCode`, `code`, `operationalStatus`, `readiness`, `rowVersion`; các trường `branchId`, `branchName`, `isBlocked`, `floor`, `floorNumber`, `roomTypeCode`, `roomTypeName`, `capacity`, `cleaningStatus` là tùy chọn.
- Danh sách rỗng là hợp lệ và xóa hết phòng. Tối đa 5000 phòng; `roomId` không được trùng.
- Thiếu `rooms`, phòng rỗng, thiếu hoặc sai trường bắt buộc, số âm, trùng `roomId`, quá số lượng hoặc body không đọc được: `400` `VALIDATION_ERROR` nêu phòng thứ mấy và trường nào sai, **không đổi gì** — Simulator giữ nguyên lần đẩy trước.

**REQ-217** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** mở kết nối mạng ra bất kỳ hệ thống nào, kể cả khi cấu hình `Integration:HotelOps:*` của bản cũ còn trên máy; các cấu hình đó bị bỏ qua.

**REQ-218** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị Room Board chỉ gồm tiêu đề "Tình trạng phòng", bộ lọc, số đếm và các thẻ phòng, không có dòng mô tả dưới tiêu đề, nút "Làm mới", chỉ báo kết nối HotelOps ở thanh bên hay số lượt quay vòng của từng phòng; bảng tự cập nhật định kỳ.

**REQ-219** — *State-driven*

> **WHILE** `Integration:BookingSync:DelaySeconds` (0 đến 60, mặc định 3; ngoài khoảng thì dùng 3) lớn hơn 0, **the Booking Simulator SHALL** mô phỏng độ trễ đồng bộ theo cả hai chiều: (a) danh sách phòng HotelOps đẩy chỉ được hiển thị sau khi đã nhận đủ độ trễ — lần đẩy đầu tiên hiện ngay để bảng không trống, `readAt` là lúc nhận lần đẩy đang hiển thị, còn `stale` tính theo lần đẩy mới nhất kể cả khi nó chưa hiển thị; (b) yêu cầu `PENDING_SYNC` chỉ lộ ra cho HotelOps sau khi đã tạo đủ độ trễ; (c) thao tác của chính người vận hành hiện ngay trên Booking dưới dạng kết quả dự kiến (đặt thì `RESERVED`, hủy thì trạng thái sẵn sàng của phòng) và giữ nguyên cho tới khi lần đẩy hiển thị đã mới hơn lúc HotelOps báo `APPLIED`, hoặc sau tối đa độ trễ cộng 30 giây; yêu cầu bị từ chối thì kết quả dự kiến bị bỏ ngay.

**REQ-209 (thay thế trong v6.0.0)** — *Unwanted*

> **IF** HotelOps chưa đẩy danh sách phòng nào kể từ khi API chạy, **THEN the Booking Simulator SHALL** trả `503` `ROOMS_NOT_SYNCED` và không hiện phòng nào; **IF** lần đẩy gần nhất đã quá `Integration:BookingSync:StaleAfterSeconds` giây (mặc định 60), **THEN** Simulator SHALL đánh dấu `stale: true`, vẫn hiện bảng nhưng không cho thao tác nào và báo rõ trên màn hình.

### API của Simulator (v6.0.0)

| Method | Path | Kết quả |
| :--- | :--- | :--- |
| `GET` | `/api/rooms` | `200` `{ readAt, stale, rooms: [{ room, rowVersion, availableActions, sync }] }`; `readAt` là lúc HotelOps đẩy gần nhất; `sync` là yêu cầu `PENDING_SYNC` hoặc `REJECTED` gần đây, hoặc `null`; `503` `ROOMS_NOT_SYNCED` khi chưa có phòng |
| `POST` | `/api/rooms/{roomId}/actions` | Body `{ action, rowVersion }`, `action` là `RESERVE` hoặc `CANCEL`; thành công `202` `{ requestId, roomId, action, rowVersion, status, createdAt, resolvedAt, errorCode, message }` |
| `PUT` | `/api/sync/rooms` | Body `{ rooms: [...] }`; `204`; cần `X-Booking-Sync-Key` |
| `GET` | `/api/sync/requests?status=` | `200` `{ readAt, requests: [...] }`; cần `X-Booking-Sync-Key` |
| `PUT` | `/api/sync/requests/{requestId}/result` | Body `{ outcome, errorCode?, message? }`; `204`; cần `X-Booking-Sync-Key` |

Lỗi theo schema `{ error_code, message, request_id, timestamp }`: `VALIDATION_ERROR` 400, `SYNC_KEY_REJECTED` 401, `SYNC_REQUEST_NOT_FOUND` 404, `SYNC_PENDING` 409, `SYNC_RESULT_CONFLICT` 409, `ROOMS_NOT_SYNCED` 503, `SYNC_NOT_CONFIGURED` 503, `INTERNAL_ERROR` 500.

### Acceptance Criteria

| ID | Tiêu chí | REQ |
| :--- | :--- | :--- |
| AC-154 | Đặt hoặc hủy phòng trả `202` `PENDING_SYNC` | 211 |
| AC-155 | Phòng đang chờ nhận yêu cầu thứ hai bị `409` `SYNC_PENDING`, phòng khác không bị ảnh hưởng; 50 yêu cầu đồng thời cho một phòng chỉ tạo một | 211 |
| AC-156 | `GET /api/sync/requests` mặc định chỉ có yêu cầu chờ, cũ trước; lọc theo `status` đúng nhóm | 212 |
| AC-157 | Báo `APPLIED` hoặc `REJECTED` làm yêu cầu rời nhóm chờ; báo lặp đúng kết quả trả `204`, báo kết quả khác trả `409` | 213 |
| AC-158 | Body báo kết quả thiếu `outcome`, `outcome` là `PENDING_SYNC` hoặc `DONE`, JSON dở hoặc trống đều `400` và yêu cầu vẫn chờ; mã yêu cầu lạ `404` | 213 |
| AC-159 | Phòng đang chờ hiện nhãn chờ và không có nút; phòng bị từ chối hiện lý do và vẫn đặt lại được; sau 10 phút lý do biến mất | 214 |
| AC-160 | Thiếu hoặc sai khóa đồng bộ đều `401` ở cả ba endpoint và response không chứa khóa; chưa cấu hình khóa thì `503` kể cả khi gửi khóa bất kỳ | 215 |
| AC-161 | Đẩy danh sách hợp lệ thì `GET /api/rooms` trả đúng các phòng, trạng thái quy đổi theo REQ-204 và `rowVersion` đã đẩy; đẩy lần hai thay hoàn toàn lần một | 216 |
| AC-162 | Mọi dạng body sai (`{}`, `rooms: null`, phòng `null`, thiếu trường, sai kiểu, JSON dở, trống) đều `400` `VALIDATION_ERROR` không lộ tên kiểu nội bộ và danh sách phòng cũ còn nguyên; thông báo nêu phòng và trường sai | 216 |
| AC-163 | Chạy API với cấu hình `Integration:HotelOps:*` cũ trỏ tới một máy chủ đang lắng nghe, thực hiện mọi thao tác: máy chủ đó nhận 0 kết nối | 217 |
| AC-164 | Màn hình không có nút "Làm mới", dòng mô tả dưới tiêu đề, chỉ báo "Đã kết nối HotelOps" hay chữ "Lượt" ở thẻ phòng | 218 |
| AC-166 | Độ trễ 3 giây: lần đẩy thứ hai không hiện trước 3 giây; nhiều lần đẩy thì hiện lần mới nhất đã đủ 3 giây; lần đẩy đầu hiện ngay; `DelaySeconds=0` hiện ngay | 219 |
| AC-167 | Yêu cầu của Booking: `GET /api/sync/requests` không trả nó trước khi đủ độ trễ, trả sau đó; danh sách `APPLIED`/`REJECTED` không bị trễ | 219, 212 |
| AC-168 | Bấm đặt/hủy: phòng đổi trạng thái ngay, không nhãn/dòng/thông báo chờ; sau khi HotelOps báo `APPLIED` phòng không quay lại trạng thái cũ trong lúc chờ lần đẩy mới; `REJECTED` thì phòng quay lại và hiện lý do | 219, 214 |
| AC-165 | Chưa đẩy lần nào thì `503` `ROOMS_NOT_SYNCED`; quá ngưỡng thì `stale: true`, mọi phòng không còn thao tác, web hiện cảnh báo và khóa nút; đẩy lại thì hết cũ | 209 |

### Giới hạn đã biết

- Phòng và yêu cầu chỉ nằm trong bộ nhớ: khởi động lại Booking API làm mất danh sách phòng (cho tới khi HotelOps đẩy lại), yêu cầu chưa đồng bộ và lịch sử kết quả; chỉ giữ tối đa 500 yêu cầu đã có kết quả gần nhất, yêu cầu đang chờ không bao giờ bị bỏ.
- Độ trễ đồng bộ (REQ-219) là mô phỏng nằm ở Booking: HotelOps đẩy và hỏi liên tục (mặc định 1 giây một lần), Booking mới giữ lại hoặc che đi. Thay đổi của người vận hành trên chính HotelOps hiện trên Booking sau khoảng độ trễ cộng tối đa một chu kỳ đẩy; thay đổi trên Booking tới HotelOps sau cùng khoảng đó và HotelOps mất thêm thời gian xử lý.
- Booking chỉ có dữ liệu khi HotelOps đẩy: HotelOps tắt hoặc ngừng đẩy thì bảng phòng chuyển sang cũ rồi khóa (REQ-209).
- Chưa có thời hạn chờ yêu cầu: nếu HotelOps không bao giờ báo kết quả thì phòng bị khóa trên Booking cho tới khi khởi động lại. Cần Human quyết định nếu muốn tự hết hạn hoặc cho hủy yêu cầu đang chờ.
- Booking không tự đối chiếu: nếu HotelOps đã áp dụng nhưng lời báo kết quả bị mất, phòng vẫn hiện "chờ" cho tới khi HotelOps báo lại.
- Booking không kiểm tra trạng thái phòng khi nhận yêu cầu; nút trên giao diện theo REQ-205, còn HotelOps quyết định yêu cầu có hợp lệ không.
- Phần HotelOps gọi API này (`BookingSyncWorker`, `BookingSyncService` trong repo HotelOps) nằm ngoài repository này và chưa được commit ở HotelOps tại thời điểm viết. Nó dùng lại lệnh PMS `reserve` và `cancel-reservation` có sẵn, lấy mã yêu cầu làm khóa thao tác. HotelOps chỉ đẩy khi có `BookingSync:BaseUrl` và `BookingSync:ApiKey`; `START.bat` cấp cả hai cho tiến trình HotelOps nó khởi động.
- Chưa kiểm chứng đường `APPLIED` trên database thật (cần ghi vào `HotelOpsCompact`); đã kiểm chứng đẩy 96 phòng và đường `REJECTED` (`STALE_ROW_VERSION`) từ đầu đến cuối mà không ghi gì vào database.
- `scripts/set-hotelops-integration.ps1` vẫn ghi `Integration:HotelOps:*` vào User Secrets của Booking (nay vô dụng) và khóa `PmsIntegration:ApiKey` của HotelOps; chưa dọn vì ghi vào cấu hình HotelOps cần Human quyết định.

## AI Agent Recommendation (v6.0.0)

- Status: PENDING HUMAN REVIEW
- Scope: SPEC 6.0.0, phần v6.x (REQ-209 thay thế, REQ-211..219, AC-154..168)
- Recommendation: duyệt sau khi Human xác nhận nơi lưu (bộ nhớ), thời hạn chờ yêu cầu, ngưỡng "phòng cũ" 60 giây và hình dạng body `PUT /api/sync/rooms`; đồng thời cập nhật Architecture Profile và `CLAUDE.md`.
- Evidence: `dotnet test` 97 test đạt (gồm API chạy thật qua HTTP, có test chứng minh 0 kết nối ra ngoài), `vitest` 14 test đạt, `tsc -b` sạch, `start-integrated.ps1` qua kiểm tra cú pháp; phía HotelOps 53 test liên quan đạt; chạy thật Booking và HotelOps (database `HotelOpsCompact`, chỉ đọc): 96 phòng được đẩy, yêu cầu rowVersion cũ bị HotelOps từ chối `STALE_ROW_VERSION` và báo về. Chưa chạy `/sdd-lint`, `/sdd-trace`, review post-code; PLAN/TASKS chưa cập nhật; chưa thử đường `APPLIED` trên database thật.
- Risks and assumptions: dữ liệu mất khi khởi động lại; không có thời hạn chờ yêu cầu; khóa đồng bộ phải trùng giá trị ở HotelOps; hình dạng body đẩy phòng do Agent đề xuất theo trường của `/api/v2/pms/rooms`.
- Alternatives considered: file JSON (bền hơn, rủi ro ghi đồng thời) hoặc database riêng (trái quyết định 2026-12-07); không chọn khi Human chưa quyết. Giữ Booking `GET` phòng từ HotelOps bị Human loại bỏ.
- Required human decision: duyệt SPEC 6.0.0.

---

## v5.x — Room Board đọc và ghi trực tiếp HotelOps (stateless)

| Trường | Giá trị |
| :--- | :--- |
| Version | `5.3.0` |
| Status | `APPROVED & LOCKED` |
| Hiệu lực | Mục này là đặc tả hiện hành, trừ phần bị mục v6.x thay thế (REQ-206, REQ-207). Mọi nội dung từ "v4.0.0 (lịch sử)" trở xuống **bị thay thế**, trừ NFR-011 |
| Architecture Profile | `.sdd/architecture-profile.md` v2.0.0 |
| Thay đổi 5.3.0 | Thêm REQ-210 (input sai), AC-152, AC-153. Thông báo lỗi đọc body không còn lộ tên kiểu nội bộ |
| Thay đổi 5.2.1 | Chỉ chỉnh văn bản sau lint/audit/trace: tách REQ-209 khỏi REQ-204, ghi rõ truy cập, dữ liệu và thời gian chờ đang có. Không đổi hành vi |

### Quyết định của Human (nguyên văn)

- "yêu cầu của nhóm cần đơn giản hóa web giả lập Booking, bỏ hẳn trang Booking và không cần database riêng nữa, không xóa database mà chỉ hủy liên kết database thôi"
- "Không nhập khách và bỏ luôn chức năng chuyển phòng, chỉ giữ lại 4 nút Đặt phòng, check in, check out và hủy phòng"
- "bỏ luôn cả chế độ chạy độc lập"
- (v5.1.0) "Lấy toàn bộ tình trạng phòng trong HotelOps làm chủ đạo đồng bộ vào tình trạng phòng bên web giả lập Booking cho tôi. Ví dụ phòng 101 bên HotelOps là bảo trì nhưng bên Booking lại là đang bảo trì và khóa"
- (v5.2.0) "có,  sửa nhãn thứ hai trên Booking để ghi chi tiết đúng như lễ tân HotelOps thấy"
- (v5.3.0) "Bổ sung REQ và test cho VALIDATION_ERROR."

### Phạm vi

Một màn hình Room Board. HotelOps là nơi duy nhất lưu phòng và trạng thái. Simulator không lưu dữ liệu.

Đã bỏ: trang Booking và chi tiết booking, dữ liệu khách, walk-in, chuyển phòng, chế độ độc lập, database và migration, lịch sử sự kiện, cấu hình tích hợp trên giao diện, API nhận callback, theo dõi và gửi lại lệnh dở dang, đối soát booking (REQ-189 hết hiệu lực), bảng giá mô phỏng. `BookingSimulatorDB` và dữ liệu trong đó được giữ nguyên, ứng dụng không kết nối tới.

### Functional Requirements

**REQ-203** — *Event-driven*

> **WHEN** người vận hành mở hoặc làm mới Room Board, và định kỳ mỗi 5 giây, **the Booking Simulator SHALL** đọc phòng trực tiếp từ HotelOps, không giữ bản sao, và sắp xếp theo chi nhánh, tầng, mã phòng.

**REQ-204** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị tình trạng phòng theo đúng cách màn "Tình trạng phòng" của lễ tân HotelOps: cùng tên, cùng nhóm lọc và cùng cách đếm; giá trị lạ không bao giờ được coi là `READY`.

Trạng thái chính, xét theo thứ tự:

| HotelOps | `status` | Nhãn |
| :--- | :--- | :--- |
| `operationalStatus = RESERVED` | `RESERVED` | Đã đặt |
| `operationalStatus = OCCUPIED` | `OCCUPIED` | Có khách |
| `readiness = READY` | `READY` | Sẵn sàng |
| `PENDING_CLEANING`, `CLEANING_IN_PROGRESS`, `PENDING_INSPECTION`, `REWORK_REQUIRED` | `NEEDS_CLEANING` | Cần dọn dẹp |
| `BLOCKED` | `MAINTENANCE` | Bảo trì |
| Giá trị khác (gồm `INACTIVE`) | `OUT_OF_SERVICE` | Ngưng sử dụng |

- Mỗi phòng có một nhãn. Riêng phòng đã đặt hoặc có khách mà `readiness` khác `READY` có thêm nhãn thứ hai, ghi chi tiết như lễ tân HotelOps thấy. API trả nguyên mã trong `secondaryReadiness`: `PENDING_CLEANING` "Chờ dọn phòng", `CLEANING_IN_PROGRESS` "Đang dọn phòng", `PENDING_INSPECTION` "Chờ kiểm tra", `REWORK_REQUIRED` "Cần làm lại", `BLOCKED` "Bảo trì", `INACTIVE` "Ngưng sử dụng"; mã lạ hiện nguyên văn.
- Nhóm lọc: Tất cả, Sẵn sàng, Đã đặt, Có khách, Cần dọn dẹp, Bảo trì. "Cần dọn dẹp" gồm cả `OUT_OF_SERVICE`; "Bảo trì" gồm cả phòng đã đặt hoặc có khách đang bị block.
- Số đếm trên mỗi nhóm tính theo chi nhánh đang chọn, không đổi theo các bộ lọc khác.

**REQ-205** — *State-driven*

> **WHILE** phòng ở `READY` và không bị block, **the Booking Simulator SHALL** chỉ cho "Đặt phòng"; ở `RESERVED` chỉ cho "Check-in" và "Hủy phòng"; ở `OCCUPIED` chỉ cho "Check-out"; ở trạng thái khác không cho thao tác nào.

**REQ-206** — *Event-driven*

> **WHEN** người vận hành chọn một thao tác, **the Booking Simulator SHALL** chuyển sang HotelOps kèm phiên bản phòng (`rowVersion`) đang hiển thị và một khóa thao tác mới, không hỏi thông tin khách, rồi đọc lại bảng; "Check-out" và "Hủy phòng" phải được xác nhận trước khi gửi.

**REQ-207** — *Unwanted*

> **IF** HotelOps từ chối, lệnh không gửi được hoặc không rõ kết quả, **THEN the Booking Simulator SHALL** báo thất bại lần lượt bằng `HOTELOPS_REJECTED`, `HOTELOPS_UNREACHABLE` hoặc `HOTELOPS_RESULT_UNKNOWN`, không tự gửi lại, và với kết quả chưa rõ thì yêu cầu làm mới để kiểm tra.

**REQ-208** — *Ubiquitous*

> **The Booking Simulator SHALL** lấy API Key từ cấu hình phía server (User Secrets hoặc biến môi trường), chỉ gửi trong header, không đưa vào giao diện, response hay log, luôn kiểm tra chứng chỉ TLS và không đi theo chuyển hướng.

**REQ-209** — *Unwanted*

> **IF** không đọc được HotelOps hoặc chưa cấu hình địa chỉ hay khóa, **THEN the Booking Simulator SHALL** báo lỗi `HOTELOPS_UNREACHABLE` và khóa mọi thao tác trên dữ liệu cũ đang hiển thị.

**REQ-210** — *Unwanted*

> **IF** yêu cầu thao tác thiếu `action` hoặc `rowVersion`, `rowVersion` rỗng, `action` không phải một trong bốn thao tác, hoặc body không đọc được, **THEN the Booking Simulator SHALL** trả `400` `VALIDATION_ERROR` theo schema lỗi, không lộ tên kiểu nội bộ và không gọi HotelOps.

### API của Simulator

| Method | Path | Kết quả |
| :--- | :--- | :--- |
| `GET` | `/api/rooms` | `200` `{ readAt, rooms: [{ room, rowVersion, availableActions }] }` |
| `POST` | `/api/rooms/{roomId}/actions` | Body `{ action, rowVersion }` với `action` là `RESERVE`, `CHECK_IN`, `CHECK_OUT` hoặc `CANCEL`; thành công trả `204` |

Lỗi theo schema `{ error_code, message, request_id, timestamp }`: `VALIDATION_ERROR` 400, `HOTELOPS_REJECTED` 409, `HOTELOPS_UNREACHABLE` 502, `HOTELOPS_RESULT_UNKNOWN` 502, `INTERNAL_ERROR` 500.

### Acceptance Criteria

| ID | Tiêu chí | REQ |
| :--- | :--- | :--- |
| AC-142 | API và web chạy được khi không có SQL Server hay connection string cho Simulator | 203 |
| AC-143 | Giao diện chỉ có Room Board; đường dẫn khác chuyển về `/` | 203 |
| AC-144 | Không có nút, trường khách hay luồng nào ngoài bốn thao tác | 205, 206 |
| AC-145 | Mỗi trạng thái hiện đúng tập nút của REQ-205 | 204, 205 |
| AC-146 | Lệnh bị từ chối hoặc không rõ kết quả hiện lỗi, không báo thành công, không gửi lần hai | 207 |
| AC-147 | Mất kết nối HotelOps thì các nút bị khóa | 209 |
| AC-148 | API Key không xuất hiện trong response hay bundle web | 208 |
| AC-149 | Phòng đang bảo trì chỉ hiện một nhãn "Bảo trì", không kèm nhãn "Khóa" | 204 |
| AC-150 | Chọn một chi nhánh thì số đếm sáu nhóm bằng số trên HotelOps của chi nhánh đó | 204 |
| AC-151 | Phòng đã đặt hoặc có khách đang được dọn có thêm nhãn "Đang dọn phòng", không gộp thành "Cần dọn dẹp" | 204 |
| AC-152 | `action` là `MOVE` hoặc số, thiếu trường, `rowVersion` rỗng, JSON dở hoặc body trống đều nhận `400` `VALIDATION_ERROR`; HotelOps không nhận kết nối nào | 210 |
| AC-153 | Chứng chỉ không tin cậy thì khóa không được gửi đi; phản hồi chuyển hướng không được đi theo | 208 |

### Truy cập, dữ liệu và độ tin cậy

Mô tả hành vi đang có, không thêm yêu cầu mới.

- **Danh tính:** Simulator không có đăng nhập, vai trò hay phiên. API của Simulator không xác thực người gọi, nên ai gọi được tới nó đều chạy được bốn thao tác bằng khóa hệ thống. Script khởi động chỉ mở API và web trên loopback; không triển khai ra mạng khi chưa có Human Decision về xác thực.
- **Phân quyền:** HotelOps xác thực khóa hệ thống và quyết định lệnh có hợp lệ không; quyền theo nhân viên, vai trò lễ tân và ca làm việc không áp dụng cho khóa này, và khóa thao tác được mọi chi nhánh đang hoạt động. Khóa sai hoặc thiếu thì lệnh không được thực hiện (`HOTELOPS_UNREACHABLE`).
- **Dữ liệu:** Simulator không lưu và không xóa dữ liệu. HotelOps giữ trạng thái phòng và ghi mỗi thao tác từ Simulator vào nhật ký của HotelOps với nguồn "Booking Simulator (PMS)". Đặt phòng hoàn tác được bằng "Hủy phòng"; Check-in và Check-out không có thao tác hoàn tác trên Simulator.
- **Độ tin cậy:** mỗi lần gọi HotelOps chờ tối đa 10 giây; lệnh không được tự gửi lại (REQ-207).

### Giới hạn đã biết

- Simulator không còn chống tác động nhầm khách theo booking; việc chặn thao tác trên dữ liệu cũ dựa vào kiểm tra `rowVersion` của HotelOps.
- Web HotelOps ở chế độ `VITE_PMS_INTEGRATED=true` vẫn ẩn nút chuyển phòng và ghi rằng thao tác này làm trên Booking Simulator. Từ v5.0.0 không web nào chuyển phòng được; sửa HotelOps nằm ngoài phạm vi và cần Human quyết định.

## AI Agent Recommendation (v5.3.0)

- Status: PENDING HUMAN REVIEW
- Scope: SPEC 5.3.0, phần v5.x (REQ-203..210, AC-142..153)
- Recommendation: duyệt và khóa.
- Evidence: `.sdd/reviews/lint-audit-trace-booking-simulator-261208.md`
- Risks and assumptions: API Simulator không xác thực người gọi; chỉ dùng trên loopback.
- Alternatives considered: để `VALIDATION_ERROR` chỉ ở bảng API; không chọn vì Human yêu cầu có REQ và test.
- Required human decision: duyệt SPEC 5.3.0.

## Human Final Review (v5.3.0)

- Status: APPROVED
- Decision: "Tôi là tranc (Project Owner), chính thức đồng ý duyệt các tài liệu và thay đổi code đã báo cáo, đồng thời cho phép commit và push cả hai repository."
- Reviewer: tranc (Project Owner)
- Reviewed at: 2026-12-08T00:49:16+07:00
- Follow-up: `/git-validate --scope=commit --feature=booking-simulator`

---

## v4.0.0 (lịch sử)

| Trường | Giá trị |
| :--- | :--- |
| Feature slug | `booking-simulator` |
| Artifact | `SPEC.md` |
| Version | `4.0.0` |
| Status | `APPROVED & LOCKED` |
| Ngôn ngữ artifact | Tiếng Việt; mã trạng thái, mã lỗi, tên field và định danh kỹ thuật giữ tiếng Anh |
| Context nguồn | `.sdd/features/booking-simulator/CONTEXT.md` — `Status: APPROVED`, reviewer `tranc (Project Owner)`, 2026-12-05 |
| Methodology Profile | `DETAILED`; risk posture `elevated`; decision owner: Human project owner (`solo`). Kế thừa từ Context, không đổi level |
| High-risk review route | Adversarial pre-mortem + domain walkthrough bắt buộc; Human Final Review của Project Owner trước khi lock |
| Architecture Profile | `.sdd/architecture-profile.md` v1.1.0 — binding chọn theo Human Decision 2026-12-05: ASP.NET Core Web API + C#, React + TypeScript, Microsoft SQL Server, REST hai chiều |
| Verification command | Chín exact command trong `.sdd/architecture-profile.md` (restore/build/test backend; install/typecheck/lint/test/build/test:e2e frontend) |

> **Phạm vi artifact này.** Spec mô tả behavior, data contract, error và NFR. Spec không chứa schema vật lý, migration, package, decorator hay CLI command chưa được approve trong Architecture Profile.

---

## 0. Clarification-First Record

Mỗi điểm chưa chắc chắn từ `CONTEXT.md` được liệt kê kèm disposition. Không có mục nào còn ở trạng thái "chưa disposition".

| ID | Loại | Điểm chưa chắc | Disposition | Ảnh hưởng |
| :--- | :--- | :--- | :--- | :--- |
| C-01 | Business logic | Xung đột C-01 giữa Report 1/2 và Report 3/4 về phạm vi sự kiện | **Resolved bởi Human Decision Q-05**: ưu tiên Report 3 và Report 4 cho nghiệp vụ đã đặc tả; Report 1/2 giữ vai trò mục tiêu và phạm vi ban đầu; giữ Reservation, Check-in, Check-out, Room Move, Cancellation | Xác định FR-02..FR-07 |
| C-02 | Business logic | Cơ chế tích hợp với HotelOps chưa tồn tại | **Resolved bởi Human Decision Q-01**: website độc lập, database riêng, REST hai chiều bắt buộc cho MVP, không ghi trực tiếp DB của nhau, không cơ chế đồng bộ phức tạp, đặc tả Integration Contract tối thiểu như yêu cầu mới | Xác định §10 Integration Contract (PROPOSED) |
| C-03 | Business logic | Bảy sự kiện UNKNOWN trong `CONTEXT.md` §9: Walk-in, Stay-over, Extend Stay, No-show, Do Not Disturb, Guest Cleaning Request, Early Check-out | **Resolved**: Walk-in và Early Check-out được đưa vào MVP theo yêu cầu Human (FR-04, FR-05); năm sự kiện còn lại vào Out of Scope; Extend Stay deferred riêng | Giới hạn FR và §8 |
| C-04 | Business logic | HotelOps không có bảng booking, guest hay stay; không thể nhận guest name, guest count, ngày đến/đi | **Resolved**: Simulator sở hữu dữ liệu guest của chính nó; dữ liệu đó không nằm trong payload gửi HotelOps | §5, §10 |
| C-05 | Business logic | Chưa xác định ai tăng `turnover_no` | **Approved assumption AS-01**: mỗi hệ thống giữ bộ đếm riêng; Simulator tăng khi Check-out và khi Room Move rời phòng đang có khách; giá trị nhận từ HotelOps không làm giảm bộ đếm cục bộ | REQ-026, REQ-036, REQ-057 |
| C-06 | Business logic | Reservation cho tương lai có thể làm sai trạng thái phòng hiện tại | **Approved assumption AS-02** (làm rõ tại v1.0.3 theo Human Decision HD-01): so sánh theo ngày nghiệp vụ `Asia/Ho_Chi_Minh`; reservation có ngày nhận sau ngày nghiệp vụ hiện tại giữ nguyên trạng thái phòng; reservation nhận hôm nay chỉ giữ phòng ở `RESERVED` khi phòng đủ điều kiện | REQ-013, REQ-086, REQ-087 |
| C-07 | Business logic | Room Move cho booking chưa nhận phòng (Reserved → Ready, có trong `CONTEXT.md` A7) | **Deferred**: FR-06 chỉ áp dụng cho khách đang lưu trú; nhánh Reserved → Ready không thuộc MVP | §8 |
| C-08 | Constraint kỹ thuật | Chưa có endpoint hay schema trao đổi dữ liệu | **Resolved**: toàn bộ §10 là `PROPOSED`, không phải API đã tồn tại; cần Human và phía HotelOps chấp thuận trước khi tích hợp thật | §10, blocker B-03 |
| C-09 | Constraint kỹ thuật | NFR chưa có ngưỡng đo | **Resolved tại Spec**: ngưỡng cụ thể ghi trong §4, đánh dấu là ngưỡng đề xuất để Human xác nhận khi lock | §4 |
| C-10 | Constraint kỹ thuật | Chưa có cơ chế xác thực cho người dùng Simulator | **Approved assumption AS-03**: MVP chạy cục bộ, một vai trò vận hành, không có đăng nhập và không phân quyền; API nhận trạng thái từ HotelOps dùng API key lấy từ cấu hình | §2, REQ-054, REQ-063 |
| C-11 | Edge case | Trạng thái `READY` là giá trị readiness suy ra trong HotelOps, không phải giá trị occupancy lưu trữ | **Resolved**: Simulator lưu `READY` như trạng thái phòng của chính nó, ghi rõ nguồn gốc và không tuyên bố đây là giá trị `rooms.operational_status` của HotelOps | §5.1 |
| C-12 | Edge case | Phòng bị block và phòng có room issue chưa mở | **Resolved**: Simulator theo dõi cờ `isBlocked`; điều kiện room issue được HotelOps gửi kèm trong payload trạng thái, Simulator không tự quản lý room issue | REQ-017, REQ-059 |
| C-13 | Edge case | Ngôn ngữ giao diện và múi giờ | **Approved assumption AS-04**: giao diện tiếng Việt, mã nghiệp vụ tiếng Anh; mọi mốc thời gian lưu theo UTC và hiển thị theo `Asia/Ho_Chi_Minh` | NFR-011 |
| C-14 | Edge case | Đường dẫn API tích hợp thực tế chưa tồn tại | **Approved assumption AS-05**: đường dẫn trong §10 là đề xuất; khi triển khai thật phải khớp hợp đồng do phía HotelOps phê duyệt | §10 |

**Bổ sung v1.0.3 — Clarification-First cho thay đổi reservation/check-in và rủi ro sau triển khai.** HD-01 là Human Decision do `tranc (Project Owner)` cung cấp ngày 2026-12-06 trong brief post-implementation review (§4). AS-06..AS-10 là đề xuất của Agent, chỉ có hiệu lực khi Human phê duyệt bản Spec này.

| ID | Loại | Điểm chưa chắc | Disposition | Ảnh hưởng |
| :--- | :--- | :--- | :--- | :--- |
| C-15 | Business logic | Reservation nhận hôm nay chuyển phòng `READY` → `RESERVED`, nhưng REQ-016 chỉ cho nhận phòng `READY`: không có đường check-in hợp lệ cho booking hôm nay | **Resolved bởi Human Decision HD-01**: cho phép nhận phòng từ `READY` hoặc từ `RESERVED` do chính booking giữ, khi đủ điều kiện ngày, phòng, block và overlap; không thêm Early Check-in | REQ-015, REQ-016, REQ-086, REQ-087, REQ-090, REQ-091 |
| C-16 | Business logic | Hủy booking chuyển phòng `RESERVED` về `READY` mà không kiểm tra booking bị hủy có thực sự đang giữ phòng | **Resolved bởi Human Decision HD-01**: chỉ giải phóng khi booking bị hủy là reservation đang giữ phòng; không bao giờ biến phòng chưa sẵn sàng hoặc bị block thành `READY`; không tăng `turnoverNo` | REQ-042, REQ-043, REQ-092 |
| C-17 | Business logic | Reservation có ngày nhận trước ngày nghiệp vụ hiện tại, và reservation trên phòng đang block hoặc `OUT_OF_SERVICE`, chưa được Spec quy định (mã nguồn hiện từ chối trường hợp block) | **Proposed assumption AS-06** — cần Human xác nhận | REQ-088, REQ-089 |
| C-18 | Edge case | Cập nhật từ HotelOps có thể ghi đè phòng `OCCUPIED` hoặc phòng `RESERVED` đang giữ cho booking | **Proposed assumption AS-07** — cần Human xác nhận | REQ-093, REQ-094 |
| C-19 | Edge case | Cập nhật cùng `turnoverNo` nhưng đến sai thứ tự (ví dụ `INSPECTION` cũ đến sau `READY`) ghi đè trạng thái mới hơn | **Proposed assumption AS-08** — cần Human xác nhận | REQ-095 |
| C-20 | Business logic | Brief §8 yêu cầu "Integrated Mode không cho phép reset", trong khi REQ-085 và AC-038 v1.0.2 mô tả reset trong Integrated Mode | **Proposed assumption AS-09** theo brief §8 — cần Human xác nhận vì đảo ngược AC-038 đã duyệt | REQ-085, REQ-097 |
| C-21 | Constraint kỹ thuật | Xung đột ghi đồng thời trên SQL Server (deadlock, serialization) đang trả `500 INTERNAL_ERROR` | **Proposed assumption AS-10** — cần Human xác nhận | NFR-017 |
| C-22 | Edge case | `isBlocked` không được đồng bộ từ payload HotelOps; `schemaVersion` không được kiểm tra | **Resolved — làm rõ intent đã duyệt**: §5.1 và C-12 đã quy định `isBlocked` phản ánh effective block của HotelOps; §10.3 cố định `schemaVersion = "1.0"` | REQ-055, REQ-096 |

**Kết luận Clarification-First:** không còn material question chưa disposition. AS-01..AS-05 đã được Human chấp nhận tại v1.0.2. AS-06..AS-10 cần Human xác nhận khi review v1.0.3.

**Bổ sung v2.0.0 — trạng thái phòng, MAINTENANCE và Room Move bốn nhánh.** Nguồn là brief "UPDATE ROOM STATUS, ROOM MOVE BUSINESS LOGIC & FINAL MINIMAL FIX" của `tranc (Project Owner)` ngày 2026-12-06. HD-02 là bốn câu trả lời Clarification-First của Human trong cùng phiên. AS-11 là đề xuất của Agent, đã được Human chấp nhận tại HD-03.1.

| ID | Loại | Điểm chưa chắc | Disposition | Ảnh hưởng |
| :--- | :--- | :--- | :--- | :--- |
| C-23 | Business logic | `AVAILABLE` có trong `rooms.operational_status` của HotelOps nhưng ở Simulator không có đường vào/ra hợp lệ (I-01, I-02) | **Resolved bởi brief**: Simulator bỏ `AVAILABLE`; đúng tám trạng thái §5.1. Inbound `AVAILABLE` tiếp tục bị từ chối `VALIDATION_ERROR`, không ánh xạ sang `READY` | §5.1, REQ-116 |
| C-24 | Business logic | Dữ liệu đang lưu `AVAILABLE` | **Resolved bởi brief**: chuyển sang `DIRTY` (GBR-039), không bao giờ tự chuyển `READY`; phòng mới mặc định `DIRTY`; migration có backup, không drop/recreate database | §5.4, REQ-116 |
| C-25 | Business logic | `MAINTENANCE` không có trong `rooms.operational_status` của HotelOps (HotelOps mô hình bảo trì bằng room issue + block) | **Resolved bởi brief**: `MAINTENANCE` là trạng thái vận hành của Simulator, độc lập với `isBlocked`; inbound nhận `MAINTENANCE` là mở rộng Integration Contract PROPOSED (H-07) | §5.1, REQ-107, REQ-114, REQ-115 |
| C-26 | Business logic | Room Move `UNUSED_CONFIRMED` đưa phòng nguồn về `READY` xung đột GBR-043/GBR-183 ở Integrated Mode | **Resolved bởi HD-02 (Q1)**: theo chế độ — `STANDALONE` → `READY`; `INTEGRATED` → `INSPECTION`, payload `sourceRoomCondition = UNUSED_CONFIRMED`, chỉ thành `READY` khi nhận inbound `READY` hợp lệ | REQ-103, REQ-104 |
| C-27 | Edge case | I-12: hủy reservation đang giữ phòng bị block làm phòng kẹt `RESERVED` với liên kết tới booking `CANCELLED` | **Resolved bởi HD-02 (Q2)**: luôn xóa liên kết giữ phòng, phòng về `READY`, giữ `isBlocked = true` nên vẫn không nhận khách; không đổi `turnoverNo` | REQ-042 |
| C-28 | Constraint kỹ thuật | Request chuyển phòng thiếu `sourceRoomCondition` | **Resolved bởi HD-02 (Q3)**: bắt buộc; thiếu hoặc sai giá trị → `400 VALIDATION_ERROR` | REQ-100 |
| C-29 | Constraint kỹ thuật | Payload `ROOM_MOVE` đổi shape | **Resolved bởi HD-02 (Q4)**: outbound `schemaVersion = "1.1"`; inbound nhận `"1.0"` và `"1.1"`, cả hai đều nhận `MAINTENANCE` | REQ-096, REQ-105, §10 |
| C-30 | Edge case | Phòng `RESERVED` hoặc `OCCUPIED` chuyển `MAINTENANCE` | **Resolved bởi brief**: `RESERVED` → nhả giữ phòng, booking vẫn `RESERVED`, không hủy booking; `OCCUPIED` được bảo vệ (mô phỏng từ chối, inbound `ROOM_STATE_CONFLICT`) | REQ-094, REQ-109, REQ-114 |
| C-31 | Edge case | Mã lỗi khi thao tác trên phòng `MAINTENANCE` | **Approved assumption AS-11 (HD-03.1)** — reservation → `ROOM_BLOCKED` (cùng nhóm `OUT_OF_SERVICE`, REQ-089); nhận phòng, walk-in, phòng đích chuyển phòng → `ROOM_NOT_READY` (cùng nhóm `OUT_OF_SERVICE`, REQ-016/REQ-033) | REQ-016, REQ-033, REQ-089 |
| C-32 | Edge case | Phòng nguồn `UNUSED_CONFIRMED` ở Standalone nhưng đang bị block | **Resolved — suy ra từ REQ-059/REQ-110**: không bao giờ `READY` khi bị block; phòng nguồn chuyển `INSPECTION` | REQ-103 |

**Human Decision HD-03** (`tranc (Project Owner)`, 2026-12-06, phản hồi review sơ bộ v2.0.0):

| # | Quyết định | Áp dụng tại |
| :--- | :--- | :--- |
| HD-03.1 | AS-11 APPROVED: dùng lại `ROOM_BLOCKED`/`ROOM_NOT_READY`, không thêm mã lỗi; `message` phải nêu rõ phòng đang bảo trì | REQ-016, REQ-022, REQ-033, REQ-089, §6.3 |
| HD-03.2 | Migration §5.4 APPROVED WITH CONDITIONS: tách seed khỏi migration dữ liệu đang dùng (không ghi đè phòng `203` đang có); kiểm thử migration và restore trên database test cô lập trước khi áp dụng lên `BookingSimulatorDB`; lưu SPEC v1.0.3 trong repository | §5.4 |
| HD-03.3 | Simulation §5.5 APPROVED WITH CONDITIONS: giữ chuyển trạng thái hiện có còn phù hợp; `MAINTENANCE` → `READY` cần xác nhận hoàn tất xử lý sự cố và readiness; không thêm luồng mới cho `OUT_OF_SERVICE` | §5.5, REQ-115 |
| HD-03.4 | I-12: nhả liên kết giữ phòng kể cả khi bị block; giữ `isBlocked`, `turnoverNo`; chỉ về `READY` khi phòng vẫn ở trạng thái giữ phòng hợp lệ; Cancellation không ghi đè `MAINTENANCE`, `DIRTY` hay trạng thái chưa sẵn sàng khác | REQ-042, REQ-092 |
| HD-03.5 | `ROOM_MOVE`: lịch sử nội bộ phản ánh đúng trạng thái thực tế; không gửi dữ liệu mô phỏng sang HotelOps thật; không gửi `READY` như trạng thái HotelOps đã xác nhận | REQ-103..REQ-105, §10.2 |

**Kết luận Clarification-First v2.0.0:** không còn material question chưa disposition. AS-11 đã được Human chấp nhận tại HD-03.1.

**Bổ sung v3.0.0 — Booking Information Enhancement (Reservation và Walk-in).** Nguồn là brief "BOOKING INFORMATION ENHANCEMENT — HOÀN THIỆN RESERVATION VÀ WALK-IN" của `tranc (Project Owner)` ngày 2026-12-06. HD-04 là các quyết định nghiệp vụ Human đã xác nhận trong brief; Agent không hỏi lại. AS-12..AS-18 là các giả định chi tiết do Agent đề xuất để lấp khoảng trống không ảnh hưởng quyết định đã chốt; chỉ có hiệu lực khi Human duyệt Spec này. Không có câu hỏi nào chặn việc viết Spec nên không mở vòng hỏi riêng.

| ID | Loại | Điểm chưa chắc | Disposition | Ảnh hưởng |
| :--- | :--- | :--- | :--- | :--- |
| C-33 | Business logic | REQ-014 và §1.3 v2.0.0 cấm giá, tiền cọc, kênh bán; brief yêu cầu tài chính mô phỏng và kênh đặt phòng | **Resolved bởi HD-04.1**: đảo ngược có chủ ý ở mức mô phỏng. Vẫn không có thanh toán, hóa đơn, hoàn tiền, thuế, voucher, CRM. Breaking change nên bump major | REQ-014, §1.3, REQ-125, REQ-127 |
| C-34 | Business logic | `BookingSource` (`RESERVATION`/`WALK_IN`) và "Nguồn đặt phòng" của brief dễ nhầm | **Resolved bởi HD-04.2**: "Nguồn đặt phòng" là thuộc tính kênh riêng (`bookingChannel`); không thay `source`. Mã OTA chỉ cho Booking.com/Agoda | REQ-119, REQ-120 |
| C-35 | Business logic | Số khách chỉ có `guestCount` | **Resolved bởi HD-04.3**: thêm `adultCount` ≥ 1 và `childCount` ≥ 0; `guestCount` luôn bằng tổng; không có chính sách giường phụ | REQ-121, REQ-122 |
| C-36 | Business logic | Giá phòng | **Resolved bởi HD-04.4**: cấu hình backend theo loại phòng (`STD` 500.000, `SUP` 750.000, `DLX` 1.000.000 VND/đêm); lưu đơn giá áp dụng vào booking; Room Move không tính lại giá; booking cũ không áp giá | REQ-125, REQ-135, REQ-136 |
| C-37 | Business logic | Giấy tờ khi nhận phòng | **Resolved bởi HD-04.5**: CCCD/hộ chiếu bắt buộc trước khi hoàn tất nhận phòng ở mọi đường nhận phòng; bổ sung ngay trong luồng, lưu cùng transaction; không đổi điều kiện readiness | REQ-130..REQ-132 |
| C-38 | Business logic | Dữ liệu cũ | **Resolved bởi HD-04.6**: không tạo dữ liệu giả; `adultCount = guestCount`, `childCount = 0`; giao diện "Chưa có thông tin" | REQ-136 |
| C-39 | Constraint kỹ thuật | Độ dài và định dạng cụ thể của từng trường | **Approved assumption AS-12 (HD-05)** — xem REQ-117, REQ-118 | REQ-117, REQ-118 |
| C-40 | Constraint kỹ thuật | Thời điểm nhận phòng thực tế | **Approved assumption AS-13 (HD-05)** — thêm `actualCheckInAt` (đã có ở §5.2 logic nhưng chưa lưu riêng; mã hiện dùng `updatedAt`); booking cũ để trống, giao diện fallback | REQ-129, §5.7 |
| C-41 | Edge case | Mã lỗi khi thiếu giấy tờ và khi loại phòng chưa có đơn giá | **Approved assumption AS-14 (HD-05)** — thêm `GUEST_ID_REQUIRED` (400) và `ROOM_RATE_NOT_CONFIGURED` (422) vào §6.2 | §6.2 |
| C-42 | Edge case | Request chỉ gửi `guestCount` như client cũ | **Approved assumption AS-15 (HD-05)** — breaking có chủ ý: `adultCount` bắt buộc; `guestCount` nếu gửi phải bằng tổng, nếu không `VALIDATION_ERROR`; frontend cập nhật cùng phiên bản | REQ-122, RR-09 |
| C-43 | Edge case | Mã OTA gửi kèm kênh không phải OTA | **Approved assumption AS-16 (HD-05)** — backend từ chối `VALIDATION_ERROR` (giao diện đã xóa mã khi đổi kênh) | REQ-120 |
| C-44 | Edge case | Walk-in có ngày trả và giờ trả | **Approved assumption AS-17 (HD-05)** — walk-in nhập ngày trả (mặc định ngày mai) và giờ trả dự kiến (mặc định 12:00); không có giờ đến dự kiến | REQ-129 |
| C-45 | Business logic | `GuestCount` trong payload gửi HotelOps | **Resolved — làm rõ**: payload §10.2 hiện không có field khách; `guestCount` chỉ lưu ở Simulator và dùng cho sức chứa. Không thêm field mới nào | REQ-137 |

**Human Decision HD-04** (`tranc (Project Owner)`, 2026-12-06, brief Booking Information Enhancement):

| # | Quyết định | Áp dụng tại |
| :--- | :--- | :--- |
| HD-04.1 | Mô phỏng tài chính mức tối thiểu; không thanh toán, hóa đơn, hoàn tiền, thuế, voucher | §1.3, REQ-014, REQ-125..REQ-128 |
| HD-04.2 | "Nguồn đặt phòng" là select sáu giá trị; mã OTA chỉ hiện cho Booking.com và Agoda | REQ-119, REQ-120 |
| HD-04.3 | `guestCount = adultCount + childCount`; không vượt sức chứa; không có giường phụ | REQ-121, REQ-122 |
| HD-04.4 | Đơn giá theo loại phòng từ cấu hình backend, lưu vào booking, không tính lại khi chuyển phòng | REQ-125, REQ-135 |
| HD-04.5 | Mọi đường nhận phòng yêu cầu giấy tờ; bổ sung trong luồng nhận phòng | REQ-130..REQ-132 |
| HD-04.6 | Booking cũ không bị gán dữ liệu giả | REQ-136 |
| HD-04.7 | Migration cộng thêm trên bảng `Bookings`, không bảng mới; dừng ở Human Migration Gate trước khi áp lên `BookingSimulatorDB`; sao lưu COPY_ONLY + CHECKSUM, `RESTORE VERIFYONLY` sau duyệt | REQ-143, §5.7 |
| HD-04.8 | Schema `1.1` và các `eventType` hiện có giữ nguyên; không gửi CCCD, điện thoại, email, tiền cọc, đơn giá, tổng tiền | REQ-137 |

**Human Decision HD-05** (`tranc (Project Owner)`, 2026-12-06T10:25+07:00): xác nhận toàn bộ AS-12..AS-18 và cho phép ghi nhận SPEC v3.0.0 `APPROVED` nếu lint đạt và không có mâu thuẫn nghiệp vụ.

**Human Decision HD-06** (`tranc (Project Owner)`, 2026-12-06, ghi chú khi duyệt PLAN v3.0.0): booking cũ thiếu số điện thoại hoặc giấy tờ phải có cách bổ sung trước khi nhận phòng; không yêu cầu nhập lại giấy tờ nếu booking đã có giấy tờ hợp lệ. Vá patch `3.0.1` cho REQ-131, REQ-132, REQ-136 và AC-084, AC-082; không thêm REQ/AC mới, không đổi hành vi nào khác.

| AS | Nội dung được xác nhận |
| :--- | :--- |
| AS-12 | Giới hạn độ dài và định dạng các trường; hỗ trợ khách quốc tế; không ép CCCD/hộ chiếu thành 12 chữ số |
| AS-13 | Thêm `actualCheckInAt`; backend tự ghi khi Check-in hoặc Walk-in thành công, cùng transaction; booking lịch sử để `null`, không tạo timestamp giả |
| AS-14 | Mã lỗi `GUEST_ID_REQUIRED` và `ROOM_RATE_NOT_CONFIGURED` |
| AS-15 | Từ chối client chỉ gửi `guestCount`; backend tính `guestCount` từ `adultCount + childCount`; contract gửi HotelOps giữ nguyên |
| AS-16 | Từ chối mã OTA khi nguồn không phải OTA; frontend xóa mã OTA khi đổi nguồn |
| AS-17 | Walk-in nhập ngày trả (mặc định ngày mai theo `Asia/Ho_Chi_Minh`), giờ trả mặc định `12:00` |
| AS-18 | Che một phần số giấy tờ ở Booking Detail; dữ liệu gốc giữ nguyên trong database; response chi tiết không chứa số đầy đủ |

**Kết luận Clarification-First v3.0.0:** không còn material question chưa disposition. AS-12..AS-18 đã được Human chấp nhận tại HD-05.

**Bổ sung v3.1.0 — Vệ sinh/bảo trì độc lập, lý do chuyển phòng, nhãn giao diện, yêu cầu hỗ trợ khách (delta additive trên v3.0.1).** Nguồn là brief và phản hồi `tranc (Project Owner)` ngày 2026-12-06. Mã `HD-v31-nn` dưới đây là quyết định Human đã xác nhận (đánh số riêng để không trùng HD-01..HD-06 cũ); Agent không hỏi lại. Không phục hồi mô hình bốn chiều của v4; lịch sử v4 đã rollback giữ nguyên trong `history/SPEC-v4.0.0.md`, `history/PLAN-v4.0.0.md`.

| ID | Quyết định Human | REQ |
| :--- | :--- | :--- |
| HD-v31-01 | Thêm một trường nullable `housekeepingStep` ∈ `DIRTY`, `CLEANING`, `INSPECTION`, `CLEAN`; giữ nguyên tám trạng thái `Room.Status`; phải kiểm tra mọi đường đổi `Room.Status` để không mất tiến độ vệ sinh hay để lại step không hợp lệ | REQ-144..REQ-150 |
| HD-v31-02 | Lý do nhanh "Khách cảm thấy phòng không sạch"; giữ ô nhập tự do; lưu vào `reason` hiện có; không bảng lý do, không đổi API/DB; tổng ≤ 500 ký tự; mặc định `sourceRoomCondition = USED`, người dùng vẫn đổi được | REQ-166, REQ-167 |
| HD-v31-03 | Nhãn: bỏ "Đón khách được"/"Chưa đón khách"; `DIRTY` → "Cần dọn dẹp"; radio `USED` trong Room Move → "Cần vệ sinh lại"; không đổi enum/payload; READY chỉ "Sẵn sàng"; bảo trì còn nghĩa vụ vệ sinh → dòng phụ; vệ sinh xong mà bảo trì chưa xong → chỉ "Đang bảo trì"; soát bỏ bộ đếm điều kiện nhận khách nếu trùng, giữ logic backend | REQ-160..REQ-164 |
| HD-v31-04 | Room Move `MAINTENANCE_REQUIRED` lưu `housekeepingStep = DIRTY`; giữ nguyên các nhánh cũ | REQ-147 |
| HD-v31-05 | `MAINTENANCE` có `housekeepingStep = NULL` xử lý bảo thủ như `DIRTY`; không giả định đã sạch | REQ-148 |
| HD-v31-06 | Thay ô tick `maintenanceResolved` trên giao diện bằng popup hai radio, không chọn sẵn; tái vệ sinh qua quy trình hiện có; không tái vệ sinh thì khôi phục đúng bước đã lưu; READY chỉ khi đủ guard hiện có; không có đường ép READY; API cũ giữ tương thích khi có thể nhưng không là đường bỏ qua nghiệp vụ | REQ-152..REQ-158, REQ-165 |
| HD-v31-07 | HotelOps là nguồn quyết định ở INTEGRATED; thao tác mô phỏng mới chỉ ở STANDALONE; không xóa `housekeepingStep` vô điều kiện khi nhận inbound; phân tích ngữ nghĩa `hasOpenIssue`/`cleaningCompleted`; không tự sửa integration contract; contract không đủ biểu diễn thì ghi `BLOCKED` | REQ-159, §5.9, §10.5, BL-01 |
| HD-v32-01 | Chi tiết booking là một trang riêng `/bookings/:bookingCode` thay cho ngăn trượt bên cạnh (`BookingDetailDrawer`); bố cục hai cột: trái là thông tin booking, phải là thao tác (Nhận phòng/Trả phòng/Chuyển phòng/Hủy) rồi Lịch sử; một cột trên màn hình hẹp. Không đổi API/DB | REQ-045, REQ-178, REQ-182 |
| HD-v32-02 | Tình trạng phòng nguồn khi Room Move chỉ còn bốn lựa chọn: "Khách chưa sử dụng phòng", "Khách đã sử dụng phòng" (phòng nguồn thành "Cần dọn dẹp"), "Khách thấy phòng không sạch" (phòng nguồn thành "Cần dọn dẹp", lưu lý do nhanh), "Phòng cần bảo trì" (phòng nguồn thành bảo trì). Thay thế giao diện của HD-v31-02 (ô tick lý do nhanh) và nhãn "Cần vệ sinh lại" của HD-v31-03; không đổi enum, payload, API hay database | REQ-161, REQ-166, REQ-167 |
| HD-v32-03 | Thanh điều hướng bên (sidebar) thu gọn/mở rộng được; trạng thái ghi nhớ trong trình duyệt; không đổi điều hướng hay màn hình | REQ-183 |
| HD-v31-08 | Yêu cầu hỗ trợ khách: chỉ tạo mới cho booking `IN_HOUSE`; bốn trạng thái `RECEIVED`, `IN_PROGRESS`, `COMPLETED`, `CANCELLED`; đồ dùng có số lượng; lưu `bookingId` và `roomId` lúc tạo; không tự hủy khi chuyển phòng/trả phòng; cho phép hoàn thành/hủy yêu cầu cũ; Reset Simulation xóa theo cơ chế hiện có; không đổi `Room.Status`; hiển thị trên giao diện chi tiết booking (nay là trang riêng theo HD-v32-01); không thêm sidebar, kho, nhân viên, phân công; chỉ cục bộ Standalone, không gửi HotelOps; tích hợp HotelOps `BLOCKED` | REQ-168..REQ-181, BL-02 |

**Assumption mới v3.1.0 (đề xuất của Agent, chỉ có hiệu lực khi Human duyệt Spec này):**

| AS | Nội dung | Nếu Human không chấp nhận |
| :--- | :--- | :--- |
| AS-19 | Số lượng yêu cầu đồ dùng là số nguyên 1..20 — **Human đã chấp nhận (REVISE 1.3)** | Đổi hằng số REQ-171 và AC-110 |
| AS-20 | Thêm mã lỗi `GUEST_REQUEST_NOT_FOUND` (404) và `GUEST_REQUEST_STATE_INVALID` (409) — **Human đã chấp nhận** | Dùng `VALIDATION_ERROR`/`BOOKING_STATUS_INVALID` |
| AS-21 | **Human đã chấp nhận.** Bảy loại yêu cầu: `ADD_TOWEL`, `ADD_DRINK`, `ADD_PILLOW_BLANKET`, `ADD_PERSONAL_ITEM`, `ROOM_CLEANING`, `EQUIPMENT_ISSUE`, `OTHER`; có số lượng với bốn loại đầu; ghi chú bắt buộc với `ADD_PERSONAL_ITEM`, `EQUIPMENT_ISSUE`, `OTHER` | Đổi REQ-171 |
| AS-22 | Vòng đời yêu cầu (Human điều chỉnh): `RECEIVED`→`IN_PROGRESS`, `RECEIVED`→`COMPLETED`, `RECEIVED`→`CANCELLED`, `IN_PROGRESS`→`COMPLETED`, `IN_PROGRESS`→`CANCELLED`; `COMPLETED` và `CANCELLED` là trạng thái kết thúc; không bắt buộc qua `IN_PROGRESS` | Đổi REQ-172, REQ-173 |
| AS-23 | **Human đã chấp nhận.** Giữ `INSPECTION` theo v3, không bắt dọn lại nếu bảo trì không ảnh hưởng vệ sinh. Hoàn thành bảo trì không tái vệ sinh, bước `CLEAN`, phòng đang block → `INSPECTION` (theo tiền lệ REQ-103), không `READY` | Từ chối thao tác thay vì `INSPECTION` |
| AS-24 | **Human đã chấp nhận**, với điều kiện frontend dùng đúng API mới và không làm mất thao tác mô phỏng hiện tại (REQ-165, AC-101). API mô phỏng cũ từ `MAINTENANCE` bị thu hẹp: chỉ nhận `OUT_OF_SERVICE`, hoặc `maintenanceResolved = true` kèm đích tương đương một trong hai lựa chọn popup (REQ-158). Đây là thay đổi tương thích có chủ ý để không có đường bỏ qua | Giữ API cũ rộng như v3 (trái HD-v31-06) |
| AS-25 | Lý do nhanh chỉ có một giá trị "Khách cảm thấy phòng không sạch"; chuỗi lưu = `<lý do nhanh>` hoặc `<lý do nhanh>: <ghi chú>`; với `MAINTENANCE_REQUIRED` ghi chú riêng vẫn bắt buộc (lý do nhanh không thay thế mô tả sự cố) | Đổi REQ-167 |
| AS-26 | **Human đã chấp nhận tạm thời** (chưa có contract). Ở INTEGRATED, tạo và đổi trạng thái yêu cầu hỗ trợ bị từ chối; chỉ đọc lịch sử | Cho phép ghi cục bộ ở INTEGRATED |
| AS-27 | Khi inbound `MAINTENANCE` đưa phòng vào bảo trì, `housekeepingStep` suy từ `Status` cục bộ ngay trước đó (§5.9), không suy từ `cleaningCompleted` | Cần contract bổ sung (BL-01) |
| AS-28 | Lịch sử yêu cầu xem được trên giao diện v3 hiện có theo cả booking (trong giao diện chi tiết booking, nay là trang riêng theo HD-v32-01) và theo phòng (trong panel chi tiết phòng hiện có của Room Board), không chỉ qua API; không thêm sidebar hay màn hình mới cho yêu cầu hỗ trợ | Cần quyết định vị trí hiển thị khác |

**Hạng mục BLOCKED (không coi là hoàn thành):**

- **BL-01** — Inbound contract (`§10.3`) chỉ mang một `roomStatus` kèm `cleaningCompleted`, `inspectionResult`, `blocked`, `hasOpenIssue`; không biểu diễn được "bảo trì còn mở + bước vệ sinh". Ngữ nghĩa `hasOpenIssue = true` đi kèm `roomStatus` khác `MAINTENANCE` chưa được định nghĩa ngoài REQ-059. v3.1.0 không diễn giải thêm (§5.9) và không sửa contract; muốn HotelOps biểu diễn đầy đủ phải có contract mới do Human và phía HotelOps duyệt.
- **BL-02** — Tích hợp yêu cầu hỗ trợ khách với HotelOps (outbound/inbound) chưa có contract; không gửi event nào; AC `[IN]` liên quan `BLOCKED`.

---

## 1. Context & Goal

### 1.1 Tại sao feature tồn tại

HotelOps quản lý Housekeeping dựa trên vòng đời làm sạch theo `turnover_no` nhưng **không có bảng booking, khách hay lưu trú**, và **không có endpoint cho hệ thống ngoài gọi vào** (`CONTEXT.md` §11.1). Vì vậy module Housekeeping của HotelOps không có nguồn phát sinh nhu cầu làm sạch từ hoạt động lưu trú.

Booking Simulator là một website độc lập, có database riêng, tạo ra các sự kiện đặt phòng và trả phòng đủ để HotelOps khởi động và chạy chu trình **làm sạch → nghiệm thu → sẵn sàng**. Simulator chứng minh vòng đời khép kín:

```text
Đặt phòng → Nhận phòng → Trả phòng → Phòng bẩn
    → HotelOps Housekeeping → Inspection Passed
    → HotelOps trả READY → Simulator cập nhật phòng → nhận khách tiếp theo
```

### 1.2 Goal

| # | Goal đo được |
| :--- | :--- |
| G-01 | Chạy được toàn bộ vòng đời trên cho ít nhất một phòng mà không cần HotelOps khởi động |
| G-02 | Sinh đúng dữ liệu trao đổi tối thiểu cho Check-out và Room Move — hai nguồn phát sinh nhu cầu làm sạch |
| G-03 | Nhận được trạng thái phòng từ HotelOps và chỉ cho nhận khách khi phòng ở `READY` |
| G-04 | Không tạo sự kiện trùng và không tăng `turnover_no` hai lần cho cùng một hành động |
| G-05 | Phân biệt rõ dữ liệu mô phỏng với dữ liệu tích hợp thật trong mọi màn hình và bản ghi |

### 1.3 Non-goals ở mức feature

Không phải hệ thống bán phòng. Từ v3.0.0 Simulator lưu thông tin khách, kênh đặt phòng, đơn giá mô phỏng, tổng dự kiến và tiền cọc mô phỏng trên booking (REQ-117..REQ-128) chỉ để thử luồng tích hợp; không có thanh toán, hóa đơn, hoàn tiền, thuế, voucher, doanh thu, CRM, loyalty, POS, kế toán, nhân sự, quản lý vật tư, báo cáo sâu, ứng dụng di động native hay dự báo AI. Không tự động hóa nghiệp vụ Housekeeping của HotelOps.

---

## 2. Actors & Roles

| Actor | Loại | Quyền trong Simulator | Ghi chú |
| :--- | :--- | :--- | :--- |
| `Operator` | Người dùng cục bộ | Toàn bộ thao tác nghiệp vụ: đặt phòng, nhận phòng, walk-in, trả phòng, chuyển phòng, hủy, xem dữ liệu trao đổi tích hợp, cấu hình chế độ, reset dữ liệu mô phỏng | Một vai trò duy nhất trong MVP (AS-03). Không có đăng nhập, không phân quyền nội bộ |
| `HotelOps Integration` | Hệ thống ngoài | Gọi endpoint nhận trạng thái phòng của Simulator | Xác thực bằng API key (REQ-063). Đây là caller duy nhất được phép gọi endpoint tích hợp |
| `Simulator Core` | Hệ thống | Áp dụng business rule, ghi dữ liệu, sinh sự kiện, gọi HotelOps khi ở Integrated Mode | Không có background worker; mọi xử lý diễn ra trong request hiện tại |

### 2.1 SEC-02 disposition

- **Identity**: `Operator` không có danh tính kỹ thuật trong MVP vì Simulator là công cụ cục bộ một người dùng. Đây là assumption AS-03, không phải quyết định thiết kế cuối cùng.
- **Authorization ownership**: việc phân quyền nhiều người dùng thuộc phạm vi ngoài MVP. Khi triển khai ngoài máy cục bộ, phải bổ sung xác thực trước khi mở truy cập mạng.
- **Unauthorized behavior**: endpoint tích hợp từ chối request thiếu hoặc sai API key bằng `401 UNAUTHORIZED`, không tiết lộ chi tiết cấu hình.

---

## 3. Functional Requirements

Mỗi requirement dùng đúng một mẫu EARS. Mỗi happy path `WHEN` có ít nhất một `IF ... THEN` tương ứng trong cùng nhóm.

### 3.1 FR-01 — Room Master và Room Board

**REQ-001** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị danh sách phòng với mã phòng, chi nhánh, tầng, loại phòng, sức chứa, trạng thái phòng và thời điểm cập nhật trạng thái gần nhất.

**REQ-002** — *Event-driven*

> **WHEN** người vận hành nhập mã phòng vào ô tìm kiếm, **the Booking Simulator SHALL** lọc danh sách theo khớp một phần mã phòng, không phân biệt chữ hoa chữ thường.

**REQ-003** — *Event-driven*

> **WHEN** người vận hành chọn bộ lọc chi nhánh, tầng, loại phòng hoặc trạng thái, **the Booking Simulator SHALL** hiển thị tập phòng thỏa tất cả bộ lọc đang chọn.

**REQ-004** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị trên mỗi phòng booking hiện tại hoặc booking sắp tới gần nhất, ngày đến và ngày đi dự kiến, cùng nguồn của trạng thái gần nhất (`SIMULATOR` hoặc `HOTELOPS`).

**REQ-005** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ hiển thị hành động nhanh đặt phòng, nhận phòng, trả phòng, chuyển phòng và hủy khi hành động đó hợp lệ với trạng thái hiện tại của phòng và của booking.

**REQ-006** — *Unwanted*

> **IF** không có phòng nào khớp bộ lọc hoặc mã tìm kiếm, **THEN the Booking Simulator SHALL** hiển thị trạng thái rỗng kèm mô tả điều kiện đang lọc và không trả lỗi.

**REQ-007** — *Ubiquitous*

> **The Booking Simulator SHALL** phân biệt ba khái niệm độc lập trên giao diện: trạng thái booking, trạng thái vận hành của phòng và trạng thái sẵn sàng đón khách.

**REQ-098** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị trên Room Board nhãn, màu, bộ lọc và số đếm cho đúng tám trạng thái phòng của §5.1, trong đó `MAINTENANCE` có nhãn "Đang bảo trì", và hiển thị tách biệt số "phòng trống" (không ở `OCCUPIED` hoặc `RESERVED`) với số "sẵn sàng đón khách" (`READY`, không bị block, không giữ cho booking nào).

**REQ-113** — *Ubiquitous*

> **The Booking Simulator SHALL** tính ngày nghiệp vụ trên giao diện (ngày mặc định, ngày tối thiểu, điều kiện hiện nút nhận phòng) theo múi giờ `Asia/Ho_Chi_Minh`, không theo múi giờ của trình duyệt. *(I-25)*

### 3.2 FR-02 — Reservation

**REQ-008** — *Event-driven*

> **WHEN** người vận hành gửi một reservation có chi nhánh, loại phòng, mã phòng, tên khách, số điện thoại, số người lớn, số trẻ em, ngày nhận dự kiến và ngày trả dự kiến hợp lệ theo REQ-117..REQ-128, **the Booking Simulator SHALL** tạo booking ở trạng thái `RESERVED`, lưu toàn bộ thông tin đã gửi cùng đơn giá áp dụng và tổng dự kiến do backend tính, sinh mã booking duy nhất và trả về mã đó trong kết quả. *(v3.0.0)*

**REQ-009** — *Unwanted*

> **IF** ngày trả dự kiến không sau ngày nhận dự kiến, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `INVALID_DATE_RANGE` và không tạo booking.

**REQ-010** — *Unwanted*

> **IF** khoảng thời gian của reservation giao với khoảng thời gian của một booking đang `RESERVED` hoặc `IN_HOUSE` trên cùng phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_OVERLAP` và không tạo booking.

**REQ-011** — *Unwanted*

> **IF** số khách lớn hơn sức chứa của phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_COUNT_EXCEEDS_CAPACITY` và không tạo booking.

**REQ-012** — *Unwanted*

> **IF** số người lớn nhỏ hơn 1, số trẻ em nhỏ hơn 0, hoặc một trong hai không phải số nguyên, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking. *(v3.0.0 mở rộng; xem REQ-122)*

**REQ-013** — *Event-driven*

> **WHEN** reservation được tạo có ngày nhận dự kiến sau ngày nghiệp vụ hiện tại theo múi giờ `Asia/Ho_Chi_Minh`, **the Booking Simulator SHALL** giữ nguyên trạng thái phòng và liên kết giữ phòng hiện tại, và chỉ đánh dấu booking là sắp tới.

**REQ-014** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu trên booking đơn giá mô phỏng, tổng dự kiến, tiền cọc mô phỏng và kênh đặt phòng theo REQ-119, REQ-125..REQ-128, và không lưu hình thức thanh toán, giao dịch thanh toán, hóa đơn, thuế hoặc hoàn tiền. *(v3.0.0 đảo ngược REQ-014 của v2.0.0 theo HD-04.1)*

**REQ-086** — *Event-driven*

> **WHEN** reservation được tạo có ngày nhận dự kiến bằng ngày nghiệp vụ hiện tại và phòng đang `READY`, không bị block và không giữ cho booking nào khác, **the Booking Simulator SHALL** chuyển phòng sang `RESERVED` và ghi booking đó là reservation đang giữ phòng.

**REQ-087** — *Unwanted*

> **IF** reservation có ngày nhận dự kiến bằng ngày nghiệp vụ hiện tại nhưng phòng không ở `READY` hoặc đang giữ cho booking khác, **THEN the Booking Simulator SHALL** vẫn tạo booking `RESERVED` khi các điều kiện REQ-009..REQ-012 và REQ-088..REQ-089 đạt, giữ nguyên trạng thái phòng và không ghi booking đó là reservation đang giữ phòng.

**REQ-088** — *Unwanted*

> **IF** ngày nhận dự kiến trước ngày nghiệp vụ hiện tại, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `INVALID_DATE_RANGE` và không tạo booking. *(AS-06)*

**REQ-089** — *Unwanted*

> **IF** phòng đang bị block hoặc ở trạng thái `OUT_OF_SERVICE` hoặc `MAINTENANCE` tại thời điểm tạo reservation, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_BLOCKED` và không tạo booking. *(AS-06; v2.0.0 thêm `MAINTENANCE` theo AS-11)*

**REQ-099** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ đưa vào danh sách chọn phòng của form reservation các phòng không bị block và đang ở `READY`, `RESERVED`, `OCCUPIED`, `DIRTY`, `CLEANING` hoặc `INSPECTION`, thuộc chi nhánh và loại phòng đã chọn, đủ sức chứa và không giao khoảng lưu trú đã chọn theo REQ-133; các phòng này vẫn phải qua REQ-009..REQ-012, REQ-088 và REQ-089 khi gửi. *(I-24; v3.0.0)*

### 3.3 FR-03 — Check-in

**REQ-015** — *Event-driven*

> **WHEN** người vận hành nhận phòng cho một booking `RESERVED` trên chính phòng của booking đó và mọi điều kiện REQ-016, REQ-017, REQ-090, REQ-091, REQ-131, REQ-132 đều đạt, **the Booking Simulator SHALL** chuyển booking sang `IN_HOUSE`, chuyển trạng thái phòng sang `OCCUPIED`, ghi booking đó là booking đang ở phòng và ghi thời điểm nhận phòng thực tế (`actualCheckInAt`).

**REQ-016** — *Unwanted*

> **IF** tại thời điểm nhận phòng, phòng không ở `READY` và cũng không ở `RESERVED` do chính booking đó giữ — gồm `DIRTY`, `CLEANING`, `INSPECTION`, `MAINTENANCE`, `OUT_OF_SERVICE`, `OCCUPIED` hoặc `RESERVED` đang giữ cho booking khác — **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_NOT_READY` và giữ nguyên booking cùng trạng thái phòng.

**REQ-017** — *Unwanted*

> **IF** phòng đang bị block, **THEN the Booking Simulator SHALL** từ chối nhận phòng với mã lỗi `ROOM_BLOCKED` và giữ nguyên trạng thái phòng.

**REQ-018** — *Unwanted*

> **IF** booking không ở trạng thái `RESERVED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_STATUS_INVALID` và không thay đổi dữ liệu.

**REQ-019** — *Event-driven*

> **WHEN** nhận phòng thành công, **the Booking Simulator SHALL** tạo đúng một bản ghi trao đổi theo hướng gửi đi cho sự kiện `CHECK_IN`.

**REQ-020** — *Unwanted*

> **IF** yêu cầu nhận phòng được gửi lặp lại cho booking đã ở trạng thái `IN_HOUSE`, **THEN the Booking Simulator SHALL** trả kết quả idempotent, không tạo sự kiện mới và không đổi thời điểm nhận phòng thực tế.

**REQ-090** — *Unwanted*

> **IF** ngày nghiệp vụ hiện tại theo `Asia/Ho_Chi_Minh` trước ngày nhận dự kiến, hoặc không trước ngày trả dự kiến của booking, **THEN the Booking Simulator SHALL** từ chối nhận phòng với mã lỗi `CHECK_IN_DATE_INVALID` và không thay đổi dữ liệu. Simulator không cung cấp chức năng Early Check-in.

**REQ-091** — *Unwanted*

> **IF** một booking khác ở trạng thái `RESERVED` hoặc `IN_HOUSE` trên cùng phòng giao khoảng thời gian của booking đang nhận phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_OVERLAP` và không thay đổi dữ liệu.

### 3.4 FR-04 — Walk-in

**REQ-021** — *Event-driven*

> **WHEN** người vận hành gửi walk-in với chi nhánh, loại phòng, mã phòng, tên khách, số điện thoại, giấy tờ tùy thân, số người lớn, số trẻ em và ngày trả dự kiến hợp lệ theo REQ-129, **the Booking Simulator SHALL** tạo booking và thực hiện nhận phòng trong cùng một transaction. *(v3.0.0)*

**REQ-022** — *Unwanted*

> **IF** bất kỳ điều kiện nhận phòng nào không đạt — phòng không ở `READY` (kể cả `MAINTENANCE` và `RESERVED` đang giữ cho booking khác), phòng bị block, ngày trả không sau ngày nghiệp vụ hiện tại, số khách vượt sức chứa hoặc khoảng lưu trú giao với booking `RESERVED`/`IN_HOUSE` khác — **THEN the Booking Simulator SHALL** không tạo booking, không tạo sự kiện và trả mã lỗi tương ứng của điều kiện không đạt.

**REQ-023** — *Ubiquitous*

> **The Booking Simulator SHALL** ghi nguồn tạo booking là `WALK_IN` và đánh dấu trên giao diện rằng walk-in là tiện ích của Simulator, không phải business rule đã xác minh từ Report.

### 3.5 FR-05 — Check-out

**REQ-024** — *Event-driven*

> **WHEN** người vận hành trả phòng cho một booking `IN_HOUSE`, **the Booking Simulator SHALL** chuyển booking sang `CHECKED_OUT` và ghi thời điểm trả phòng thực tế.

**REQ-025** — *Event-driven*

> **WHEN** trả phòng thành công, **the Booking Simulator SHALL** chuyển trạng thái phòng sang `DIRTY`.

**REQ-026** — *Event-driven*

> **WHEN** trả phòng thành công, **the Booking Simulator SHALL** tăng `turnover_no` của phòng đúng một lần.

**REQ-027** — *Event-driven*

> **WHEN** trả phòng thành công, **the Booking Simulator SHALL** tạo đúng một bản ghi trao đổi theo hướng gửi đi cho sự kiện `CHECK_OUT`, chứa `turnoverNo` sau khi tăng.

**REQ-028** — *Unwanted*

> **IF** booking không ở trạng thái `IN_HOUSE`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_STATUS_INVALID` và không thay đổi dữ liệu.

**REQ-029** — *Unwanted*

> **IF** yêu cầu trả phòng được gửi lặp lại cho booking đã `CHECKED_OUT`, **THEN the Booking Simulator SHALL** trả kết quả idempotent, không tạo sự kiện mới và không tăng `turnover_no`.

**REQ-030** — *Ubiquitous*

> **The Booking Simulator SHALL** xử lý trả phòng sớm bằng đúng luồng trả phòng, không có nhánh nghiệp vụ riêng.

### 3.6 FR-06 — Room Move

**REQ-031** — *Event-driven*

> **WHEN** người vận hành chuyển một booking `IN_HOUSE` sang phòng đích đủ điều kiện với một `sourceRoomCondition` hợp lệ (§5.1), **the Booking Simulator SHALL** cập nhật booking sang phòng đích và giữ booking ở trạng thái `IN_HOUSE`.

**REQ-032** — *Unwanted*

> **IF** sức chứa của phòng đích nhỏ hơn số khách của booking, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_COUNT_EXCEEDS_CAPACITY` và giữ nguyên phòng hiện tại.

**REQ-033** — *Unwanted*

> **IF** phòng đích không ở trạng thái `READY` (kể cả `MAINTENANCE`, `OUT_OF_SERVICE`, `RESERVED`) hoặc đang bị block, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_NOT_READY` hoặc `ROOM_BLOCKED` và giữ nguyên phòng hiện tại.

**REQ-034** — *Unwanted*

> **IF** phòng đích có booking `RESERVED` hoặc `IN_HOUSE` giao với thời gian lưu trú của booking đang chuyển, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_OVERLAP` và giữ nguyên phòng hiện tại.

**REQ-035** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** chuyển phòng nguồn sang trạng thái tương ứng `sourceRoomCondition` theo bảng §5.1 (`INSPECTION_REQUIRED` → `INSPECTION`, `USED` → `DIRTY`, `MAINTENANCE_REQUIRED` → `MAINTENANCE`, `UNUSED_CONFIRMED` → REQ-103/REQ-104), tăng `turnover_no` của phòng nguồn đúng một lần và không tăng `turnover_no` của phòng đích.

**REQ-036** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** chuyển phòng đích sang `OCCUPIED`.

**REQ-037** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** tạo đúng một bản ghi trao đổi theo hướng gửi đi cho sự kiện `ROOM_MOVE` chứa mã phòng nguồn và mã phòng đích, để HotelOps nhận biết phòng nguồn cần được xử lý.

**REQ-038** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** ghi một bản ghi lịch sử chuyển phòng gồm phòng nguồn, phòng đích, thời điểm, số turnover của phòng nguồn, `sourceRoomCondition`, trạng thái phòng nguồn sau chuyển và mô tả lý do nếu có.

**REQ-039** — *Unwanted*

> **IF** yêu cầu chuyển phòng được gửi lặp lại với cùng booking và cùng phòng đích trong khi booking đã ở phòng đích, **THEN the Booking Simulator SHALL** trả kết quả idempotent, không tăng `turnover_no` và không tạo sự kiện mới.

**REQ-100** — *Unwanted*

> **IF** yêu cầu chuyển phòng thiếu `sourceRoomCondition` hoặc giá trị không thuộc `UNUSED_CONFIRMED`, `INSPECTION_REQUIRED`, `USED`, `MAINTENANCE_REQUIRED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và HTTP status 400, không thay đổi dữ liệu. *(HD-02 Q3)*

**REQ-101** — *Unwanted*

> **IF** `sourceRoomCondition = UNUSED_CONFIRMED` mà yêu cầu không có xác nhận tường minh `unusedConfirmed = true`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không thay đổi dữ liệu.

**REQ-102** — *Unwanted*

> **IF** `sourceRoomCondition = MAINTENANCE_REQUIRED` mà mô tả lý do rỗng sau khi bỏ khoảng trắng, hoặc mô tả lý do dài hơn 500 ký tự với bất kỳ nhánh nào, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không thay đổi dữ liệu.

**REQ-103** — *State-driven*

> **WHILE** chế độ `STANDALONE` đang được chọn, **the Booking Simulator SHALL** chuyển phòng nguồn của nhánh `UNUSED_CONFIRMED` sang `READY` khi phòng nguồn không bị block, và sang `INSPECTION` khi phòng nguồn đang bị block. *(HD-02 Q1)*

**REQ-104** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** chuyển phòng nguồn của nhánh `UNUSED_CONFIRMED` sang `INSPECTION`, không tự đặt `READY`, và chỉ đưa phòng đó về `READY` khi nhận inbound `READY` hợp lệ theo REQ-059. *(HD-02 Q1)*

**REQ-105** — *Event-driven*

> **WHEN** chuyển phòng thành công, **the Booking Simulator SHALL** ghi vào payload `ROOM_MOVE` field `sourceRoomCondition`, `roomStatus` bằng trạng thái phòng nguồn sau chuyển và `reason` bằng mô tả lý do (hoặc `null`), với `schemaVersion = "1.1"`. *(HD-02 Q4)*

**REQ-106** — *Ubiquitous*

> **The Booking Simulator SHALL** cung cấp trên form chuyển phòng bốn lựa chọn `sourceRoomCondition` với mặc định `INSPECTION_REQUIRED`, ô xác nhận bắt buộc cho `UNUSED_CONFIRMED`, ô mô tả bắt buộc cho `MAINTENANCE_REQUIRED`, phần xem trước trạng thái phòng nguồn và phòng đích sau chuyển theo chế độ hiện tại, và danh sách phòng đích chỉ gồm phòng `READY`, không bị block, đủ sức chứa, khác phòng hiện tại và không có booking `RESERVED`/`IN_HOUSE` giao thời gian đã biết. *(I-28)*

### 3.7 FR-07 — Cancellation

**REQ-040** — *Event-driven*

> **WHEN** người vận hành hủy một booking `RESERVED`, **the Booking Simulator SHALL** chuyển booking sang `CANCELLED` và ghi thời điểm hủy.

**REQ-041** — *Unwanted*

> **IF** booking không ở trạng thái `RESERVED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_STATUS_INVALID` và không thay đổi dữ liệu.

**REQ-042** — *Event-driven*

> **WHEN** booking bị hủy là reservation đang giữ phòng — phòng ở `RESERVED` và booking đang giữ phòng chính là booking bị hủy — **the Booking Simulator SHALL** xóa liên kết giữ phòng, chuyển phòng từ `RESERVED` về `READY` (trạng thái hợp lệ trước khi giữ theo REQ-086), giữ nguyên cờ block và `turnoverNo`; phòng bị block vẫn không sẵn sàng đón khách và nhận phòng trả `ROOM_BLOCKED` theo REQ-017. Cancellation không bao giờ ghi đè `MAINTENANCE`, `DIRTY` hay trạng thái chưa sẵn sàng khác: phòng đã rời `RESERVED` thì liên kết giữ phòng đã bị xóa theo REQ-094/REQ-111 và REQ-092 áp dụng. *(HD-02 Q2, HD-03.4 — I-12)*

**REQ-043** — *Ubiquitous*

> **The Booking Simulator SHALL** giải phóng khoảng thời gian đã đặt khi hủy, không chuyển phòng sang `DIRTY` và không tăng `turnoverNo` cho cancellation.

**REQ-092** — *Unwanted*

> **IF** booking bị hủy không phải reservation đang giữ phòng, **THEN the Booking Simulator SHALL** giữ nguyên trạng thái phòng, cờ block và liên kết giữ phòng hiện có; phòng `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, phòng bị block hoặc phòng `RESERVED` đang giữ cho booking khác không được chuyển sang `READY`.

### 3.8 FR-08 — Booking Management

**REQ-044** — *Event-driven*

> **WHEN** người vận hành tìm kiếm hoặc lọc booking theo mã, tên khách, phòng hoặc trạng thái, **the Booking Simulator SHALL** trả danh sách booking thỏa điều kiện kèm trạng thái hiện tại.

**REQ-045** — *Event-driven*

> **WHEN** người vận hành mở chi tiết một booking, **the Booking Simulator SHALL** hiển thị dữ liệu booking trên trang chi tiết riêng (REQ-182) theo nhóm (khách, nguồn đặt phòng, phòng và lưu trú, tài chính mô phỏng, ghi chú) và lịch sử nhận phòng, trả phòng, hủy và chuyển phòng theo thứ tự thời gian; trường chưa có dữ liệu hiển thị "Chưa có thông tin". *(v3.0.0; xem REQ-138)*

**REQ-046** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ cho phép thao tác hợp lệ với trạng thái hiện tại của booking và của phòng liên quan.

**REQ-047** — *Unwanted*

> **IF** mã booking không tồn tại, **THEN the Booking Simulator SHALL** trả mã lỗi `BOOKING_NOT_FOUND` với HTTP status 404 và không hiển thị dữ liệu rỗng như thể tìm thấy.

### 3.9 FR-09 — Cung cấp dữ liệu cho HotelOps

**REQ-048** — *Event-driven*

> **WHEN** một sự kiện nghiệp vụ Reservation, Check-in, Check-out, Room Move hoặc Cancellation hoàn tất, **the Booking Simulator SHALL** tạo một bản ghi trao đổi theo hướng gửi đi với `eventId` duy nhất.

**REQ-049** — *Ubiquitous*

> **The Booking Simulator SHALL** đưa vào payload gửi đi tối thiểu các field: `eventId`, `eventType`, `occurredAt`, `branchCode`, `bookingCode`, `roomCode`, `roomStatus`, `turnoverNo` và `schemaVersion`, và không đưa thêm field nào của REQ-117..REQ-128 (xem REQ-137).

**REQ-050** — *Event-driven*

> **WHEN** sự kiện là `ROOM_MOVE`, **the Booking Simulator SHALL** đưa thêm `sourceRoomCode` và `targetRoomCode` vào payload.

**REQ-051** — *Ubiquitous*

> **The Booking Simulator SHALL** ghi rõ trên từng bản ghi trao đổi field nào là dữ liệu đã xác minh từ Report, field nào do Simulator đề xuất và field nào thuộc Integration Contract mới.

**REQ-052** — *Unwanted*

> **IF** việc gửi dữ liệu thất bại, **THEN the Booking Simulator SHALL** đánh dấu bản ghi là `FAILED`, lưu nội dung lỗi và không bao giờ đánh dấu là gửi thành công.

**REQ-053** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** gửi `assignee_user_id`, vật tư dự trữ, cleaning task, cleaning type hay bất kỳ field nào chỉ được xác định trong quá trình tạo Cleaning Task tại HotelOps.

### 3.10 FR-10 — Nhận trạng thái phòng từ HotelOps

**REQ-054** — *Ubiquitous*

> **The Booking Simulator SHALL** công bố một endpoint nhận cập nhật trạng thái phòng cho `HotelOps Integration`, yêu cầu API key hợp lệ trên mọi request.

**REQ-055** — *Event-driven*

> **WHEN** nhận được cập nhật trạng thái phòng hợp lệ, **the Booking Simulator SHALL** cập nhật trạng thái phòng tương ứng, cờ block theo giá trị `blocked` của payload, nguồn trạng thái là `HOTELOPS` và thời điểm cập nhật.

**REQ-056** — *Unwanted*

> **IF** `eventId` đã được xử lý trước đó, **THEN the Booking Simulator SHALL** trả kết quả duplicate, không thay đổi trạng thái phòng và không ghi thêm bản ghi.

**REQ-057** — *Unwanted*

> **IF** `turnoverNo` trong request nhỏ hơn `turnover_no` đang lưu của phòng, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `STALE_TURNOVER` và giữ nguyên trạng thái phòng.

**REQ-058** — *Unwanted*

> **IF** mã phòng trong request không tồn tại, **THEN the Booking Simulator SHALL** trả mã lỗi `ROOM_NOT_FOUND` với HTTP status 404 và không tạo phòng mới.

**REQ-059** — *Unwanted*

> **IF** request yêu cầu `READY` nhưng không đồng thời thỏa `cleaningCompleted = true`, `inspectionResult = PASSED`, `blocked = false` và `hasOpenIssue = false`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `READY_CONDITION_NOT_MET` và giữ nguyên trạng thái phòng.

**REQ-060** — *Event-driven*

> **WHEN** trạng thái `READY` được chấp nhận cho một phòng, **the Booking Simulator SHALL** cho phép phòng đó nhận khách mới nếu booking và thời gian thỏa điều kiện.

**REQ-061** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** tự đặt trạng thái `READY` cho phòng trong Integrated Mode chỉ vì dữ liệu Housekeeping đã hoàn tất.

**REQ-093** — *Unwanted*

> **IF** cập nhật trạng thái nhận về nhắm vào phòng đang `OCCUPIED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_STATE_CONFLICT`, giữ nguyên trạng thái phòng, booking đang ở phòng, `turnoverNo` và cờ block, và ghi bản ghi nhận về ở trạng thái `REJECTED`. *(AS-07)*

**REQ-094** — *Event-driven*

> **WHEN** cập nhật hợp lệ nhắm vào phòng `RESERVED` đang giữ cho một reservation, **the Booking Simulator SHALL** giữ nguyên `RESERVED` và liên kết giữ phòng nếu trạng thái nhận về là `READY`; với trạng thái nhận về khác `READY` hoặc `blocked = true`, **the Booking Simulator SHALL** áp dụng trạng thái và cờ block nhận về, xóa liên kết giữ phòng và giữ booking ở `RESERVED`. *(AS-07)*

**REQ-095** — *Unwanted*

> **IF** `occurredAt` của cập nhật nhận về sớm hơn `occurredAt` của cập nhật đã áp dụng gần nhất cho cùng phòng với cùng `turnoverNo`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `STALE_EVENT`, giữ nguyên trạng thái phòng và ghi bản ghi nhận về ở trạng thái `REJECTED`. *(AS-08)*

**REQ-096** — *Unwanted*

> **IF** payload nhận về có `schemaVersion` không thuộc `"1.0"` hoặc `"1.1"`, thiếu field bắt buộc, sai kiểu dữ liệu hoặc giá trị enum không thuộc danh sách §10.3 (kể cả giá trị dạng số), **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và HTTP status 400, không thay đổi dữ liệu.

**REQ-107** — *Event-driven*

> **WHEN** nhận cập nhật hợp lệ có `roomStatus = MAINTENANCE` cho phòng không ở `OCCUPIED`, **the Booking Simulator SHALL** chuyển phòng sang `MAINTENANCE`, áp dụng cờ block nhận về, không hủy booking nào và, nếu phòng đang giữ cho reservation, xóa liên kết giữ phòng theo REQ-094; `housekeepingStep` được xác định theo REQ-146 và §5.9.

### 3.11 FR-11 — Trao đổi hai chiều

**REQ-062** — *Ubiquitous*

> **The Booking Simulator SHALL** trao đổi dữ liệu với HotelOps chỉ qua REST API của HotelOps (§10.6), không dùng message broker, WebSocket hay cơ chế đồng bộ phân tán; tiến trình nền duy nhất được phép là vòng đọc trạng thái phòng theo REQ-194. *(v3.3.0)*

**REQ-063** — *Ubiquitous*

> **The Booking Simulator SHALL** đọc API Key tích hợp HotelOps, API key của endpoint inbound và địa chỉ HotelOps từ cấu hình bên ngoài mã nguồn, chỉ dùng khóa ở backend, không lưu khóa vào database, không ghi giá trị bí mật vào log, không trả giá trị bí mật trong response hay đưa xuống giao diện, và không tắt kiểm tra chứng chỉ TLS. *(v4.0.0)*

**REQ-064** — *Event-driven*

> **WHEN** gửi một sự kiện sang HotelOps, **the Booking Simulator SHALL** chỉ đánh dấu `ACKNOWLEDGED` sau khi nhận response xác nhận hợp lệ từ HotelOps.

**REQ-065** — *Ubiquitous*

> **The Booking Simulator SHALL** không gửi lại riêng lẻ bản ghi gửi đi, kể cả bản ghi tạo ở Standalone; thao tác ghi dở dang chỉ được xử lý theo REQ-190. *(v3.3.0, thay hành động gửi lại từng bản ghi)*

**REQ-066** — *Unwanted*

> **IF** payload gửi đi hoặc nhận về không vượt qua validation, **THEN the Booking Simulator SHALL** từ chối xử lý, ghi mã lỗi và không thực hiện ghi một phần.

**REQ-067** — *Ubiquitous*

> **The Booking Simulator SHALL** ánh xạ phòng và chi nhánh đồng bộ từ HotelOps bằng ID phòng và ID chi nhánh của HotelOps, không ghép phòng chỉ theo số phòng; endpoint inbound §10.3 vẫn dùng `roomCode` và `branchCode`. *(v3.3.0)*

**REQ-068** — *Ubiquitous*

> **The Booking Simulator SHALL** xử lý mỗi `eventId` đúng một lần theo cả hai hướng.

### 3.12 FR-12 — Standalone Mode và Integrated Mode

**REQ-069** — *State-driven*

> **WHILE** chế độ `STANDALONE` đang được chọn, **the Booking Simulator SHALL** vận hành toàn bộ nghiệp vụ mà không thực hiện bất kỳ lời gọi ra HotelOps nào.

**REQ-070** — *State-driven*

> **WHILE** chế độ `STANDALONE` đang được chọn, **the Booking Simulator SHALL** cho phép mô phỏng trạng thái trả về của HotelOps theo đúng các chuyển trạng thái của bảng §5.5 và đánh dấu mọi bản ghi phát sinh là `SIMULATED`.

**REQ-071** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** gọi API HotelOps tại địa chỉ đã cấu hình để thực hiện thao tác phòng (REQ-189) và đọc trạng thái phòng (REQ-194). *(v3.3.0)*

**REQ-072** — *Unwanted*

> **IF** HotelOps không phản hồi hoặc trả lỗi trong Integrated Mode, **THEN the Booking Simulator SHALL** hiển thị lỗi kết nối rõ ràng, giữ trạng thái nghiệp vụ cục bộ và không hiển thị như thể trao đổi thành công.

**REQ-073** — *Unwanted*

> **IF** một phản hồi mô phỏng được gửi trong Integrated Mode, **THEN the Booking Simulator SHALL** từ chối áp dụng phản hồi đó vào trạng thái phòng thật.

**REQ-074** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị nhãn phân biệt rõ dữ liệu `SIMULATED` và dữ liệu `HOTELOPS`, và không dùng kết quả mô phỏng làm bằng chứng tích hợp thật.

**REQ-108** — *Unwanted*

> **IF** yêu cầu mô phỏng là chuyển trạng thái không có trong bảng §5.5, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và giữ nguyên trạng thái phòng.

**REQ-109** — *Unwanted*

> **IF** yêu cầu mô phỏng nhắm vào phòng `OCCUPIED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR`, giữ nguyên trạng thái phòng, booking đang ở và `turnoverNo`.

**REQ-110** — *Unwanted*

> **IF** yêu cầu mô phỏng `READY` cho phòng đang bị block, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `READY_CONDITION_NOT_MET` và giữ nguyên trạng thái phòng.

**REQ-111** — *Event-driven*

> **WHEN** mô phỏng `MAINTENANCE` cho phòng `RESERVED` đang giữ cho reservation, **the Booking Simulator SHALL** chuyển phòng sang `MAINTENANCE`, xóa liên kết giữ phòng, giữ booking ở `RESERVED` và giữ nguyên cờ block.

### 3.13 FR-13 — Dữ liệu trao đổi tích hợp

Từ v3.5.0 (yêu cầu Human 2026-12-07) giao diện người vận hành không còn màn hình hay mục menu Integration Data. Log, lịch sử sự kiện, idempotency và đối soát giữ nguyên ở backend.

**REQ-075** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu và cung cấp qua API danh sách bản ghi trao đổi gồm phòng, loại sự kiện, `turnoverNo`, thời điểm phát sinh, hướng trao đổi, trạng thái xử lý và nội dung lỗi, và không hiển thị mục Integration Data trên giao diện người vận hành. *(v3.5.0)*

**REQ-076** — *Event-driven*

> **WHEN** API được yêu cầu một bản ghi trao đổi, **the Booking Simulator SHALL** trả JSON payload đầy đủ của bản ghi đó. *(v3.5.0)*

**REQ-077** — *Event-driven*

> **WHEN** người vận hành yêu cầu "Kiểm tra và hoàn tất" một thao tác HotelOps dở dang, **the Booking Simulator SHALL** tiếp tục đúng thao tác đó với cùng khóa thao tác và cập nhật trạng thái theo kết quả. *(v3.3.0)*

**REQ-078** — *Unwanted*

> **IF** người vận hành yêu cầu hoàn tất hoặc bỏ theo dõi một thao tác không tồn tại hoặc đã kết thúc, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `DELIVERY_STATE_INVALID` và không gửi gì. *(v3.3.0)*

**REQ-079** — *Optional*

> **WHERE** chế độ `STANDALONE` được chọn, **the Booking Simulator SHALL** cho phép mô phỏng phản hồi trạng thái phòng trong hộp cài đặt chế độ tích hợp. *(v3.5.0)*

**REQ-080** — *Ubiquitous*

> **The Booking Simulator SHALL** giới hạn phần này ở mức theo dõi dữ liệu trao đổi và không triển khai nghiệp vụ nội bộ Housekeeping của HotelOps.

### 3.14 FR-14 — Reset Simulation

**REQ-081** — *Event-driven*

> **WHEN** người vận hành xác nhận reset, **the Booking Simulator SHALL** xóa dữ liệu mô phỏng trong database của Simulator và nạp lại bộ dữ liệu mẫu.

**REQ-082** — *Ubiquitous*

> **The Booking Simulator SHALL** yêu cầu xác nhận tường minh trước khi reset và hiển thị phạm vi dữ liệu sẽ bị xóa.

**REQ-083** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ thao tác trên database `BookingSimulatorDB` và không gửi lệnh xóa, sửa hay tạo nào tới HotelOps.

**REQ-084** — *Unwanted*

> **IF** người vận hành không xác nhận reset, **THEN the Booking Simulator SHALL** hủy thao tác và giữ nguyên dữ liệu.

**REQ-085** — *Unwanted*

> **IF** một phòng có nguồn trạng thái `HOTELOPS` tại thời điểm reset, **THEN the Booking Simulator SHALL** giữ nguyên trạng thái, `turnoverNo` và cờ block của phòng đó sau reset cho tới khi HotelOps gửi cập nhật mới, chỉ gỡ liên kết booking, và không tạo trạng thái `READY` giả cho phòng.

**REQ-097** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** từ chối reset với mã lỗi `RESET_NOT_ALLOWED` và giữ nguyên dữ liệu. *(AS-09)*

**REQ-112** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** vô hiệu hóa hành động reset trên giao diện và hiển thị lý do không cho phép. *(I-26)*

### 3.14a Trạng thái MAINTENANCE và phòng mới

**REQ-114** — *Ubiquitous*

> **The Booking Simulator SHALL** coi `MAINTENANCE` là trạng thái vận hành độc lập với cờ `isBlocked`: vào hoặc ra `MAINTENANCE` không đổi `isBlocked`, không hủy booking và không chuyển phòng `OCCUPIED` sang `MAINTENANCE`.

**REQ-115** — *Ubiquitous*

> **The Booking Simulator SHALL** chỉ cho phòng `MAINTENANCE` rời `MAINTENANCE` bằng một trong ba cách: hoàn thành bảo trì theo REQ-152..REQ-155 (kết quả `DIRTY`, `CLEANING`, `INSPECTION`, `INSPECTION` do block hoặc `READY`); `OUT_OF_SERVICE`; hoặc cập nhật nhận về từ HotelOps theo §5.9. `READY` chỉ đạt được khi `housekeepingStep = CLEAN`, thỏa REQ-154 và chọn "không cần vệ sinh lại", hoặc inbound theo REQ-059; nếu không trả `READY_CONDITION_NOT_MET` và giữ nguyên trạng thái. Việc mô phỏng bước vệ sinh khi còn bảo trì theo REQ-149 không rời `MAINTENANCE`. *(HD-03.3, sửa bởi HD-v31-06)*

**REQ-116** — *Ubiquitous*

> **The Booking Simulator SHALL** khởi tạo phòng mới và phòng mẫu với trạng thái mặc định `DIRTY` (trừ phòng mẫu được chủ ý đặt trạng thái khác trong §5.4), không dùng giá trị `AVAILABLE` và chuyển mọi dữ liệu `AVAILABLE` đang lưu sang `DIRTY`, không sang `READY`. *(GBR-039)*

### 3.14b FR-15 — Booking Information (v3.0.0)

**REQ-117** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu trên mỗi booking mới: tên khách (bắt buộc, sau trim 1..120 ký tự (khớp cột `GuestName` hiện có)); số điện thoại (bắt buộc, lưu dạng chuỗi giữ nguyên số 0 đầu, cho phép tiền tố quốc gia `+`, khoảng trắng, dấu `-`, `.`, `(`, `)`, tối đa 20 ký tự và 7..15 chữ số, không giới hạn số Việt Nam); email (tùy chọn, tối đa 254 ký tự, đúng định dạng email); số CCCD hoặc hộ chiếu (tùy chọn khi đặt phòng, lưu dạng chuỗi, 6..30 ký tự chữ và số, không ép 12 chữ số); ghi chú (tối đa 500 ký tự). *(AS-12)*

**REQ-118** — *Unwanted*

> **IF** một trường của REQ-117 không hợp lệ sau khi cắt khoảng trắng đầu cuối, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` nêu đúng tên trường, không tạo booking và không ghi giá trị trường vào thông báo lỗi ngoài tên trường và quy tắc vi phạm.

**REQ-119** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu "Nguồn đặt phòng" của reservation ở thuộc tính `bookingChannel` riêng biệt với `source` (`RESERVATION`/`WALK_IN`), nhận đúng một trong `WALK_UP_HOTLINE` (Khách lẻ/Hotline, mặc định), `BOOKING_COM`, `AGODA`, `COMPANY`, `ZALO_FACEBOOK`, `OTHER`; booking tạo bằng walk-in luôn có `bookingChannel = DIRECT_WALK_IN` (Khách đến trực tiếp) và không nhận giá trị khác. *(HD-04.2)*

**REQ-120** — *Unwanted*

> **IF** reservation gửi mã OTA khi `bookingChannel` không phải `BOOKING_COM` hoặc `AGODA`, hoặc mã OTA dài hơn 50 ký tự, hoặc walk-in gửi mã OTA, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking; mã OTA là tùy chọn khi kênh là `BOOKING_COM` hoặc `AGODA`. *(AS-16)*

**REQ-121** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu `adultCount` (số nguyên ≥ 1, mặc định 2 ở giao diện) và `childCount` (số nguyên ≥ 0, mặc định 0) và luôn đặt `guestCount = adultCount + childCount`; sức chứa phòng áp dụng cho `guestCount`, không có chính sách giường phụ.

**REQ-122** — *Unwanted*

> **IF** request gửi `guestCount` khác `adultCount + childCount`, hoặc `adultCount`/`childCount` ngoài miền của REQ-121, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR`; **IF** `adultCount + childCount` lớn hơn sức chứa phòng, **THEN** từ chối với `GUEST_COUNT_EXCEEDS_CAPACITY`; cả hai trường hợp không tạo booking. *(AS-15)*

**REQ-123** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu giờ đến dự kiến `expectedArrivalTime` (mặc định `14:00`, chỉ reservation) và giờ trả dự kiến `expectedDepartureTime` (mặc định `12:00`) dạng `HH:mm` 00:00..23:59 không kèm múi giờ, và tính `nights` bằng số ngày giữa ngày nhận và ngày trả (≥ 1) ở backend; `nights` không được nhận từ client.

**REQ-124** — *Unwanted*

> **IF** giờ đến hoặc giờ trả không đúng định dạng `HH:mm` hợp lệ, hoặc walk-in gửi giờ đến, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking.

**REQ-125** — *Ubiquitous*

> **The Booking Simulator SHALL** tính đơn giá mỗi đêm (`nightlyRate`) từ cấu hình backend theo mã loại phòng, mặc định `STD` 500000, `SUP` 750000, `DLX` 1000000 (VND), lưu đơn giá áp dụng và `expectedTotal = nightlyRate × nights` vào booking tại thời điểm tạo, và không nhận đơn giá hoặc tổng dự kiến từ client; mọi giá trị tiền dùng kiểu thập phân, không dùng số thực dấu phẩy động. *(HD-04.4)*

**REQ-126** — *Unwanted*

> **IF** loại phòng của phòng được chọn không có đơn giá trong cấu hình, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_RATE_NOT_CONFIGURED` và không tạo booking. *(AS-14)*

**REQ-127** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu `depositAmount` (thập phân, mặc định 0) như số tiền cọc mô phỏng, không tạo giao dịch thanh toán, không ghi nhận đã thu tiền và không tính hoàn tiền.

**REQ-128** — *Unwanted*

> **IF** `depositAmount` âm hoặc lớn hơn `expectedTotal`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo booking.

**REQ-129** — *Event-driven*

> **WHEN** walk-in hợp lệ được gửi, **the Booking Simulator SHALL** đặt ngày nhận bằng ngày nghiệp vụ hiện tại theo `Asia/Ho_Chi_Minh` (không nhận ngày nhận từ client), nhận ngày trả sau ngày nghiệp vụ hiện tại (giao diện mặc định ngày mai), nhận giờ trả dự kiến (mặc định `12:00`), không lưu giờ đến dự kiến, ghi `actualCheckInAt` bằng thời điểm UTC của server, tạo booking `IN_HOUSE` có `bookingChannel = DIRECT_WALK_IN`, và chỉ chấp nhận phòng `READY`, không bị block, không giữ cho booking khác, đủ sức chứa và không giao booking khác, trong cùng một transaction. *(AS-13, AS-17)*

**REQ-130** — *Unwanted*

> **IF** walk-in thiếu số CCCD/hộ chiếu, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_ID_REQUIRED`, không tạo booking và không tạo sự kiện; giá trị có nhưng sai định dạng trả `VALIDATION_ERROR`.

**REQ-131** — *Event-driven*

> **WHEN** người vận hành nhận phòng, ở bất kỳ đường nào (Room Board hoặc Bookings), cho booking `RESERVED` chưa có giấy tờ hoặc chưa có số điện thoại (booking tạo trước v3.0.0) và request mang các giá trị còn thiếu hợp lệ (`guestIdNumber`, `guestPhone`), **the Booking Simulator SHALL** lưu các giá trị còn thiếu và hoàn tất nhận phòng trong cùng một transaction, không yêu cầu nhập lại dữ liệu khác, không đổi điều kiện readiness hoặc điều kiện nhận phòng khác, và không lưu gì nếu nhận phòng không hoàn tất. Giá trị booking đã có không bị ghi đè bởi request nhận phòng và không phải nhập lại. *(HD-06)*

**REQ-132** — *Unwanted*

> **IF** booking `RESERVED` đạt mọi điều kiện REQ-016, REQ-017, REQ-018 và REQ-090 nhưng chưa có giấy tờ và request nhận phòng không mang giấy tờ, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_ID_REQUIRED` và không thay đổi dữ liệu; **IF** booking chưa có số điện thoại và request không mang số điện thoại hợp lệ, **THEN** từ chối với `VALIDATION_ERROR` nêu tên trường `guestPhone` và không thay đổi dữ liệu (các lỗi trạng thái booking, phòng và ngày được kiểm tra trước lỗi giấy tờ, rồi lỗi điện thoại); yêu cầu nhận phòng lặp lại cho booking đã `IN_HOUSE` vẫn idempotent theo REQ-020.

**REQ-133** — *Ubiquitous*

> **The Booking Simulator SHALL** cung cấp truy vấn lấy danh sách chi nhánh, loại phòng và phòng từ dữ liệu phòng hiện có (không hard-code), và truy vấn phòng khả dụng theo chi nhánh, loại phòng, ngày nhận, ngày trả, số khách và chế độ (reservation hoặc walk-in): tập reservation theo REQ-099, tập walk-in chỉ gồm phòng `READY` không bị block và không giữ cho booking khác, cả hai chỉ gồm phòng đủ sức chứa và không giao booking `RESERVED`/`IN_HOUSE`; kết quả kèm `nightlyRate`, `nights`, `expectedTotal` do backend tính.

**REQ-134** — *Unwanted*

> **IF** phòng gửi lên không thuộc chi nhánh đã chọn, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `ROOM_NOT_FOUND`; **IF** loại phòng của phòng khác loại phòng đã chọn, **THEN** từ chối với `VALIDATION_ERROR`; trạng thái phòng do client gửi (nếu có) không bao giờ được tin, và backend kiểm tra lại trạng thái, block, sức chứa và overlap theo từng thao tác.

**REQ-135** — *Ubiquitous*

> **The Booking Simulator SHALL** giữ nguyên thông tin khách, kênh, số người, ngày, giờ, đơn giá, tổng dự kiến và tiền cọc của booking qua Room Move, Check-out và Cancellation: Room Move không tính lại đơn giá hoặc tổng dự kiến; Cancellation không xóa dữ liệu và không hoàn cọc; Check-out không là luồng thanh toán và không thay đổi dữ liệu tài chính. Logic I-12 của REQ-042 không đổi.

**REQ-136** — *Ubiquitous*

> **The Booking Simulator SHALL** xử lý booking tạo trước v3.0.0 mà không tạo dữ liệu giả: `adultCount = guestCount`, `childCount = 0`, điện thoại, email, giấy tờ, kênh, mã OTA, giờ dự kiến, đơn giá, tổng dự kiến, tiền cọc và `actualCheckInAt` để trống (trả `null`), không áp đơn giá mẫu; Room Move, Check-out, Cancellation và nhận phòng (kèm bổ sung giấy tờ và số điện thoại còn thiếu theo REQ-131) vẫn hoạt động. *(HD-04.6)*

**REQ-137** — *Ubiquitous*

> **The Booking Simulator SHALL** giữ `schemaVersion = "1.1"` và các `eventType` hiện có, và không đưa số CCCD/hộ chiếu, điện thoại, email, tiền cọc, đơn giá, tổng dự kiến, kênh đặt phòng, mã OTA hoặc số người lớn/trẻ em vào bất kỳ payload gửi HotelOps hoặc `payloadJson` lưu trong bản ghi trao đổi. *(HD-04.8)*

**REQ-138** — *Event-driven*

> **WHEN** người vận hành mở chi tiết booking, **the Booking Simulator SHALL** hiển thị năm nhóm: khách, nguồn đặt phòng, phòng và lưu trú, tài chính mô phỏng (gắn nhãn "mô phỏng", tiền định dạng VND), ghi chú; **WHEN** người vận hành mở danh sách Bookings, **the Booking Simulator SHALL** chỉ hiển thị thông tin cốt lõi (mã, khách, phòng, ngày, trạng thái) và không hiển thị số giấy tờ đầy đủ; số giấy tờ ở chi tiết được che một phần: backend chỉ trả giá trị đã che và cờ cho biết đã có giấy tờ, không bao giờ trả số đầy đủ trong response; dữ liệu gốc giữ nguyên trong database. *(AS-18)*

**REQ-139** — *Event-driven*

> **WHEN** người vận hành mở popup Reservation, **the Booking Simulator SHALL** hiển thị năm nhóm (khách, nguồn đặt phòng, phòng và lưu trú, tài chính mô phỏng, ghi chú) với mặc định: nguồn `WALK_UP_HOTLINE`, người lớn 2, trẻ em 0, ngày nhận bằng ngày nghiệp vụ `Asia/Ho_Chi_Minh`, giờ đến `14:00`, ngày trả bằng ngày nhận + 1, giờ trả `12:00`, tiền cọc 0; mã OTA chỉ hiện (và xóa khi chuyển kênh) với `BOOKING_COM`/`AGODA`; số đêm, đơn giá và tổng dự kiến chỉ đọc và lấy từ backend; chọn phòng theo thứ tự chi nhánh → loại phòng → phòng, điền sẵn khi mở từ một phòng trên Room Board, lọc lại khi đổi ngày hoặc số khách và hiển thị thông báo rõ khi không có phòng phù hợp.

**REQ-140** — *Event-driven*

> **WHEN** người vận hành mở popup Walk-in, **the Booking Simulator SHALL** hiển thị cùng bố cục và cùng quy tắc kiểm tra dữ liệu dùng chung với Reservation, trong đó CCCD/hộ chiếu bắt buộc, nguồn cố định "Khách đến trực tiếp", không có mã OTA, không có giờ đến, ngày nhận là ngày hôm nay chỉ đọc, nút gửi "Nhận phòng ngay"; popup Reservation có nút "Đóng" và "Tạo đặt phòng".

**REQ-141** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị popup Reservation/Walk-in theo hệ thống thiết kế hiện có với tiêu đề, mô tả và nút đóng; rộng khoảng 850..950 px, hai cột trên desktop và một cột trên mobile; thân cuộn được, tiêu đề và chân luôn truy cập được, không cuộn ngang; trường bắt buộc đánh dấu `*`; lỗi hiển thị dưới từng trường; có trạng thái tải, chặn gửi trùng và giữ nguyên dữ liệu đã nhập khi backend trả lỗi.

**REQ-142** — *Ubiquitous*

> **The Booking Simulator SHALL** ghi nhãn các giá trị tài chính trên giao diện là mô phỏng và định dạng tiền theo VND không có phần thập phân.

**REQ-143** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu thông tin của FR-15 bằng cách thêm cột vào bảng booking hiện có thông qua migration cộng thêm, không thêm thực thể khách, người dùng hoặc thanh toán, và không làm mất booking, sự kiện, lịch sử chuyển phòng hoặc bản ghi nhận về hiện có. *(HD-04.7)*

### 3.14c FR-14b — Vệ sinh và bảo trì độc lập (v3.1.0)

> Delta additive: giữ nguyên tám `Room.Status`, bảng mô phỏng v3 cho `DIRTY`/`CLEANING`/`INSPECTION`/`READY`, payload và endpoint tích hợp. Không phục hồi mô hình bốn chiều của v4.

**REQ-144** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu cho mỗi phòng một trường nullable `housekeepingStep` nhận một trong `DIRTY`, `CLEANING`, `INSPECTION`, `CLEAN`, tách biệt khỏi tám giá trị Room Operational Status, không thêm giá trị nào vào tám trạng thái đó và không thêm field nào vào payload tích hợp. *(HD-v31-01)*

**REQ-145** — *Ubiquitous*

> **The Booking Simulator SHALL** bảo đảm `housekeepingStep` khác null chỉ khi `Room.Status = MAINTENANCE`; mọi đường làm `Room.Status` khác `MAINTENANCE` (check-out, reservation, hủy reservation, nhận phòng, walk-in, Room Move, mô phỏng, hoàn thành bảo trì, inbound, Reset Simulation) phải để `housekeepingStep` là null, và mọi đường vào `MAINTENANCE` phải đặt giá trị theo REQ-146, REQ-147 hoặc §5.9. *(HD-v31-01)*

**REQ-146** — *Event-driven*

> **WHEN** phòng chuyển sang `MAINTENANCE` bằng mô phỏng hoặc inbound hợp lệ từ `Room.Status` ngay trước đó là `DIRTY`, `CLEANING`, `INSPECTION`, `READY` hoặc `RESERVED`, **the Booking Simulator SHALL** lưu `housekeepingStep` lần lượt là `DIRTY`, `CLEANING`, `INSPECTION`, `CLEAN`, `CLEAN`; từ `OUT_OF_SERVICE` thì lưu null. *(HD-v31-01, AS-27)*

**REQ-147** — *Event-driven*

> **WHEN** chuyển phòng thành công với `sourceRoomCondition = MAINTENANCE_REQUIRED`, **the Booking Simulator SHALL** đặt phòng nguồn `MAINTENANCE` với `housekeepingStep = DIRTY` ở cả hai chế độ, giữ nguyên các hành vi khác của REQ-035..REQ-038 và REQ-105; ba nhánh còn lại của Room Move không đổi. *(HD-v31-04)*

**REQ-148** — *Ubiquitous*

> **The Booking Simulator SHALL** xử lý phòng `MAINTENANCE` có `housekeepingStep = null` như `DIRTY` ở mọi quyết định và hiển thị, không ghi giả định phòng đã sạch và không backfill giá trị khi migration. *(HD-v31-05)*

**REQ-149** — *State-driven*

> **WHILE** chế độ `STANDALONE` đang được chọn và phòng đang `MAINTENANCE`, **the Booking Simulator SHALL** cho phép mô phỏng bước vệ sinh theo bảng §5.5 (mục Housekeeping Step), chỉ đổi `housekeepingStep`, giữ nguyên `Room.Status = MAINTENANCE`, `isBlocked`, `turnoverNo`, `currentBookingId`, ghi nguồn `SIMULATED` và bản ghi mô phỏng theo cơ chế REQ-070; hoàn thành vệ sinh (`CLEAN`) không đổi `Room.Status` và không xóa nghĩa vụ bảo trì. *(HD-v31-01)*

**REQ-150** — *Unwanted*

> **IF** yêu cầu mô phỏng bước vệ sinh có đích ngoài bảng §5.5 (Housekeeping Step) cho bước hiện tại (null tính như `DIRTY`), **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và giữ nguyên dữ liệu. *(HD-v31-01)*

**REQ-151** — *Unwanted*

> **IF** yêu cầu mô phỏng bước vệ sinh hoặc hoàn thành bảo trì được gửi khi chế độ là `INTEGRATED`, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `DELIVERY_STATE_INVALID` và giữ nguyên dữ liệu; **IF** phòng không ở `MAINTENANCE`, **THEN** từ chối với `VALIDATION_ERROR`. *(HD-v31-07)*

**REQ-152** — *Event-driven*

> **WHEN** hoàn thành bảo trì với lựa chọn "có, cần vệ sinh lại" (`recleanRequired = true`), **the Booking Simulator SHALL** đặt `Room.Status = DIRTY`, `housekeepingStep` null, giữ nguyên `isBlocked`, `turnoverNo`, và để phòng đi qua quy trình `DIRTY` → `CLEANING` → `INSPECTION` → `READY` hiện có của §5.5 trước khi `READY`. *(HD-v31-06, trường hợp C)*

**REQ-153** — *Event-driven*

> **WHEN** hoàn thành bảo trì với lựa chọn "không, giữ nguyên tình trạng vệ sinh" (`recleanRequired = false`) và `housekeepingStep` là `DIRTY`, `CLEANING`, `INSPECTION` hoặc null, **the Booking Simulator SHALL** đặt `Room.Status` bằng đúng bước đó (null tính như `DIRTY`), `housekeepingStep` null, và không tự xác nhận phòng sạch. *(HD-v31-06, trường hợp B)*

**REQ-154** — *Event-driven*

> **WHEN** hoàn thành bảo trì với `recleanRequired = false` và `housekeepingStep = CLEAN`, **the Booking Simulator SHALL** đặt `Room.Status = READY` và `housekeepingStep` null khi đồng thời thỏa: chế độ `STANDALONE`, `isBlocked = false`, phòng không `OCCUPIED`, `currentBookingId` null, và không có booking `RESERVED`/`IN_HOUSE` đang giữ phòng; `turnoverNo` không đổi. *(HD-v31-06, trường hợp A và D)*

**REQ-155** — *Unwanted*

> **IF** hoàn thành bảo trì với `recleanRequired = false`, `housekeepingStep = CLEAN` và phòng đang bị block, **THEN the Booking Simulator SHALL** đặt `Room.Status = INSPECTION`, `housekeepingStep` null, không đặt `READY` và giữ nguyên cờ block. *(AS-23; tiền lệ REQ-103)*

**REQ-156** — *Unwanted*

> **IF** yêu cầu hoàn thành bảo trì thiếu `recleanRequired` hoặc giá trị không phải boolean, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và HTTP status 400, không đặt giá trị mặc định và giữ nguyên dữ liệu. *(HD-v31-06)*

**REQ-157** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** xóa nghĩa vụ vệ sinh còn lại (`housekeepingStep` khác `CLEAN`) khi hoàn thành bảo trì, **SHALL NOT** xóa nghĩa vụ bảo trì khi `housekeepingStep` thay đổi kể cả khi đạt `CLEAN`, và **SHALL NOT** cung cấp thao tác đưa phòng `MAINTENANCE` sang `READY` bỏ qua REQ-154. *(HD-v31-06)*

**REQ-158** — *Unwanted*

> **IF** yêu cầu mô phỏng theo cơ chế REQ-070 có `Room.Status` nguồn là `MAINTENANCE`, **THEN the Booking Simulator SHALL** chỉ chấp nhận `OUT_OF_SERVICE`, hoặc `maintenanceResolved = true` kèm đích tương đương một lựa chọn của REQ-152..REQ-155 (đích `DIRTY`; hoặc đích bằng bước đã lưu; hoặc `READY` khi `housekeepingStep = CLEAN` và thỏa REQ-154); đích `READY` không thỏa điều đó trả `READY_CONDITION_NOT_MET`, các đích còn lại trả `VALIDATION_ERROR`, và dữ liệu giữ nguyên. *(HD-v31-06, AS-24)*

**REQ-159** — *Event-driven*

> **WHEN** nhận cập nhật hợp lệ và được áp dụng từ HotelOps, **the Booking Simulator SHALL** cập nhật `housekeepingStep` theo bảng §5.9, giữ nguyên giá trị khi cập nhật là `MAINTENANCE` cho phòng đang `MAINTENANCE`, và không diễn giải `hasOpenIssue` hay `cleaningCompleted` ngoài điều kiện READY của REQ-059. *(HD-v31-07, BL-01)*

### 3.14d FR-14c — Nhãn giao diện và lý do chuyển phòng (v3.1.0)

**REQ-160** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị trạng thái `DIRTY` bằng nhãn "Cần dọn dẹp" ở mọi màn hình, và không đổi giá trị enum, tham số API hay payload tích hợp vì lý do đổi nhãn. *(HD-v31-03)*

**REQ-161** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị lựa chọn `USED` của Room Move và trạng thái `DIRTY` trong phần xem trước và lịch sử Room Move bằng nhãn "Cần dọn dẹp" cho trạng thái phòng và nhãn "Khách đã sử dụng phòng" cho lựa chọn `USED` của Room Move, giữ nguyên giá trị `USED`. *(HD-v31-03, HD-v32-02)*

**REQ-162** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị trên mỗi phòng ở Room Board đúng một badge trạng thái vận hành, không hiển thị badge "Đón khách được" hay "Chưa đón khách", chỉ hiển thị "Sẵn sàng" khi phòng đủ điều kiện `READY`, giữ badge "Khóa" khi `isBlocked = true`, và giữ nguyên `isReadyForGuest` ở API và logic backend. *(HD-v31-03)*

**REQ-163** — *Ubiquitous*

> **The Booking Simulator SHALL** bỏ khỏi giao diện bộ đếm điều kiện nhận khách khi kết quả soát xác nhận nó trùng với số đếm theo trạng thái, và giữ nguyên `readyForGuest` ở backend. *(HD-v31-03)*

**REQ-164** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị phòng `MAINTENANCE` bằng badge "Đang bảo trì"; khi `housekeepingStep` là `DIRTY`, null, `CLEANING` hoặc `INSPECTION` thì thêm một dòng phụ ghi bước vệ sinh bằng nhãn của trạng thái tương ứng; khi `CLEAN` thì chỉ hiển thị "Đang bảo trì"; không hiển thị nhãn "Đã sạch" hay "Không bảo trì". *(HD-v31-03)*

**REQ-165** — *Ubiquitous*

> **The Booking Simulator SHALL** thực hiện hoàn thành bảo trì trên giao diện bằng popup ngắn có hai lựa chọn radio "Có, cần vệ sinh lại" và "Không, giữ nguyên tình trạng vệ sinh", không chọn sẵn, nút xác nhận bị vô hiệu cho tới khi người dùng chọn, và thay ô tick `maintenanceResolved` trên giao diện. Giao diện cũng phải cung cấp thao tác mô phỏng bước vệ sinh theo REQ-149 cho phòng `MAINTENANCE` và gọi đúng API mới (không dùng API cũ để thoát `MAINTENANCE`), đồng thời giữ nguyên các thao tác mô phỏng v3 hiện có. *(HD-v31-06, REVISE 1.2, 1.8)*

**REQ-166** — *Ubiquitous*

> **The Booking Simulator SHALL** cung cấp trong form Room Move đúng bốn lựa chọn radio cho tình trạng phòng nguồn, mặc định "Khách đã sử dụng phòng": "Khách chưa sử dụng phòng" (`UNUSED_CONFIRMED`, phòng nguồn không đổi, không cần dọn), "Khách đã sử dụng phòng" (`USED`, phòng nguồn thành "Cần dọn dẹp"), "Khách thấy phòng không sạch" (`USED`, phòng nguồn thành "Cần dọn dẹp", kèm lý do nhanh) và "Phòng cần bảo trì" (`MAINTENANCE_REQUIRED`, phòng nguồn thành bảo trì); giá trị `INSPECTION_REQUIRED` không còn là lựa chọn trên giao diện nhưng API vẫn chấp nhận. *(HD-v32-02, thay thế HD-v31-02)*

**REQ-167** — *Unwanted*

> **IF** tổng độ dài chuỗi lý do vượt 500 ký tự, **THEN the Booking Simulator SHALL** chặn gửi ở giao diện với thông báo; khi chọn "Khách thấy phòng không sạch" chuỗi lưu vào `reason` hiện có theo REQ-038 và REQ-105 là `Khách thấy phòng không sạch` hoặc `Khách thấy phòng không sạch: <ghi chú>`, không đổi API, payload hay database; với "Phòng cần bảo trì" vẫn yêu cầu ghi chú riêng không rỗng theo REQ-102. *(HD-v32-02, AS-25)*

### 3.14e FR-16 — Yêu cầu hỗ trợ khách (v3.1.0)

> Chỉ cục bộ ở Standalone Mode. Không kho, nhân viên, phân công, sidebar hay event gửi HotelOps.

**REQ-168** — *Ubiquitous*

> **The Booking Simulator SHALL** lưu mỗi yêu cầu hỗ trợ khách (`GuestRequest`) với `requestId`, `bookingId`, `roomId` tại thời điểm tạo, `requestType`, `quantity` (nullable), `note` (nullable), `status` ∈ `RECEIVED`, `IN_PROGRESS`, `COMPLETED`, `CANCELLED`, `createdAt`, `updatedAt`, `closedAt` (nullable). *(HD-v31-08)*

**REQ-169** — *Event-driven*

> **WHEN** người vận hành tạo yêu cầu hỗ trợ cho booking `IN_HOUSE` ở chế độ `STANDALONE` với loại thuộc `ADD_TOWEL`, `ADD_DRINK`, `ADD_PILLOW_BLANKET`, `ADD_PERSONAL_ITEM`, `ROOM_CLEANING`, `EQUIPMENT_ISSUE`, `OTHER`, **the Booking Simulator SHALL** tạo yêu cầu ở `RECEIVED`, ghi `bookingId` và `roomId` của phòng booking đang ở. *(HD-v31-08, AS-21)*

**REQ-170** — *Unwanted*

> **IF** booking không tồn tại hoặc không ở `IN_HOUSE` khi tạo yêu cầu, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `BOOKING_NOT_FOUND` hoặc `BOOKING_STATUS_INVALID` và không tạo bản ghi. *(HD-v31-08)*

**REQ-171** — *Unwanted*

> **IF** `requestType` ngoài danh sách; hoặc loại `ADD_TOWEL`, `ADD_DRINK`, `ADD_PILLOW_BLANKET`, `ADD_PERSONAL_ITEM` thiếu `quantity` hoặc `quantity` không phải số nguyên 1..20; hoặc loại `ROOM_CLEANING`, `EQUIPMENT_ISSUE`, `OTHER` có `quantity`; hoặc loại `ADD_PERSONAL_ITEM`, `EQUIPMENT_ISSUE`, `OTHER` có `note` rỗng sau khi bỏ khoảng trắng; hoặc `note` dài hơn 500 ký tự, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `VALIDATION_ERROR` và không tạo bản ghi. *(AS-19, AS-21)*

**REQ-172** — *Event-driven*

> **WHEN** người vận hành xử lý yêu cầu ở `STANDALONE`, **the Booking Simulator SHALL** cho phép chuyển `RECEIVED` → `IN_PROGRESS`, `RECEIVED` → `COMPLETED`, `RECEIVED` → `CANCELLED`, `IN_PROGRESS` → `COMPLETED` và `IN_PROGRESS` → `CANCELLED`, không bắt buộc qua `IN_PROGRESS`, cập nhật `updatedAt` và đặt `closedAt` khi vào `COMPLETED` hoặc `CANCELLED`; việc này áp dụng cả cho yêu cầu tạo trước khi booking chuyển phòng hoặc trả phòng. *(HD-v31-08, AS-22)*

**REQ-173** — *Unwanted*

> **IF** chuyển trạng thái yêu cầu không thuộc REQ-172 (từ `COMPLETED`/`CANCELLED`, hoặc về trạng thái trước, hoặc sang chính trạng thái hiện tại), **THEN the Booking Simulator SHALL** từ chối với mã lỗi `GUEST_REQUEST_STATE_INVALID` (HTTP 409); **IF** yêu cầu không tồn tại, **THEN** trả `GUEST_REQUEST_NOT_FOUND` (HTTP 404); cả hai giữ nguyên dữ liệu. *(AS-20, AS-22)*

**REQ-174** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** thay đổi `Room.Status`, `housekeepingStep`, `isBlocked`, `turnoverNo` hay trạng thái booking khi tạo hoặc xử lý yêu cầu hỗ trợ, kể cả loại `ROOM_CLEANING` và `EQUIPMENT_ISSUE`, và **SHALL NOT** tạo `BookingEvent` hay bản ghi gửi đi nào. *(HD-v31-08)*

**REQ-175** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** tự hủy hay đổi `bookingId`/`roomId` của yêu cầu khi booking chuyển phòng hoặc trả phòng; yêu cầu chưa đóng vẫn được hoàn thành hoặc hủy sau đó. *(HD-v31-08)*

**REQ-176** — *Unwanted*

> **IF** chế độ là `INTEGRATED` khi tạo hoặc đổi trạng thái yêu cầu hỗ trợ, **THEN the Booking Simulator SHALL** từ chối với mã lỗi `DELIVERY_STATE_INVALID` và giữ nguyên dữ liệu; việc đọc lịch sử vẫn được phép. *(HD-v31-08, AS-26)*

**REQ-177** — *Ubiquitous*

> **The Booking Simulator SHALL** cung cấp truy vấn lịch sử yêu cầu theo booking và theo phòng (theo `roomId` lưu lúc tạo), sắp xếp mới nhất trước, ở cả hai chế độ, và hiển thị cả hai góc nhìn này trên giao diện. *(HD-v31-08, AS-28)*

**REQ-178** — *Ubiquitous*

> **The Booking Simulator SHALL** cung cấp form tạo, danh sách lịch sử theo booking và hành động xử lý yêu cầu hỗ trợ ngay trên trang chi tiết booking (REQ-182), và hiển thị lịch sử yêu cầu theo phòng trong panel chi tiết phòng hiện có của Room Board; chỉ cho tạo mới khi booking `IN_HOUSE` ở `STANDALONE`; không thêm sidebar hay màn hình mới riêng cho yêu cầu hỗ trợ. *(HD-v31-08, AS-28)*

**REQ-179** — *Event-driven*

> **WHEN** người vận hành xác nhận Reset Simulation theo REQ-081, **the Booking Simulator SHALL** xóa cả dữ liệu yêu cầu hỗ trợ khách và hiển thị số bản ghi này trong phạm vi dữ liệu sẽ bị xóa theo REQ-082; REQ-097 vẫn từ chối reset ở `INTEGRATED`. *(HD-v31-08)*

**REQ-180** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** gửi hoặc nhận bất kỳ event hay field mới nào cho yêu cầu hỗ trợ khách với HotelOps; tích hợp này là `BLOCKED` (BL-02) cho tới khi contract được Human xác nhận. *(HD-v31-08)*

**REQ-181** — *Ubiquitous*

> **The Booking Simulator SHALL NOT** quản lý kho, nhân viên, phân công công việc hay tạo task cho yêu cầu hỗ trợ khách. *(HD-v31-08)*

### 3.15 Tổng hợp requirement

| Nhóm | FR | REQ |
| :--- | :--- | :--- |
| Room Master / Room Board | FR-01 | REQ-001 .. REQ-007, REQ-098, REQ-113 |
| Reservation | FR-02 | REQ-008 .. REQ-014, REQ-086 .. REQ-089, REQ-099 |
| Check-in | FR-03 | REQ-015 .. REQ-020, REQ-090, REQ-091 |
| Walk-in | FR-04 | REQ-021 .. REQ-023 |
| Check-out | FR-05 | REQ-024 .. REQ-030 |
| Room Move | FR-06 | REQ-031 .. REQ-039, REQ-100 .. REQ-106 |
| Cancellation | FR-07 | REQ-040 .. REQ-043, REQ-092 |
| Booking Management | FR-08 | REQ-044 .. REQ-047 |
| Cung cấp dữ liệu | FR-09 | REQ-048 .. REQ-053 |
| Nhận trạng thái | FR-10 | REQ-054 .. REQ-061, REQ-093 .. REQ-096, REQ-107 |
| Trao đổi hai chiều | FR-11 | REQ-062 .. REQ-068 |
| Standalone / Integrated | FR-12 | REQ-069 .. REQ-074, REQ-108 .. REQ-111 |
| Dữ liệu trao đổi tích hợp | FR-13 | REQ-075 .. REQ-080 |
| Reset Simulation | FR-14 | REQ-081 .. REQ-085, REQ-097, REQ-112 |
| MAINTENANCE và phòng mới | FR-14a | REQ-114 .. REQ-116 |
| Booking Information | FR-15 | REQ-117 .. REQ-143 |
| Vệ sinh và bảo trì độc lập (v3.1.0) | FR-14b | REQ-144 .. REQ-159 |
| Nhãn giao diện và lý do chuyển phòng (v3.1.0) | FR-14c | REQ-160 .. REQ-167 |
| Yêu cầu hỗ trợ khách (v3.1.0) | FR-16 | REQ-168 .. REQ-181 |
| Trang chi tiết booking và thanh bên (v3.2.0) | FR-17 | REQ-182 .. REQ-184 |
| Tích hợp HotelOps qua API thực tế (v3.3.0) | FR-18 | REQ-185 .. REQ-202 |

### 3.14f FR-17 — Trang chi tiết booking và thanh bên (v3.2.0)

**REQ-182** — *Event-driven*

> **WHEN** người vận hành chọn một booking từ danh sách Bookings, Room Board hoặc sau khi tạo booking, **the Booking Simulator SHALL** mở trang chi tiết riêng tại `/bookings/:bookingCode` thay cho ngăn trượt bên cạnh, bố cục hai cột trên màn hình rộng: cột trái là thông tin booking theo REQ-045, cột phải là các thao tác hợp lệ theo REQ-046 (kèm form Room Move) rồi Lịch sử; trên màn hình hẹp xếp một cột theo thứ tự thông tin, thao tác, lịch sử. Tham số `?action=move` mở sẵn form Room Move; đường dẫn cũ `/bookings?booking=<mã>` chuyển hướng sang trang mới. Form tạo booking vẫn là hộp thoại. *(HD-v32-01)*

**REQ-183** — *Ubiquitous*

> **The Booking Simulator SHALL** cho phép thu gọn và mở rộng thanh điều hướng bên trên màn hình rộng; khi thu gọn chỉ còn biểu tượng, tên mục vẫn có nhãn truy cập và gợi ý khi di chuột, chỉ báo chế độ tích hợp vẫn mở được cài đặt; trạng thái được ghi nhớ trong trình duyệt và mặc định là mở rộng; trên màn hình hẹp giữ thanh điều hướng ngang như cũ. *(HD-v32-03)*

**REQ-184** — *Unwanted*

> **IF** trình duyệt không cho ghi trạng thái thu gọn, **THEN the Booking Simulator SHALL** vẫn hoạt động bình thường và chỉ không ghi nhớ trạng thái. *(HD-v32-03)*

### 3.14g FR-18 — Tích hợp HotelOps qua API thực tế (v3.3.0)

HotelOps là hệ thống chủ đạo về Master Data và vận hành phòng. Contract ở §10.6; quyết định ở `hotelops-integration-delta.md` *(HD-v33)*.

**REQ-185** — *Event-driven*

> **WHEN** đọc dữ liệu từ HotelOps thành công, **the Booking Simulator SHALL** thêm hoặc cập nhật phòng theo ID phòng HotelOps cùng chi nhánh, tầng, loại phòng, sức chứa và trạng thái; không xóa phòng, booking hay lịch sử hiện có; phòng trùng chi nhánh và số phòng với dữ liệu riêng của Simulator, hoặc có mã dài quá giới hạn, được bỏ qua kèm cảnh báo.

**REQ-186** — *Ubiquitous*

> **The Booking Simulator SHALL** ánh xạ trạng thái HotelOps như sau: `OCCUPIED`/`RESERVED` giữ nguyên; `PENDING_CLEANING`, `REWORK_REQUIRED` → `DIRTY`; `CLEANING_IN_PROGRESS` → `CLEANING`; `PENDING_INSPECTION` → `INSPECTION`; `READY` → `READY`; `BLOCKED` → `MAINTENANCE`; giá trị khác, gồm `INACTIVE` → `OUT_OF_SERVICE`; cờ block lấy từ `isBlocked` và trạng thái booking không bị đồng bộ thay đổi.

**REQ-187** — *Event-driven*

> **WHEN** một thao tác tích hợp kết thúc hoặc người vận hành bấm "Đồng bộ", **the Booking Simulator SHALL** đọc lại ngay chi nhánh và phòng bằng API Key tích hợp và cảnh báo booking `IN_HOUSE` mà HotelOps không còn coi phòng là có khách. *(v4.0.0)*

**REQ-188** — *Unwanted*

> **IF** HotelOps từ chối API Key tích hợp hoặc khóa chưa được cấu hình, **THEN the Booking Simulator SHALL** báo mất đồng bộ kèm hướng dẫn cấu hình mà không hiển thị khóa, không đổi booking và không chuyển sang cơ chế xác thực khác. *(v4.0.0, thay quy tắc đăng nhập tài khoản)*

**REQ-189** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** gửi lệnh tương ứng sang HotelOps (§10.6) trước và chỉ lưu thay đổi booking sau khi HotelOps chấp nhận; khi HotelOps từ chối hoặc không kết nối được, booking không đổi (`HOTELOPS_REJECTED`, `HOTELOPS_UNREACHABLE`) và phần đã giữ phòng được hủy giữ. Reservation không giữ phòng ngay (ngày nhận khác hôm nay, hoặc phòng chưa sẵn sàng) chỉ lưu ở Simulator. Trả phòng hoặc chuyển phòng bị từ chối (`ROOM_STATE_CONFLICT`), không gửi lệnh, khi HotelOps đã trả phòng đó sau lần booking này vào ở (`turnoverNo` đã đổi). *(v4.0.0: bỏ điều kiện ca lễ tân)*

**REQ-190** — *Unwanted*

> **IF** không xác định được HotelOps đã xử lý lệnh ghi hay chưa, **THEN the Booking Simulator SHALL** không tự gửi lại, không báo thành công, lưu thao tác dở dang với khóa thao tác cố định (`HOTELOPS_OPERATION_UNRESOLVED`), chặn thao tác khác trên cùng phòng hoặc booking, và để người vận hành chọn "Kiểm tra và hoàn tất" hoặc "Bỏ theo dõi" có xác nhận.

**REQ-191** — *Unwanted*

> **IF** HotelOps đã chấp nhận nhưng Simulator không lưu được kết quả, **THEN the Booking Simulator SHALL** giữ thao tác ở trạng thái chờ lưu cục bộ và khi hoàn tất chỉ lưu phần của Simulator, không gửi lại lệnh đã được chấp nhận.

**REQ-192** — *Unwanted*

> **IF** yêu cầu Room Move ở `INTEGRATED` có tình trạng phòng nguồn khác "Đã sử dụng", lý do dưới 10 hoặc quá 2000 ký tự, hay phòng đích khác chi nhánh, **THEN the Booking Simulator SHALL** từ chối và không âm thầm đổi lựa chọn.

**REQ-193** — *Ubiquitous*

> **The Booking Simulator SHALL** hiển thị trong hộp cài đặt trạng thái kết nối, lần đồng bộ thành công cuối, lỗi, cảnh báo, các chi nhánh đã đồng bộ và các thao tác chưa rõ kết quả; hiển thị trên Room Board cảnh báo khi mất đồng bộ; lịch sử đầy đủ gồm request, response, kết quả từng bước được lưu ở backend, không kèm thông tin cá nhân hoặc bí mật. *(v4.0.0)*

**REQ-194** — *State-driven*

> **WHILE** chế độ `INTEGRATED` đang được chọn, **the Booking Simulator SHALL** đọc trạng thái phòng theo chu kỳ cấu hình được (mặc định 5 giây, tối thiểu 2 giây), không chạy chồng lấn; mất kết nối thì báo rõ và không tự chuyển sang `STANDALONE`.

**REQ-195** — *Unwanted*

> **IF** thao tác nhắm vào phòng không thuộc chế độ hiện tại (phòng riêng của Simulator khi `INTEGRATED`, hoặc phòng đồng bộ từ HotelOps khi `STANDALONE`), **THEN the Booking Simulator SHALL** từ chối với `ROOM_STATE_CONFLICT`; mỗi chế độ chỉ liệt kê dữ liệu phòng và booking của chế độ đó.

**REQ-196** — *Event-driven*

> **WHEN** reset dữ liệu mô phỏng, **the Booking Simulator SHALL** giữ nguyên phòng đồng bộ từ HotelOps cùng booking, sự kiện và lịch sử chuyển phòng của chúng.

**REQ-197** — *Ubiquitous*

> **The Booking Simulator SHALL** lấy đơn giá loại phòng của HotelOps từ cấu hình `RoomRates` (`DEMO-STD` 500.000, `DEMO-SUITE` 1.000.000 VNĐ/đêm), ghi rõ là giá mô phỏng và không gửi giá sang HotelOps.

**REQ-198** — *Unwanted*

> **IF** database đã có schema còn migration chưa áp dụng và cấu hình `Database:AutoMigrate` không bật, **THEN the Booking Simulator SHALL** không tự đổi schema và ghi cảnh báo yêu cầu backup trước.

**REQ-199** — *Event-driven*

> **WHEN** người vận hành xác nhận đóng booking `IN_HOUSE` của phòng HotelOps ở chế độ `INTEGRATED`, **the Booking Simulator SHALL** đọc HotelOps ngay lúc đó và chỉ chuyển booking sang `CHECKED_OUT` khi HotelOps cho thấy lần ở đã kết thúc (phòng không còn `OCCUPIED`, hoặc `turnoverNo` đã đổi so với lúc booking vào ở); thao tác này không gửi lệnh sang HotelOps, không đổi trạng thái hay `turnoverNo` của phòng, gỡ liên kết phòng nếu phòng còn gắn booking đó và ghi vào lịch sử thao tác. Khi HotelOps vẫn ghi nhận khách đang ở (`ROOM_STATE_CONFLICT`), không kết nối được, hoặc còn thao tác chưa rõ kết quả, booking không đổi. *(v3.4.0)*

**REQ-200** — *Optional*

> **WHERE** địa chỉ HotelOps hợp lệ (`Integration:HotelOps:BaseUrl`) và API Key tích hợp (`Integration:HotelOps:ApiKey`) đã được cấu hình, **the Booking Simulator SHALL** lưu chế độ `INTEGRATED` và địa chỉ đó khi khởi động, kể cả khi HotelOps chưa phản hồi, và không tự chuyển về `STANDALONE` khi mất kết nối. Database kiểm thử cô lập (`BookingSimulatorDB_Test_*`) không tự đổi chế độ. Còn cấu hình thì chế độ `STANDALONE` chọn bằng tay chỉ giữ đến lần khởi động sau. *(v4.0.0)*

**REQ-201** — *State-driven*

> **WHILE** chế độ `INTEGRATED` được chọn, **the Booking Simulator SHALL** chỉ báo một thao tác là thành công khi HotelOps đã xác nhận; thao tác mới lưu cục bộ vì chưa cần đổi gì trên HotelOps phải được báo rõ là chưa gửi. *(v3.5.0)*

**REQ-202** — *Ubiquitous*

> **The Booking Simulator SHALL** kết nối HotelOps với tư cách hệ thống PMS: không có đăng nhập, tài khoản nhân viên, phân quyền hay phân ca; không phụ thuộc tài khoản, phiên đăng nhập hoặc ca làm việc của bất kỳ nhân viên HotelOps nào; không mạo danh nhân viên và không tạo tài khoản hay ca làm việc trên HotelOps. *(v4.0.0)*

---

## 4. Non-functional Requirements

Ngưỡng dưới đây là giá trị đề xuất cho môi trường phát triển cục bộ; Human xác nhận khi lock Spec.

**NFR-001** — *Khởi động độc lập*

> **The Booking Simulator SHALL** khởi động và hiển thị Room Board trong vòng 15 giây trên máy phát triển tham chiếu khi HotelOps không khả dụng.

**NFR-002** — *Hiệu năng đọc*

> **The Booking Simulator SHALL** trả Room Board với 100 phòng trong vòng 500 ms ở phân vị 95 trên máy phát triển tham chiếu.

**NFR-003** — *Hiệu năng ghi*

> **The Booking Simulator SHALL** hoàn tất một thao tác ghi nghiệp vụ trong vòng 1 giây khi không có lời gọi mạng ra ngoài.

**NFR-004** — *Validation*

> **The Booking Simulator SHALL** kiểm tra dữ liệu vào ở mọi endpoint ghi và trả lỗi validation có mã lỗi cụ thể cho từng trường không hợp lệ.

**NFR-005** — *Toàn vẹn dữ liệu*

> **The Booking Simulator SHALL** đảm bảo mỗi `eventId` là duy nhất và mỗi hành động trả phòng hoặc chuyển phòng chỉ làm tăng `turnover_no` một lần.

**NFR-006** — *Không trùng lặp*

> **The Booking Simulator SHALL** đảm bảo không tồn tại hai booking `RESERVED` hoặc `IN_HOUSE` giao khoảng thời gian trên cùng một phòng.

**NFR-007** — *Bảo mật bí mật*

> **The Booking Simulator SHALL** không ghi API key, token hay chuỗi kết nối vào log, thông báo lỗi trả về client hoặc nội dung JSON hiển thị trên giao diện.

**NFR-008** — *Che giấu chi tiết nội bộ*

> **The Booking Simulator SHALL** trả lỗi theo schema `{ error_code, message, request_id, timestamp }` và không trả stack trace cho client.

**NFR-009** — *Cô lập dữ liệu*

> **The Booking Simulator SHALL** chỉ đọc và ghi database `BookingSimulatorDB`, không mở kết nối ghi tới database của HotelOps.

**NFR-010** — *Giao diện đáp ứng*

> **The Booking Simulator SHALL** hiển thị đủ ba màn hình chính trên chiều rộng màn hình từ 360 px trở lên mà không có cuộn ngang ở cấp trang.

**NFR-011** — *Thời gian*

> **The Booking Simulator SHALL** lưu mốc thời gian theo UTC và hiển thị theo múi giờ `Asia/Ho_Chi_Minh`; mọi so sánh ngày nhận, ngày trả và "hôm nay" dùng ngày nghiệp vụ theo `Asia/Ho_Chi_Minh`.

**NFR-012** — *Phản hồi trạng thái*

> **The Booking Simulator SHALL** hiển thị trạng thái tải, trạng thái rỗng và trạng thái lỗi cho mọi màn hình chính.

**NFR-013** — *Thông báo*

> **The Booking Simulator SHALL** hiển thị thông báo thành công hoặc thất bại cho mọi thao tác ghi trong vòng 2 giây sau khi thao tác kết thúc.

**NFR-014** — *Khả năng kiểm thử*

> **The Booking Simulator SHALL** cho phép kiểm thử toàn bộ luồng nghiệp vụ và luồng tích hợp mà không phụ thuộc vào HotelOps đang chạy.

**NFR-015** — *Khả năng bảo trì*

> **The Booking Simulator SHALL** giữ business rule trong lớp usecase và không đặt logic nghiệp vụ trong controller hay component giao diện.

**NFR-016** — *Khởi tạo dữ liệu*

> **The Booking Simulator SHALL** có sẵn bộ dữ liệu mẫu gồm ít nhất 1 chi nhánh, 3 tầng, 12 phòng và 4 loại phòng để kiểm thử ngay sau khi cài đặt.

**NFR-017** — *Xung đột đồng thời*

> **IF** một thao tác ghi bị database từ chối do xung đột đồng thời (deadlock hoặc serialization conflict), **THEN the Booking Simulator SHALL** thử lại toàn bộ thao tác trong transaction mới tối đa 3 lần; nếu vẫn xung đột, trả mã lỗi `CONCURRENCY_CONFLICT` với HTTP status 409, không ghi một phần và không trả `500`. *(AS-10)*

**NFR-018** — *Bảo vệ dữ liệu cá nhân*

> **The Booking Simulator SHALL** không ghi số CCCD/hộ chiếu, số điện thoại hoặc email đầy đủ vào application log, thông báo lỗi trả về client hoặc `payloadJson`; dữ liệu kiểm thử và ảnh chụp màn hình chỉ dùng dữ liệu khách giả.

**NFR-019** — *Kiểm tra hai lớp*

> **The Booking Simulator SHALL** kiểm tra mọi trường của REQ-117..REQ-128 ở cả giao diện và backend bằng cùng bộ quy tắc, trong đó backend là nguồn quyết định và không tin dữ liệu từ client.

---

## 5. Data Model

Mô hình dưới đây là **mô hình logic**. Spec không thiết kế schema vật lý, kiểu dữ liệu SQL, index hay migration; các phần đó thuộc `/sdd-plan` sau khi binding được approve.

### 5.1 Từ vựng trạng thái

**Booking Status** (do Simulator sở hữu): `RESERVED`, `IN_HOUSE`, `CHECKED_OUT`, `CANCELLED`.

**Room Operational Status** — đúng tám giá trị (v2.0.0 bỏ `AVAILABLE`, thêm `MAINTENANCE`):

| Giá trị | Nguồn | Ghi chú |
| :--- | :--- | :--- |
| `RESERVED` | VERIFIED — `rooms.operational_status` | Có reservation đang giữ phòng |
| `OCCUPIED` | VERIFIED — `rooms.operational_status` | Đang có khách |
| `DIRTY` | VERIFIED — `rooms.operational_status`, giá trị mặc định | Cần làm sạch |
| `CLEANING` | VERIFIED — có trong schema | Đang làm sạch |
| `INSPECTION` | VERIFIED — có trong schema | Chờ nghiệm thu |
| `READY` | VERIFIED — readiness và danh sách trạng thái nhận về ở FR-10 | Sẵn sàng đón khách; trong HotelOps đây là giá trị readiness suy ra, Simulator lưu như trạng thái phòng của chính nó và ghi nguồn là `HOTELOPS` |
| `MAINTENANCE` | Simulator — brief 2026-12-06 (C-25) | Đang bảo trì; chặn reservation mới, nhận phòng, walk-in và làm phòng đích chuyển phòng; không hủy booking |
| `OUT_OF_SERVICE` | VERIFIED — `rooms.operational_status` | Ngừng phục vụ |

`isBlocked` là cờ boolean riêng, không phải giá trị enum, phản ánh effective block của HotelOps.

Không thêm giá trị ngoài bảng trên. `AVAILABLE` của HotelOps không thuộc từ vựng Simulator (C-23).

**Housekeeping Step** (`housekeepingStep`, v3.1.0, nullable, không thuộc tám trạng thái): `DIRTY` (cần dọn dẹp), `CLEANING` (đang dọn), `INSPECTION` (chờ kiểm tra), `CLEAN` (đã vệ sinh và kiểm tra đạt). Chỉ khác null khi `Room.Status = MAINTENANCE` (REQ-145); null tính như `DIRTY` (REQ-148). Giá trị ghi nhận tiến độ vệ sinh đã lưu trong lúc bảo trì còn mở; không gửi sang HotelOps.

**Source Room Condition** (`sourceRoomCondition`, bắt buộc khi chuyển phòng):

| Giá trị | Phòng nguồn sau chuyển | Điều kiện thêm |
| :--- | :--- | :--- |
| `UNUSED_CONFIRMED` | `STANDALONE`: `READY` (hoặc `INSPECTION` nếu bị block); `INTEGRATED`: `INSPECTION`, chờ inbound `READY` | `unusedConfirmed = true` |
| `INSPECTION_REQUIRED` | `INSPECTION` | Mặc định trên giao diện |
| `USED` | `DIRTY` | — |
| `MAINTENANCE_REQUIRED` | `MAINTENANCE` | Mô tả lý do bắt buộc, tối đa 500 ký tự |

Ở mọi nhánh: phòng đích `OCCUPIED`; `turnoverNo` phòng nguồn tăng đúng 1; `turnoverNo` phòng đích không đổi; đúng một sự kiện `ROOM_MOVE`.

### 5.2 Thực thể logic

| Thực thể | Field chính | Quan hệ | Ghi chú |
| :--- | :--- | :--- | :--- |
| `Room` | `roomId`, `roomCode`, `branchCode`, `floor`, `roomTypeCode`, `capacity`, `roomStatus`, `isBlocked`, `turnoverNo`, `lastStatusSource`, `lastStatusAt`, `currentBookingId`, `housekeepingStep` (v3.1.0, nullable) | 1-n `Booking` | `roomCode` + `branchCode` là khóa ánh xạ với HotelOps |
| `Booking` | `bookingId`, `bookingCode`, `roomId`, `guestName`, `guestPhone`, `guestEmail`, `guestIdNumber`, `guestCount`, `adultCount`, `childCount`, `plannedCheckIn`, `plannedCheckOut`, `expectedArrivalTime`, `expectedDepartureTime`, `status`, `note`, `source`, `bookingChannel`, `otaReference`, `nightlyRate`, `expectedTotal`, `depositAmount`, `createdAt`, `actualCheckInAt`, `actualCheckOutAt`, `cancelledAt` | n-1 `Room`; 1-n `BookingEvent`; 1-n `RoomMoveHistory` | v3.0.0: thêm thông tin khách, kênh, số người, giờ dự kiến và tài chính mô phỏng (REQ-117..REQ-128); không có hình thức thanh toán, giao dịch thanh toán hay hóa đơn; trường mới cho phép rỗng với booking cũ |
| `BookingEvent` | `eventId`, `eventType`, `bookingId`, `roomId`, `sourceRoomId`, `targetRoomId`, `fromBookingStatus`, `toBookingStatus`, `fromRoomStatus`, `toRoomStatus`, `turnoverNo`, `occurredAt`, `payloadJson`, `direction`, `deliveryStatus`, `attemptCount`, `lastError`, `createdAt` | n-1 `Booking` | `eventId` duy nhất theo cặp hướng; `direction` = `OUTBOUND` hoặc `INBOUND` |
| `RoomMoveHistory` | `moveId`, `bookingId`, `fromRoomId`, `toRoomId`, `movedAt`, `sourceTurnoverNo`, `sourceRoomCondition`, `sourceStatusAfter`, `reason` | n-1 `Booking` | Chỉ ghi khi chuyển phòng thành công; ba field mới cho phép rỗng với bản ghi trước v2.0.0 |
| `IntegrationSetting` | `mode`, `hotelOpsBaseUrl`, `apiKeyRef`, `updatedAt` | — | `apiKeyRef` là tham chiếu tới cấu hình bên ngoài, không lưu giá trị bí mật trong database |
| `InboundReceipt` | `eventId`, `receivedAt`, `result`, `roomCode` | — | Bảo đảm xử lý đúng một lần cho trạng thái nhận về |
| `GuestRequest` | `requestId`, `bookingId`, `roomId`, `requestType`, `quantity`, `note`, `status`, `createdAt`, `updatedAt`, `closedAt` | n-1 `Booking`; n-1 `Room` | v3.1.0: chỉ cục bộ, không gửi HotelOps (REQ-180); `roomId` là phòng tại thời điểm tạo, không đổi khi booking chuyển phòng (REQ-175) |

### 5.3 Quy ước dữ liệu

- Mọi `eventId` là định danh duy nhất do bên phát sinh tạo, không tái sử dụng sau khi đã gửi.
- `payloadJson` lưu nguyên nội dung đã gửi hoặc đã nhận để hiển thị và gửi lại.
- `lastStatusSource` nhận `SIMULATOR` hoặc `HOTELOPS`, dùng để hiển thị nhãn phân biệt.
- `turnoverNo` của Simulator là bộ đếm riêng; giá trị nhận từ HotelOps không làm giảm bộ đếm cục bộ.
- Dữ liệu guest (kể cả điện thoại, email, giấy tờ), ngày đến/đi, số khách, kênh đặt phòng và dữ liệu tài chính mô phỏng thuộc Simulator và không được gửi sang HotelOps (REQ-137).
- Giá trị tiền (`nightlyRate`, `expectedTotal`, `depositAmount`) dùng kiểu thập phân; số điện thoại và giấy tờ lưu dạng chuỗi.

### 5.4 Migration và rollback (breaking change v2.0.0)

| Bước | Nội dung |
| :--- | :--- |
| 0. Diễn tập | Áp dụng migration và khôi phục backup trên database test cô lập trước; chỉ khi cả hai đạt mới áp dụng lên `BookingSimulatorDB` |
| 1. Backup | Sao lưu đầy đủ `BookingSimulatorDB` trước khi áp dụng migration; lưu đường dẫn file backup trong evidence. Không drop/recreate database |
| 2. Dữ liệu | Trong cùng migration: mọi phòng đang lưu `AVAILABLE` chuyển sang `DIRTY`; không phòng nào chuyển `READY`; giá trị trạng thái khác giữ nguyên chuỗi đã lưu |
| 3. Schema | Thêm ba cột cho phép rỗng vào lịch sử chuyển phòng: `sourceRoomCondition`, `sourceStatusAfter`, `reason`. Không đổi cột khác; giữ nguyên ánh xạ lưu trữ dạng chuỗi của các giá trị enum cũ |
| 4. Dữ liệu mẫu | Phòng mẫu trước đây `AVAILABLE`: `101` và `302` → `DIRTY`, `203` → `MAINTENANCE` (để có ví dụ bảo trì). Seed tách khỏi migration: chỉ áp dụng khi database rỗng hoặc khi reset Standalone; migration không ghi đè phòng `203` hay phòng nào trong database đang dùng để tạo dữ liệu demo (phòng `203` đang `AVAILABLE` sẽ thành `DIRTY` như mọi phòng khác) |
| 5. Kiểm chứng | Đếm phòng theo trạng thái trước/sau; không còn `AVAILABLE`; số phòng `READY` không tăng do migration |
| Rollback | Khôi phục bản backup bước 1 và chạy lại bản build v1.0.3 (Spec lưu tại `history/SPEC-v1.0.3.md`). Không có down-migration tự động đưa `DIRTY` về `AVAILABLE` vì không phân biệt được phòng vốn `DIRTY` |

### 5.5 Mô phỏng trạng thái ở Standalone Mode

| Từ | Sang được phép |
| :--- | :--- |
| `DIRTY` | `CLEANING`, `INSPECTION`, `READY`, `MAINTENANCE` |
| `CLEANING` | `CLEANING`, `INSPECTION`, `READY`, `MAINTENANCE` |
| `INSPECTION` | `CLEANING`, `INSPECTION`, `READY`, `DIRTY`, `MAINTENANCE` |
| `MAINTENANCE` | Hoàn thành bảo trì theo REQ-152..REQ-155 (kết quả `DIRTY`, `CLEANING`, `INSPECTION`, `INSPECTION` do block hoặc `READY`) hoặc `OUT_OF_SERVICE`; API mô phỏng cũ bị thu hẹp theo REQ-158. Thao tác mô phỏng bước vệ sinh theo bảng Housekeeping Step bên dưới không rời `MAINTENANCE` |
| `READY` | `MAINTENANCE` |
| `RESERVED` | `MAINTENANCE` (nhả giữ phòng, REQ-111) |
| `OUT_OF_SERVICE` | Không có — không thêm luồng mới (HD-03.3) |
| `OCCUPIED` | Không có (REQ-109) |

Các chuyển trạng thái v1.0.3 (`DIRTY`/`CLEANING`/`INSPECTION` → `CLEANING`/`INSPECTION`/`READY`) được giữ nguyên. Khi một chuyển trạng thái đưa phòng vào `MAINTENANCE`, `housekeepingStep` được lưu theo REQ-146 (mô phỏng `READY`/`RESERVED` → `MAINTENANCE` lưu `CLEAN`).

**Housekeeping Step — mô phỏng khi phòng `MAINTENANCE` (REQ-149, Standalone):** phản chiếu bảng v3, với `CLEAN` thay cho `READY`.

| Từ bước (null tính như `DIRTY`) | Sang bước được phép |
| :--- | :--- |
| `DIRTY` | `CLEANING`, `INSPECTION`, `CLEAN` |
| `CLEANING` | `CLEANING`, `INSPECTION`, `CLEAN` |
| `INSPECTION` | `CLEANING`, `INSPECTION`, `CLEAN`, `DIRTY` (kiểm tra không đạt) |
| `CLEAN` | Không có |

**Hoàn thành bảo trì (REQ-152..REQ-158, Standalone):**

| Lựa chọn | `housekeepingStep` đã lưu | `Room.Status` sau | `housekeepingStep` sau |
| :--- | :--- | :--- | :--- |
| Có, cần vệ sinh lại | bất kỳ | `DIRTY` | null |
| Không, giữ nguyên | `DIRTY`/null | `DIRTY` | null |
| Không, giữ nguyên | `CLEANING` | `CLEANING` | null |
| Không, giữ nguyên | `INSPECTION` | `INSPECTION` | null |
| Không, giữ nguyên | `CLEAN`, không block, đủ REQ-154 | `READY` | null |
| Không, giữ nguyên | `CLEAN`, đang block | `INSPECTION` | null |

Mọi mô phỏng bị từ chối ở `INTEGRATED` (REQ-073); `READY` không được phép khi phòng bị block (REQ-110); nguồn trạng thái ghi `SIMULATED`.

### 5.6 Cấu hình đơn giá (v3.0.0)

Đơn giá mỗi đêm theo mã loại phòng nằm trong cấu hình backend, không nằm trong database và không hard-code ở giao diện: `STD` = 500000, `SUP` = 750000, `DLX` = 1000000 (VND). Loại phòng không có trong cấu hình bị từ chối theo REQ-126.

### 5.7 Migration và rollback (breaking change v3.0.0)

| Bước | Nội dung |
| :--- | :--- |
| 0. Diễn tập | Áp migration và khôi phục backup trên database test cô lập trước; không chạm `BookingSimulatorDB`; báo cáo thay đổi schema và tác động dữ liệu |
| Gate | **Human Migration Gate**: dừng, không khởi động API tự migrate lên `BookingSimulatorDB` trước khi Human duyệt |
| 1. Backup | Sau duyệt: sao lưu `COPY_ONLY` + `CHECKSUM`, `RESTORE VERIFYONLY`; lưu đường dẫn trong evidence. Không drop/recreate/reset database |
| 2. Schema | Thêm cột vào `Bookings`: `GuestPhone`, `GuestEmail`, `GuestIdNumber`, `BookingChannel`, `OtaReference`, `AdultCount`, `ChildCount`, `ExpectedArrivalTime`, `ExpectedDepartureTime`, `NightlyRate`, `ExpectedTotal`, `DepositAmount`, `ActualCheckInAt` (rỗng được, trừ `AdultCount`, `ChildCount`). Không đổi `RoomStatusV2` đã áp, không thêm bảng |
| 3. Dữ liệu | `AdultCount = GuestCount`, `ChildCount = 0` cho mọi booking cũ; mọi cột mới khác để rỗng; không tạo điện thoại, email, giấy tờ hay giá giả |
| 4. Kiểm chứng | Số booking, sự kiện, lịch sử chuyển phòng, bản ghi nhận về và `GuestCount` không đổi trước/sau; booking cũ đọc được qua API với giá trị rỗng |
| Rollback | Khôi phục backup bước 1 và chạy lại bản build v2.0.0 (Spec lưu tại `history/SPEC-v2.0.0.md`). Không dùng down-migration trên dữ liệu thật vì sẽ mất dữ liệu mới nhập |

### 5.8 Migration và rollback (additive v3.1.0)

Hai migration độc lập, mỗi migration có **Human Migration Gate** riêng; không áp dụng migration nào khi chưa có phê duyệt bằng văn bản. Không reset hay drop/recreate database.

| Bước | Đợt C — `housekeepingStep` | Đợt D — `GuestRequest` |
| :--- | :--- | :--- |
| 0. Diễn tập | Áp và khôi phục backup trên database test cô lập; không chạm `BookingSimulatorDB` | Như đợt C |
| Gate | Dừng chờ Human duyệt trước khi áp lên `BookingSimulatorDB` | Như đợt C |
| 1. Backup | `COPY_ONLY` + `CHECKSUM`, `RESTORE VERIFYONLY`, lưu đường dẫn trong evidence | Như đợt C |
| 2. Schema | Thêm một trường nullable cho phòng; không đổi enum, không đổi trường khác | Thêm một bảng mới và khóa ngoại tới booking và phòng; không đổi bảng hiện có |
| 3. Dữ liệu | Không backfill: mọi phòng có `housekeepingStep` null, kể cả phòng `MAINTENANCE` hiện có (xử lý như `DIRTY`, REQ-148) | Bảng rỗng |
| 4. Kiểm chứng | Số phòng theo trạng thái, `turnoverNo`, `isBlocked`, booking, sự kiện không đổi trước/sau | Số booking, phòng, sự kiện không đổi; bảng mới rỗng |
| Rollback | Khôi phục backup bước 1 và chạy lại build v3.0.1 (`history/SPEC-v3.0.1.md`) | Như đợt C |

Đợt A và B không có thay đổi database, API hay payload.

### 5.9 Quy tắc `housekeepingStep` với cập nhật nhận về từ HotelOps (v3.1.0)

Phân tích contract §10.3: inbound mang một `roomStatus` (`DIRTY`, `CLEANING`, `INSPECTION`, `READY`, `MAINTENANCE`, `OUT_OF_SERVICE`) cùng `cleaningCompleted`, `inspectionResult`, `blocked`, `hasOpenIssue`. Trong Simulator hiện tại `cleaningCompleted` và `hasOpenIssue` chỉ được dùng để kiểm tra điều kiện `READY` (REQ-059). Do đó HotelOps không thể diễn đạt "bảo trì còn mở và đang ở bước vệ sinh X"; `housekeepingStep` là dữ liệu cục bộ của Simulator.

| Cập nhật nhận về (hợp lệ, được áp dụng) | `Room.Status` cục bộ ngay trước đó | `housekeepingStep` sau |
| :--- | :--- | :--- |
| `MAINTENANCE` | `MAINTENANCE` | **Giữ nguyên** (không mất tiến độ) |
| `MAINTENANCE` | `DIRTY` / `CLEANING` / `INSPECTION` | `DIRTY` / `CLEANING` / `INSPECTION` |
| `MAINTENANCE` | `READY` / `RESERVED` (giữ cho reservation) | `CLEAN` |
| `MAINTENANCE` | `OUT_OF_SERVICE` | null |
| `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE` | `MAINTENANCE` | null (HotelOps quyết định trạng thái mới) |
| `READY` (đã qua REQ-059 nên `hasOpenIssue = false`) | `MAINTENANCE` | null |
| Bất kỳ | Không phải `MAINTENANCE` và đích không phải `MAINTENANCE` | null (không đổi) |
| Bị từ chối, trùng `eventId`, `STALE_*`, `ROOM_STATE_CONFLICT`, `READY_CONDITION_NOT_MET` | bất kỳ | Không đổi |
| Chỉ đổi `blocked` | bất kỳ | Không đổi |

Giới hạn ghi nhận (không sửa contract): `roomStatus ≠ MAINTENANCE` kèm `hasOpenIssue = true` (trừ `READY` bị từ chối theo REQ-059) có ngữ nghĩa chưa định nghĩa; v3.1.0 giữ hành vi v3 và áp dụng `roomStatus` nhận về. Hậu quả: Simulator không biết bảo trì còn mở từ trường đó. Đây là `BL-01`, chờ Human nếu cần biểu diễn đầy đủ. Các thao tác mô phỏng mới (REQ-149, REQ-152..REQ-155) và yêu cầu hỗ trợ khách chỉ chạy ở `STANDALONE`; riêng REQ-147 (Room Move) và bảng trên vẫn áp dụng ở `INTEGRATED` vì là hệ quả của thao tác hoặc inbound hiện có.

---

## 6. Error Handling

### 6.1 Schema lỗi

Mọi response lỗi dùng đúng schema của CONSTITUTION ENG-02:

```json
{
  "error_code": "ROOM_NOT_READY",
  "message": "Phòng 301 đang ở trạng thái DIRTY và chưa sẵn sàng đón khách.",
  "request_id": "0f0c2f7e-6a6d-4a55-9f5c-2f6a0f1d9b31",
  "timestamp": "2026-12-05T15:20:11Z"
}
```

`message` là thông báo cho người vận hành, không chứa stack trace, tên bảng, chuỗi kết nối hay API key.

### 6.2 Danh mục mã lỗi

| `error_code` | HTTP | Điều kiện |
| :--- | :--- | :--- |
| `VALIDATION_ERROR` | 400 | Dữ liệu vào không hợp lệ ở mức field |
| `INVALID_DATE_RANGE` | 400 | Ngày trả không sau ngày nhận |
| `GUEST_COUNT_EXCEEDS_CAPACITY` | 400 | Số khách lớn hơn sức chứa phòng |
| `BOOKING_OVERLAP` | 409 | Khoảng thời gian giao với booking đang hoạt động trên cùng phòng |
| `BOOKING_NOT_FOUND` | 404 | Không tìm thấy booking |
| `BOOKING_STATUS_INVALID` | 409 | Hành động không hợp lệ với trạng thái booking hiện tại |
| `ROOM_NOT_FOUND` | 404 | Không tìm thấy phòng |
| `ROOM_NOT_READY` | 409 | Phòng không ở `READY`, hoặc ở `RESERVED` nhưng không giữ cho booking đang thao tác |
| `ROOM_BLOCKED` | 409 | Phòng đang bị block |
| `READY_CONDITION_NOT_MET` | 422 | Yêu cầu `READY` không thỏa đủ điều kiện GBR-043/GBR-183 |
| `STALE_TURNOVER` | 409 | `turnoverNo` nhỏ hơn giá trị đang lưu |
| `DUPLICATE_EVENT` | 200 | `eventId` đã xử lý; trả kết quả idempotent, không phải lỗi |
| `DELIVERY_STATE_INVALID` | 409 | Gửi lại bản ghi không ở trạng thái `FAILED` |
| `UNAUTHORIZED` | 401 | Thiếu hoặc sai API key |
| `HOTELOPS_UNREACHABLE` | 502 | Không kết nối được HotelOps |
| `HOTELOPS_REJECTED` | 502 | HotelOps trả lỗi cho sự kiện gửi đi |
| `RESET_CONFIRMATION_REQUIRED` | 400 | Reset không có xác nhận tường minh |
| `CHECK_IN_DATE_INVALID` | 409 | Nhận phòng trước ngày nhận dự kiến hoặc khi ngày trả dự kiến đã tới |
| `ROOM_STATE_CONFLICT` | 409 | Cập nhật trạng thái nhận về nhắm vào phòng đang có khách (`OCCUPIED`) |
| `STALE_EVENT` | 409 | Cập nhật nhận về cùng `turnoverNo` nhưng `occurredAt` cũ hơn cập nhật đã áp dụng |
| `RESET_NOT_ALLOWED` | 409 | Reset khi đang ở Integrated Mode |
| `CONCURRENCY_CONFLICT` | 409 | Thao tác ghi xung đột đồng thời và không hoàn tất sau số lần thử lại giới hạn |
| `GUEST_ID_REQUIRED` | 400 | Walk-in hoặc nhận phòng thiếu số CCCD/hộ chiếu (REQ-130, REQ-132) |
| `ROOM_RATE_NOT_CONFIGURED` | 422 | Loại phòng của phòng được chọn chưa có đơn giá trong cấu hình (REQ-126) |
| `GUEST_REQUEST_NOT_FOUND` | 404 | Không tìm thấy yêu cầu hỗ trợ khách (REQ-173) |
| `GUEST_REQUEST_STATE_INVALID` | 409 | Chuyển trạng thái yêu cầu hỗ trợ khách không được phép (REQ-173) |

### 6.3 Nguyên tắc xử lý

- Không ghi một phần: một thao tác nghiệp vụ hoặc thành công toàn bộ hoặc không thay đổi dữ liệu.
- Lỗi gửi đi không làm hỏng nghiệp vụ cục bộ; bản ghi chuyển `FAILED` và có thể gửi lại.
- Lỗi nhận về không làm thay đổi trạng thái phòng đang lưu.
- Mọi response lỗi mang `request_id` để đối chiếu log.
- Lỗi do phòng `MAINTENANCE` dùng mã hiện có (`ROOM_BLOCKED`, `ROOM_NOT_READY`) nhưng `message` nêu rõ phòng đang bảo trì (HD-03.1).
- Log ghi mã lỗi và `request_id`, không ghi API key hay nội dung bí mật.

---

## 7. Acceptance Criteria

Ký hiệu: **[SA]** chỉ kiểm chứng được ở Standalone Mode; **[IN]** cần HotelOps thật theo Integration Contract; **[SA+IN]** kiểm chứng được ở cả hai nhưng phải chạy riêng cho từng chế độ.

### 7.1 Booking

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-001 | SA+IN | **Given** phòng `READY`, **When** tạo reservation hợp lệ, **Then** booking ở `RESERVED` và có mã booking duy nhất |
| AC-002 | SA+IN | **Given** đã có booking giao khoảng thời gian trên cùng phòng, **When** tạo reservation trùng, **Then** trả `BOOKING_OVERLAP` và không tạo booking |
| AC-003 | SA+IN | **When** tạo reservation có ngày trả trước hoặc bằng ngày nhận, **Then** trả `INVALID_DATE_RANGE` |
| AC-004 | SA+IN | **When** tạo reservation với số khách lớn hơn sức chứa, **Then** trả `GUEST_COUNT_EXCEEDS_CAPACITY` |
| AC-005 | SA+IN | **Given** booking `RESERVED` có ngày nhận ≤ ngày nghiệp vụ hiện tại < ngày trả, phòng không bị block và đang `READY` hoặc `RESERVED` do chính booking giữ, **When** nhận phòng, **Then** booking sang `IN_HOUSE`, phòng sang `OCCUPIED`, có thời điểm nhận phòng thực tế |
| AC-006 | SA+IN | **Given** phòng `DIRTY`, `CLEANING`, `INSPECTION`, `MAINTENANCE`, `OUT_OF_SERVICE`, `OCCUPIED` bởi booking khác hoặc `RESERVED` đang giữ cho booking khác, **When** nhận phòng, **Then** trả `ROOM_NOT_READY` và dữ liệu không đổi |
| AC-007 | SA+IN | **Given** phòng `READY` và không có reservation, **When** tạo walk-in hợp lệ, **Then** booking `IN_HOUSE` và phòng `OCCUPIED` trong cùng một kết quả |
| AC-008 | SA+IN | **Given** phòng `READY`, **When** walk-in với số khách vượt sức chứa, **Then** không tạo booking và trả `GUEST_COUNT_EXCEEDS_CAPACITY` |
| AC-009 | SA+IN | **Given** booking `IN_HOUSE`, **When** trả phòng, **Then** booking `CHECKED_OUT`, phòng `DIRTY`, `turnoverNo` tăng đúng 1 |
| AC-010 | SA+IN | **Given** booking `RESERVED`, **When** hủy, **Then** booking `CANCELLED` và phòng không chuyển `DIRTY` |
| AC-011 | SA+IN | **Given** hai phòng `READY`, **When** chuyển khách sang phòng đích hợp lệ với `sourceRoomCondition = USED`, **Then** booking trỏ phòng đích, phòng nguồn `DIRTY`, phòng đích `OCCUPIED` |
| AC-012 | SA+IN | **When** chuyển khách sang phòng `DIRTY` hoặc đang bị block, **Then** trả `ROOM_NOT_READY` hoặc `ROOM_BLOCKED` và booking giữ phòng cũ |
| AC-013 | SA+IN | **When** chuyển khách sang phòng có sức chứa nhỏ hơn số khách, **Then** trả `GUEST_COUNT_EXCEEDS_CAPACITY` |
| AC-014 | SA+IN | **Given** reservation có ngày nhận sau ngày nghiệp vụ hiện tại, **When** tạo reservation đó, **Then** trạng thái phòng và liên kết giữ phòng hiện tại không đổi |
| AC-039 | SA+IN | **Given** phòng `READY` không bị block, **When** tạo reservation nhận hôm nay, **Then** phòng `RESERVED` giữ cho booking đó; **When** nhận phòng booking đó, **Then** booking `IN_HOUSE`, phòng `OCCUPIED` |
| AC-040 | SA+IN | **Given** phòng `DIRTY`, **When** tạo reservation nhận hôm nay, **Then** booking `RESERVED` và phòng vẫn `DIRTY`; **When** nhận phòng, **Then** trả `ROOM_NOT_READY`; **When** phòng sau đó `READY` và nhận phòng, **Then** thành công |
| AC-041 | SA+IN | **When** tạo reservation có ngày nhận trước hôm nay, **Then** trả `INVALID_DATE_RANGE`; **When** tạo reservation trên phòng bị block, `OUT_OF_SERVICE` hoặc `MAINTENANCE`, **Then** trả `ROOM_BLOCKED`; cả hai không tạo booking |
| AC-042 | SA+IN | **Given** booking `RESERVED` có ngày nhận sau hôm nay, hoặc ngày trả không sau hôm nay, **When** nhận phòng, **Then** trả `CHECK_IN_DATE_INVALID` và dữ liệu không đổi |
| AC-043 | SA+IN | **Given** booking có ngày nhận D trên phòng `READY`, **When** nhận phòng lúc 23:59 ngày D-1 theo `Asia/Ho_Chi_Minh`, **Then** trả `CHECK_IN_DATE_INVALID`; **When** nhận phòng lúc 00:00 ngày D, **Then** thành công |
| AC-044 | SA+IN | **Given** booking `CANCELLED` hoặc `CHECKED_OUT`, **When** nhận phòng, **Then** trả `BOOKING_STATUS_INVALID`; **Given** booking `IN_HOUSE`, **When** nhận phòng lặp lại, **Then** kết quả idempotent, không có sự kiện mới, thời điểm nhận phòng không đổi |
| AC-045 | SA+IN | **Given** phòng `RESERVED` đang giữ cho booking khác, **When** tạo walk-in vào phòng đó, **Then** trả `ROOM_NOT_READY` và không tạo booking |
| AC-046 | SA+IN | **Given** phòng `RESERVED` giữ cho booking A, **When** hủy A, **Then** phòng `READY`, liên kết giữ phòng bị xóa, cờ block không đổi, `turnoverNo` không đổi; **Given** phòng `DIRTY`, `CLEANING`, `INSPECTION`, `OUT_OF_SERVICE`, bị block hoặc `RESERVED` giữ cho booking khác, **When** hủy một booking không giữ phòng, **Then** trạng thái phòng, cờ block và liên kết giữ phòng không đổi |

### 7.2 Tích hợp và vòng đời trạng thái phòng

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-015 | SA | **Given** booking `IN_HOUSE`, **When** trả phòng, **Then** có đúng một bản ghi trao đổi loại `CHECK_OUT` |
| AC-016 | SA | **Given** booking `IN_HOUSE`, **When** chuyển phòng, **Then** có đúng một bản ghi trao đổi loại `ROOM_MOVE` chứa phòng nguồn |
| AC-017 | SA+IN | **When** gửi trả phòng lặp lại cho cùng booking, **Then** không có sự kiện mới và `turnoverNo` không đổi |
| AC-018 | SA+IN | **Given** phòng `DIRTY`, **When** nhận khách, **Then** bị từ chối với `ROOM_NOT_READY` |
| AC-019 | SA | **Given** phòng `DIRTY`, **When** mô phỏng HotelOps báo `cleaningCompleted = true` nhưng `inspectionResult = FAILED`, **Then** phòng không chuyển `READY` |
| AC-020 | SA | **Given** phòng `DIRTY`, **When** mô phỏng `cleaningCompleted = true` mà không có `inspectionResult = PASSED`, **Then** phòng không chuyển `READY` |
| AC-021 | SA+IN | **Given** phòng đang bị block, **When** nhận khách, **Then** trả `ROOM_BLOCKED` |
| AC-022 | IN | **Given** HotelOps gửi `READY` hợp lệ cho phòng `301`, **When** Simulator xử lý, **Then** đúng phòng `301` chuyển `READY` và phòng khác không đổi |
| AC-023 | IN | **Given** phòng đang lưu `turnoverNo = 5`, **When** nhận cập nhật có `turnoverNo = 4`, **Then** trả `STALE_TURNOVER` và trạng thái không đổi |
| AC-024 | SA+IN | **Given** `eventId` đã xử lý, **When** gửi lại cùng `eventId`, **Then** trả kết quả duplicate và không đổi trạng thái |
| AC-025 | SA+IN | **Given** phòng `READY` và không có booking giao thời gian, **When** nhận khách mới, **Then** thao tác thành công |
| AC-026 | SA+IN | **Given** phòng `READY` nhưng có booking `RESERVED` giao thời gian, **When** nhận khách mới, **Then** trả `BOOKING_OVERLAP` |
| AC-047 | SA+IN | **Given** phòng `OCCUPIED`, **When** nhận cập nhật trạng thái hợp lệ cho phòng đó, **Then** trả `ROOM_STATE_CONFLICT`; trạng thái phòng, booking đang ở, `turnoverNo`, cờ block không đổi và bản ghi nhận về là `REJECTED` |
| AC-048 | SA+IN | **Given** phòng `RESERVED` giữ cho booking A, **When** nhận `DIRTY` hoặc `blocked = true`, **Then** phòng nhận trạng thái mới, liên kết giữ phòng bị xóa và A vẫn `RESERVED`; **When** nhận `READY` hợp lệ, **Then** phòng vẫn `RESERVED` giữ cho A |
| AC-049 | SA+IN | **Given** đã áp dụng `READY` với `turnoverNo = N` và `occurredAt = t2`, **When** nhận `CLEANING` hoặc `INSPECTION` với `turnoverNo = N` và `occurredAt = t1 < t2`, **Then** trả `STALE_EVENT` và phòng giữ `READY` |
| AC-050 | SA+IN | **When** nhận cập nhật hợp lệ có `blocked = true`, **Then** phòng có `isBlocked = true` và nhận phòng trả `ROOM_BLOCKED`; **When** cập nhật sau đó có `blocked = false`, **Then** cờ block được gỡ |
| AC-051 | SA+IN | **When** nhận payload có `schemaVersion` không thuộc `"1.0"`/`"1.1"`, thiếu field, sai kiểu hoặc enum không hợp lệ, **Then** trả `400 VALIDATION_ERROR` và dữ liệu không đổi |

### 7.3 Integration

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-027 | SA | **Given** HotelOps không chạy, **When** khởi động Simulator, **Then** Room Board hiển thị và mọi thao tác nghiệp vụ hoạt động |
| AC-028 | SA | **When** gọi API chi tiết một bản ghi trao đổi, **Then** nhận được JSON payload đầy đủ (v3.5.0) |
| AC-029 | SA | **When** mô phỏng phản hồi HotelOps, **Then** bản ghi được đánh dấu `SIMULATED` |
| AC-030 | IN | **Given** đã cấu hình địa chỉ và API key, **When** trả phòng, **Then** sự kiện `CHECK_OUT` được gửi và chỉ đánh dấu thành công khi có xác nhận |
| AC-031 | IN | **When** HotelOps trả lỗi hoặc không phản hồi, **Then** bản ghi `FAILED`, giao diện hiển thị lỗi và không hiển thị thành công |
| AC-032 | IN | **When** gửi lại một bản ghi `FAILED`, **Then** dùng lại `eventId` cũ và cập nhật trạng thái theo kết quả mới |
| AC-033 | IN | **Given** Integrated Mode, **When** gửi phản hồi mô phỏng, **Then** hệ thống từ chối và trạng thái phòng thật không đổi |
| AC-034 | SA+IN | **When** xem bất kỳ bản ghi nào, **Then** phân biệt được `SIMULATED` và `HOTELOPS` |

> **Quy tắc bằng chứng.** AC đánh dấu **[IN]** chỉ được đánh PASS khi chạy với HotelOps thật theo Integration Contract. Kết quả từ mock không phải bằng chứng đạt AC-022, AC-023, AC-030, AC-031, AC-032, AC-033.

### 7.4 Reset

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-035 | SA | **When** reset có xác nhận, **Then** dữ liệu mô phỏng bị xóa và bộ dữ liệu mẫu được nạp lại |
| AC-036 | SA | **When** reset hoàn tất, **Then** không có lệnh nào được gửi tới HotelOps |
| AC-037 | SA | **When** reset không có xác nhận, **Then** dữ liệu giữ nguyên |
| AC-038 | SA+IN | **Given** Integrated Mode, **When** reset có xác nhận, **Then** trả `RESET_NOT_ALLOWED` và dữ liệu giữ nguyên |
| AC-052 | SA | **Given** phòng có nguồn trạng thái `HOTELOPS`, **When** reset có xác nhận ở Standalone Mode, **Then** phòng đó giữ trạng thái, `turnoverNo` và cờ block, không còn liên kết booking, không có booking mồ côi và không phòng nào nhận `READY` giả |
| AC-053 | SA+IN | **Given** SQL Server thật, **When** hai yêu cầu đồng thời tạo reservation giao khoảng thời gian trên cùng phòng, hoặc nhận phòng/trả phòng đồng thời cùng booking, **Then** tối đa một thao tác thành công, thao tác còn lại trả mã lỗi nghiệp vụ hoặc `CONCURRENCY_CONFLICT`, không có `500` và `turnoverNo` tăng tối đa 1 |

### 7.4a Trạng thái phòng, MAINTENANCE và Room Move (v2.0.0)

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-054 | SA+IN | **When** đọc Room Board hoặc danh sách trạng thái, **Then** có đúng tám trạng thái §5.1, không có `AVAILABLE`, `MAINTENANCE` hiển thị "Đang bảo trì" với màu, bộ lọc và số đếm riêng |
| AC-055 | SA | **Given** database test cô lập có phòng `AVAILABLE`, **When** áp dụng migration v2.0.0 sau backup, **Then** các phòng đó `DIRTY` (kể cả `203`), không phòng nào thành `READY`, trạng thái khác và booking không đổi; **When** khôi phục backup, **Then** dữ liệu trở về như trước migration |
| AC-056 | SA+IN | **Given** phòng `MAINTENANCE`, **When** tạo reservation, **Then** `ROOM_BLOCKED`; **When** nhận phòng, walk-in hoặc chọn làm phòng đích chuyển phòng, **Then** `ROOM_NOT_READY`; `message` nêu phòng đang bảo trì; dữ liệu không đổi |
| AC-057 | SA | **Given** phòng `RESERVED` giữ cho booking A, **When** mô phỏng `MAINTENANCE`, **Then** phòng `MAINTENANCE`, liên kết giữ phòng bị xóa, A vẫn `RESERVED`; **Given** phòng `OCCUPIED`, **When** mô phỏng bất kỳ, **Then** bị từ chối và dữ liệu không đổi |
| AC-058 | SA | **Given** phòng `MAINTENANCE`, **When** mô phỏng `OUT_OF_SERVICE`, **Then** thành công; các đích khác theo REQ-115, REQ-158 và AC-104 (v3.1.0 thu hẹp); **Given** phòng bị block, **When** mô phỏng `READY`, **Then** `READY_CONDITION_NOT_MET` |
| AC-059 | SA+IN | **Given** booking `IN_HOUSE`, **When** chuyển phòng với `INSPECTION_REQUIRED`, **Then** phòng nguồn `INSPECTION`, phòng đích `OCCUPIED`, `turnoverNo` nguồn +1, `turnoverNo` đích không đổi, đúng một `ROOM_MOVE` có `sourceRoomCondition`, lịch sử ghi điều kiện |
| AC-060 | SA+IN | **When** chuyển phòng với `USED`, **Then** phòng nguồn `DIRTY` và các bất biến của AC-059 giữ nguyên |
| AC-061 | SA+IN | **When** chuyển phòng với `MAINTENANCE_REQUIRED` và lý do hợp lệ, **Then** phòng nguồn `MAINTENANCE`, lý do có trong lịch sử và payload; **When** lý do rỗng, **Then** `400 VALIDATION_ERROR` và dữ liệu không đổi |
| AC-062 | SA | **Given** Standalone, **When** chuyển phòng với `UNUSED_CONFIRMED` và `unusedConfirmed = true`, **Then** phòng nguồn `READY`; **When** thiếu xác nhận, **Then** `400 VALIDATION_ERROR` và dữ liệu không đổi |
| AC-063 | SA+IN | **Given** Integrated Mode, **When** chuyển phòng với `UNUSED_CONFIRMED`, **Then** phòng nguồn `INSPECTION` (không `READY`), payload `roomStatus = INSPECTION`, `sourceRoomCondition = UNUSED_CONFIRMED`, `schemaVersion = "1.1"`. Trạng thái cục bộ kiểm chứng được khi HotelOps không chạy; việc HotelOps xử lý payload là [IN] |
| AC-064 | SA+IN | **When** chuyển phòng thiếu hoặc sai `sourceRoomCondition`, **Then** `400 VALIDATION_ERROR` và dữ liệu không đổi |
| AC-065 | SA+IN | **When** gửi lặp lại yêu cầu chuyển phòng đã thành công, **Then** kết quả idempotent, không tăng `turnoverNo`, không có sự kiện mới |
| AC-066 | SA+IN | **When** nhận inbound `MAINTENANCE` hợp lệ cho phòng không `OCCUPIED`, **Then** phòng `MAINTENANCE`; **When** inbound `AVAILABLE`, **Then** `400 VALIDATION_ERROR`; **When** `schemaVersion` là `"1.0"` hoặc `"1.1"`, **Then** được chấp nhận |
| AC-067 | SA+IN | **Given** phòng `RESERVED` giữ cho booking A và đang bị block, **When** hủy A, **Then** phòng `READY`, liên kết giữ phòng bị xóa, `isBlocked = true`, `turnoverNo` không đổi; **When** nhận phòng booking khác vào phòng đó, **Then** `ROOM_BLOCKED`; **Given** phòng giữ cho booking B đã chuyển `MAINTENANCE` hoặc `DIRTY` (liên kết giữ đã bị xóa), **When** hủy B, **Then** trạng thái phòng không đổi |
| AC-068 | SA | **When** mở form reservation, **Then** không có phòng `MAINTENANCE`, `OUT_OF_SERVICE` hoặc bị block; **When** mở form chuyển phòng, **Then** danh sách phòng đích chỉ có phòng `READY`, không bị block, đủ sức chứa, khác phòng hiện tại; mặc định `INSPECTION_REQUIRED` và có xem trước trạng thái kết quả |
| AC-069 | SA | **Given** trình duyệt ở múi giờ UTC lúc 17:30Z, **When** mở form/drawer, **Then** ngày nghiệp vụ là ngày `Asia/Ho_Chi_Minh` (ngày hôm sau theo UTC) |
| AC-070 | SA+IN | **Given** Integrated Mode, **When** mở Settings, **Then** nút reset bị vô hiệu hóa kèm lý do; API vẫn trả `RESET_NOT_ALLOWED` |
| AC-071 | SA | **When** mô phỏng chuyển trạng thái ngoài bảng §5.5, **Then** `VALIDATION_ERROR`; **When** mô phỏng hợp lệ, **Then** nguồn trạng thái `SIMULATED`; **Given** Integrated Mode, **When** mô phỏng, **Then** bị từ chối |
| AC-072 | SA | **When** Room Board hiển thị, **Then** số "phòng trống" được hiển thị riêng; `readyForGuest` ở API/backend giữ nguyên và phòng `DIRTY` được tính là trống nhưng không sẵn sàng; bộ đếm "sẵn sàng đón khách" trên giao diện có thể bị bỏ theo REQ-163 và AC-093 |

### 7.4b Booking Information (v3.0.0)

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-073 | SA+IN | **Given** phòng hợp lệ, **When** tạo reservation đủ tên, điện thoại `0912345678`, người lớn 2, trẻ em 1, kênh `BOOKING_COM` kèm mã OTA, giờ `14:00`/`12:00`, tiền cọc hợp lệ, **Then** booking `RESERVED` lưu đúng mọi trường, điện thoại giữ số 0 đầu, `guestCount = 3`, `nights`, `nightlyRate` theo loại phòng và `expectedTotal = nightlyRate × nights` |
| AC-074 | SA+IN | **When** tạo reservation với tên rỗng, điện thoại rỗng hoặc sai định dạng, email sai định dạng, giấy tờ sai định dạng, ghi chú quá dài, **Then** `VALIDATION_ERROR` nêu đúng trường và không tạo booking; điện thoại có tiền tố `+84` hợp lệ |
| AC-075 | SA+IN | **When** `adultCount < 1`, `childCount < 0` hoặc `guestCount` khác tổng, **Then** `VALIDATION_ERROR`; **When** tổng vượt sức chứa, **Then** `GUEST_COUNT_EXCEEDS_CAPACITY`; không tạo booking |
| AC-076 | SA+IN | **When** kênh không phải `BOOKING_COM`/`AGODA` mà gửi mã OTA, **Then** `VALIDATION_ERROR`; **When** kênh là `AGODA` không kèm mã, **Then** thành công; giá trị kênh ngoài sáu giá trị bị từ chối |
| AC-077 | SA+IN | **When** `depositAmount` âm hoặc lớn hơn `expectedTotal`, **Then** `VALIDATION_ERROR`; **When** không gửi cọc, **Then** cọc bằng 0; **When** client gửi đơn giá hoặc tổng khác cấu hình, **Then** giá trị client bị bỏ qua và booking lưu giá trị backend tính |
| AC-078 | SA+IN | **When** giờ đến hoặc giờ trả không đúng `HH:mm`, **Then** `VALIDATION_ERROR`; **When** không gửi giờ, **Then** lưu `14:00` và `12:00`; **When** ngày nhận trước hôm nay hoặc ngày trả không sau ngày nhận, **Then** `INVALID_DATE_RANGE` |
| AC-079 | SA+IN | **Given** loại phòng chưa có đơn giá cấu hình, **When** tạo reservation, **Then** `ROOM_RATE_NOT_CONFIGURED` và không tạo booking; **Given** phòng không thuộc chi nhánh đã chọn, **Then** `ROOM_NOT_FOUND`; **Given** loại phòng không khớp, **Then** `VALIDATION_ERROR` |
| AC-080 | SA+IN | **Given** phòng `READY`, **When** walk-in đủ trường kèm giấy tờ, **Then** booking `IN_HOUSE`, `bookingChannel = DIRECT_WALK_IN`, ngày nhận là ngày nghiệp vụ, có `actualCheckInAt`, không có giờ đến, phòng `OCCUPIED`, trong một transaction |
| AC-081 | SA+IN | **When** walk-in thiếu giấy tờ, **Then** `GUEST_ID_REQUIRED` và không tạo booking, không tạo sự kiện; **When** walk-in vào phòng không `READY`, bị block, `MAINTENANCE`, vượt sức chứa hoặc overlap, **Then** mã lỗi tương ứng của REQ-022 và dữ liệu không đổi |
| AC-082 | SA+IN | **Given** booking `RESERVED` chưa có giấy tờ, **When** nhận phòng kèm giấy tờ hợp lệ từ Room Board hoặc Bookings, **Then** giấy tờ được lưu và booking `IN_HOUSE` trong cùng transaction; **When** nhận phòng không kèm giấy tờ, **Then** `GUEST_ID_REQUIRED` và dữ liệu không đổi; **When** nhận phòng kèm giấy tờ nhưng phòng `DIRTY`, **Then** `ROOM_NOT_READY` và giấy tờ không được lưu; **Given** booking cũ thiếu số điện thoại, **When** nhận phòng kèm `guestPhone` hợp lệ, **Then** điện thoại được lưu cùng transaction |
| AC-083 | SA+IN | **Given** booking đã có giấy tờ, **When** nhận phòng không kèm giấy tờ, **Then** thành công và giấy tờ cũ không bị ghi đè; **When** nhận phòng lặp lại cho booking `IN_HOUSE`, **Then** idempotent |
| AC-084 | SA | **Given** booking cũ trước v3.0.0, **When** đọc chi tiết, **Then** `adultCount = guestCount`, `childCount = 0`, các trường mới là `null`, giao diện hiển thị "Chưa có thông tin"; **When** nhận phòng, **Then** yêu cầu bổ sung giấy tờ và số điện thoại còn thiếu (thiếu điện thoại → `VALIDATION_ERROR` nêu `guestPhone`); giá trị đã có không phải nhập lại và không bị ghi đè; Room Move, Check-out, Cancellation vẫn chạy |
| AC-085 | SA+IN | **When** chuyển phòng, trả phòng hoặc hủy booking, **Then** thông tin khách, kênh, số người, ngày, giờ, đơn giá, tổng dự kiến và tiền cọc không đổi, Room Move không tính lại giá, hủy không hoàn cọc |
| AC-086 | SA+IN | **When** sinh bất kỳ payload gửi đi nào (RESERVATION, CHECK_IN, CHECK_OUT, ROOM_MOVE, CANCELLATION), **Then** không chứa giấy tờ, điện thoại, email, cọc, đơn giá, tổng dự kiến, kênh, mã OTA hay số người lớn/trẻ em, `schemaVersion` vẫn `"1.1"`; log ứng dụng không chứa giá trị đầy đủ của giấy tờ, điện thoại, email |
| AC-087 | SA | **When** truy vấn phòng khả dụng cho reservation và cho walk-in, **Then** tập reservation theo REQ-099 còn tập walk-in chỉ `READY` không block và không giữ; cả hai lọc theo chi nhánh, loại phòng, sức chứa và overlap, kèm đơn giá và tổng dự kiến; chi nhánh và loại phòng lấy từ dữ liệu phòng |
| AC-088 | SA | **When** mở popup Reservation, **Then** có năm nhóm và mặc định theo REQ-139; **When** đổi kênh khỏi OTA, **Then** mã OTA bị xóa; **When** không có phòng phù hợp, **Then** hiển thị thông báo rõ; **When** backend trả lỗi, **Then** dữ liệu đã nhập được giữ và không gửi trùng |
| AC-089 | SA | **When** mở popup Walk-in, **Then** CCCD bắt buộc, nguồn cố định, không có OTA/giờ đến, ngày nhận hôm nay chỉ đọc; **When** xem ở 1440 px và 390 px, **Then** hai cột / một cột, không cuộn ngang, header và footer truy cập được |
| AC-090 | SA | **When** mở chi tiết booking, **Then** hiển thị năm nhóm, tài chính gắn nhãn mô phỏng và định dạng VND, giấy tờ che một phần; danh sách Bookings chỉ hiển thị thông tin cốt lõi |
| AC-091 | SA | **Given** database test cô lập chứa booking cũ, **When** áp migration v3.0.0 sau backup, **Then** số booking, sự kiện, lịch sử chuyển phòng, bản ghi nhận về không đổi, `AdultCount = GuestCount`, `ChildCount = 0`, cột mới khác rỗng; **When** khôi phục backup, **Then** dữ liệu trở về như trước migration |

### 7.4c Vệ sinh/bảo trì độc lập, lý do chuyển phòng, nhãn và yêu cầu hỗ trợ (v3.1.0)

| ID | Mode | Given / When / Then |
| :--- | :--- | :--- |
| AC-092 | SA+IN | **Given** Room Board và form Room Move, **When** hiển thị, **Then** `DIRTY` là "Cần dọn dẹp"; radio `USED` ghi "Khách đã sử dụng phòng" (xem trước và lịch sử Room Move ghi "Cần dọn dẹp" cho trạng thái phòng nguồn); giá trị enum `DIRTY`, `USED`, payload và API không đổi (đợt A) |
| AC-093 | SA+IN | **Given** phòng `READY` không block, **When** hiển thị, **Then** chỉ một badge "Sẵn sàng", không có "Đón khách được"/"Chưa đón khách"; phòng `READY` đang block có thêm badge "Khóa"; kết quả soát bộ đếm sẵn sàng đón khách được ghi vào evidence; `isReadyForGuest`/`readyForGuest` ở API không đổi (đợt A) |
| AC-094 | SA+IN | **Given** booking `IN_HOUSE`, **When** mở form Room Move, **Then** có đúng bốn radio, "Khách đã sử dụng phòng" được chọn sẵn; **When** chọn "Khách chưa sử dụng phòng"/"Khách đã sử dụng phòng"/"Khách thấy phòng không sạch"/"Phòng cần bảo trì" và gửi, **Then** `sourceRoomCondition` lần lượt là `UNUSED_CONFIRMED`/`USED`/`USED`/`MAINTENANCE_REQUIRED`, phòng nguồn lần lượt không đổi/`DIRTY`/`DIRTY`/`MAINTENANCE`; với lựa chọn thứ ba `reason` trong lịch sử và payload `ROOM_MOVE` là "Khách thấy phòng không sạch" (kèm ": ghi chú" nếu có); không đổi API/DB (đợt B) |
| AC-095 | SA+IN | **Given** lý do (kể cả phần lý do nhanh) có tổng > 500 ký tự, **When** gửi, **Then** giao diện chặn gửi; **Given** "Phòng cần bảo trì" không có ghi chú, **Then** bị chặn/từ chối theo REQ-102; bốn nhánh Room Move cũ vẫn đúng AC-059..AC-065 (đợt B) |
| AC-096 | SA | **Trường hợp A.** **Given** phòng `CLEANING` rồi vào `MAINTENANCE` (step `CLEANING`), **When** mô phỏng bước `INSPECTION` rồi `CLEAN`, **Then** `Room.Status` vẫn `MAINTENANCE`, step `CLEAN` được bảo toàn, phòng không `READY`, Room Board chỉ ghi "Đang bảo trì" không dòng phụ; **When** hoàn thành bảo trì chọn "Không, giữ nguyên", **Then** phòng `READY` (đợt C) |
| AC-097 | SA | **Trường hợp B.** **Given** phòng `MAINTENANCE` step `CLEANING`, **When** hoàn thành bảo trì chọn "Không, giữ nguyên", **Then** `Room.Status = CLEANING`, step null, không `READY`, không tự xác nhận sạch; **When** tiếp tục `INSPECTION` rồi `READY` theo §5.5, **Then** thành công. Tương tự step `DIRTY`/null → `DIRTY` và step `INSPECTION` → `INSPECTION` (đợt C) |
| AC-098 | SA | **Trường hợp C.** **Given** phòng `MAINTENANCE` bất kỳ step, **When** hoàn thành bảo trì chọn "Có, cần vệ sinh lại", **Then** `Room.Status = DIRTY`, step null, không `READY` cho tới khi đi qua `CLEANING` → `INSPECTION` → `READY` hiện có (đợt C) |
| AC-099 | SA | **Trường hợp D.** **Given** phòng `READY` không block rồi vào `MAINTENANCE` (step `CLEAN`), **When** hoàn thành bảo trì chọn "Không, giữ nguyên", **Then** `Room.Status = READY`, `turnoverNo` không đổi, không phải dọn lại; **Given** phòng đang block, **Then** kết quả `INSPECTION`, không `READY`, cờ block giữ nguyên (đợt C) |
| AC-100 | SA | **Kiểm tra không đạt.** **Given** phòng `MAINTENANCE` step `INSPECTION`, **When** mô phỏng bước `DIRTY`, **Then** step `DIRTY`, `Room.Status` vẫn `MAINTENANCE`, phải đi lại `CLEANING` → `INSPECTION` → `CLEAN`; **Given** phòng `INSPECTION` ngoài bảo trì, **When** mô phỏng `DIRTY`, **Then** theo §5.5 v3, step null; không đường nào đưa phòng `READY` khi `INSPECTION` chưa đạt (đợt C) |
| AC-101 | SA | **When** mở popup hoàn thành bảo trì, **Then** hai radio không chọn sẵn và nút xác nhận bị vô hiệu tới khi chọn; ô tick `maintenanceResolved` không còn; **When** API hoàn thành bảo trì thiếu hoặc sai kiểu `recleanRequired`, **Then** `400 VALIDATION_ERROR` và dữ liệu không đổi; **Given** phòng `MAINTENANCE`, **When** mở Room Board/Integration Data, **Then** thao tác mô phỏng bước vệ sinh (`CLEANING`, `INSPECTION`, `CLEAN`, quay về `DIRTY`) thực hiện được từ giao diện, giao diện gọi API mới thay API cũ để thoát bảo trì, và các thao tác mô phỏng v3 khác vẫn hoạt động (đợt C) |
| AC-102 | SA+IN | **Given** phòng `DIRTY`/`CLEANING`/`INSPECTION`/`READY`/`RESERVED` vào `MAINTENANCE`, **Then** step lần lượt `DIRTY`/`CLEANING`/`INSPECTION`/`CLEAN`/`CLEAN` (`RESERVED` còn xóa liên kết giữ phòng, booking vẫn `RESERVED`); **When** Room Move `MAINTENANCE_REQUIRED`, **Then** phòng nguồn `MAINTENANCE` step `DIRTY` ở cả hai chế độ; **Given** phòng `MAINTENANCE` có step null (dữ liệu v3), **Then** dòng phụ "Cần dọn dẹp" và hoàn thành bảo trì "Không, giữ nguyên" cho `DIRTY` (đợt C) |
| AC-103 | SA+IN | **Given** mọi đường làm `Room.Status` khác `MAINTENANCE` (check-out, reservation, hủy reservation, nhận phòng, walk-in, Room Move vào phòng đích và rời phòng nguồn không bảo trì, mô phỏng, hoàn thành bảo trì, inbound, Reset Simulation), **Then** `housekeepingStep` là null sau thao tác; không đường nào để step khác null khi `Room.Status ≠ MAINTENANCE` (đợt C) |
| AC-104 | SA | **Given** phòng `MAINTENANCE` step `DIRTY`, **When** gọi API mô phỏng cũ với đích `READY` (có hoặc không `maintenanceResolved`), **Then** `READY_CONDITION_NOT_MET`; đích `CLEANING`/`INSPECTION` khác bước đã lưu hoặc thiếu `maintenanceResolved = true`, **Then** `VALIDATION_ERROR`; đích `DIRTY` với `maintenanceResolved = true` thành công; **Given** step `CLEAN`, không block, **When** đích `READY` với `maintenanceResolved = true`, **Then** `READY`; đích `OUT_OF_SERVICE` thành công (đợt C) |
| AC-105 | SA | **Given** phòng `OCCUPIED`, **When** mô phỏng bước vệ sinh hoặc hoàn thành bảo trì, **Then** bị từ chối, dữ liệu không đổi; **Given** phòng `MAINTENANCE` bị block, **Then** không đường nào cho `READY`; block, occupancy, booking và `turnoverNo` không bị bỏ qua (đợt C) |
| AC-106 | IN | **Given** `INTEGRATED`, **When** mô phỏng bước vệ sinh hoặc hoàn thành bảo trì, **Then** `DELIVERY_STATE_INVALID`; **When** nhận inbound theo bảng §5.9 (`MAINTENANCE` lặp lại giữ step; `MAINTENANCE` từ `CLEANING` lưu `CLEANING`; từ `READY` lưu `CLEAN`; `CLEANING`/`DIRTY`/`INSPECTION`/`OUT_OF_SERVICE`/`READY` hợp lệ xóa step; bị từ chối hoặc duplicate không đổi step), **Then** đúng từng dòng; integration contract không đổi; kiểm chứng phía HotelOps là `[IN]` `BLOCKED` (BL-01) (đợt C) |
| AC-107 | SA | **Given** database test cô lập, **When** áp migration đợt C sau backup, **Then** thêm đúng một trường nullable, mọi phòng step null, số phòng theo trạng thái, `turnoverNo`, `isBlocked`, booking không đổi; khôi phục backup trả dữ liệu về như trước (đợt C) |
| AC-108 | SA+IN | **Given** mọi thao tác mô phỏng đang hoạt động ở v3.0.1 (reservation, check-in, walk-in, check-out, hủy, Room Move bốn nhánh, mô phỏng `DIRTY`/`CLEANING`/`INSPECTION`/`READY`/`MAINTENANCE`, Reset, Booking Information), **When** chạy lại bộ kiểm thử, **Then** hành vi không đổi ngoại trừ các thay đổi có chủ ý ở REQ-115, REQ-158, REQ-160..REQ-165 |
| AC-109 | SA | **Given** booking `IN_HOUSE`, **When** tạo yêu cầu `ADD_TOWEL` số lượng 2, **Then** yêu cầu `RECEIVED`, lưu `bookingId` và `roomId` hiện tại; **When** `IN_PROGRESS` rồi `COMPLETED`, hoặc `RECEIVED` → `COMPLETED` trực tiếp, **Then** `updatedAt`/`closedAt` được ghi (đợt D) |
| AC-110 | SA | **When** tạo yêu cầu cho booking `RESERVED`/`CHECKED_OUT`/`CANCELLED`, **Then** `BOOKING_STATUS_INVALID`; loại không hợp lệ, số lượng ngoài 1..20 hoặc thiếu, số lượng ở `ROOM_CLEANING`/`EQUIPMENT_ISSUE`/`OTHER`, ghi chú rỗng với `ADD_PERSONAL_ITEM`/`EQUIPMENT_ISSUE`/`OTHER`, ghi chú > 500 ký tự, **Then** `400 VALIDATION_ERROR`; không có bản ghi mới (đợt D) |
| AC-111 | SA | **When** chuyển từ `COMPLETED`/`CANCELLED` sang trạng thái khác, **Then** `409 GUEST_REQUEST_STATE_INVALID`; `RECEIVED`/`IN_PROGRESS` → `CANCELLED` thành công; id không tồn tại → `404 GUEST_REQUEST_NOT_FOUND` (đợt D) |
| AC-112 | SA | **When** tạo và xử lý yêu cầu `ROOM_CLEANING` hoặc `EQUIPMENT_ISSUE`, **Then** `Room.Status`, `housekeepingStep`, `isBlocked`, `turnoverNo`, booking không đổi và không có `BookingEvent`/bản ghi gửi đi mới (đợt D) |
| AC-113 | SA | **Given** yêu cầu chưa đóng của booking X ở phòng 101, **When** X chuyển sang 102 hoặc trả phòng, **Then** yêu cầu giữ nguyên trạng thái, `roomId` vẫn là 101, vẫn hoàn thành hoặc hủy được; truy vấn theo booking và theo phòng 101 đều thấy yêu cầu; lịch sử theo booking trên trang chi tiết booking và theo phòng 101 trong panel chi tiết phòng đều hiển thị yêu cầu trên giao diện (đợt D) |
| AC-114 | IN | **Given** `INTEGRATED`, **When** tạo hoặc đổi trạng thái yêu cầu, **Then** `DELIVERY_STATE_INVALID`, dữ liệu không đổi; đọc lịch sử vẫn được (đợt D) |
| AC-115 | SA | **When** xác nhận Reset Simulation, **Then** bản ghi yêu cầu bị xóa, phạm vi hiển thị kèm số bản ghi này; không xác nhận thì giữ nguyên; `INTEGRATED` vẫn `RESET_NOT_ALLOWED` (đợt D) |
| AC-116 | SA | **Given** database test cô lập, **When** áp migration đợt D sau backup, **Then** thêm bảng rỗng, không đổi dữ liệu hiện có; khôi phục backup trả về như trước (đợt D) |
| AC-118 | SA | **When** chọn một booking từ danh sách Bookings hoặc nút chuyển phòng ở Room Board, **Then** trình duyệt chuyển tới `/bookings/<mã>` (có `?action=move` cho chuyển phòng) và không còn ngăn trượt bên cạnh; **When** truy cập `/bookings?booking=<mã>`, **Then** chuyển hướng sang trang mới (đợt B) |
| AC-119 | SA | **Given** màn hình ≥ 1024px, **When** mở trang chi tiết booking `IN_HOUSE`, **Then** thông tin booking ở cột trái; thao tác và Lịch sử ở cột phải; **Given** màn hình < 1024px, **Then** xếp một cột theo thứ tự thông tin, thao tác, lịch sử; không cuộn ngang ở 1440px và 390px (đợt B) |
| AC-120 | SA | **Given** màn hình ≥ 1024px, **When** bấm nút thu gọn thanh bên, **Then** thanh bên chỉ còn biểu tượng, nội dung mở rộng theo; tải lại trang vẫn giữ trạng thái; bấm lại thì mở rộng; chỉ báo chế độ vẫn mở cài đặt (đợt B) |
| AC-117 | IN | **Given** yêu cầu hỗ trợ khách, **When** kiểm tra tích hợp HotelOps, **Then** `BLOCKED` (BL-02): Simulator không gửi event nào cho loại này; không được coi là hoàn thành |
| AC-121 | IN | **Given** HotelOps test trên database cô lập, **When** đồng bộ hai lần, **Then** chi nhánh, tầng, phòng và ID khớp HotelOps, không tạo phòng trùng; phòng và booking Standalone giữ nguyên (v3.3.0) |
| AC-122 | IN | **When** trạng thái phòng đổi trên HotelOps (trả phòng, dọn, nghiệm thu đạt/không đạt, bảo trì), **Then** Simulator hiển thị trạng thái theo REQ-186 sau tối đa một chu kỳ đọc (v3.3.0) |
| AC-123 | IN | **When** giữ phòng, hủy giữ, nhận phòng, walk-in, trả phòng được HotelOps chấp nhận, **Then** trạng thái hai bên khớp, booking được lưu một lần, sự kiện `ACKNOWLEDGED` (v3.3.0) |
| AC-124 | IN | **When** HotelOps từ chối hoặc không kết nối được, **Then** booking không đổi, hiển thị lỗi, không có phòng bị giữ dở trên HotelOps (v4.0.0) |
| AC-125 | SA | **When** lệnh ghi không rõ kết quả, **Then** không tự gửi lại; "Kiểm tra và hoàn tất" dùng lại khóa thao tác cũ và không tạo thao tác trùng; "Bỏ theo dõi" cần xác nhận (v3.3.0; kiểm thử gateway giả, không tính là bằng chứng tích hợp) |
| AC-126 | SA | **When** HotelOps đã chấp nhận nhưng lưu cục bộ lỗi, **Then** thao tác chờ lưu cục bộ; hoàn tất không gửi lại lệnh (v3.3.0) |
| AC-127 | IN | **When** chuyển phòng ở `INTEGRATED` với lựa chọn không hỗ trợ hoặc lý do < 10 ký tự, **Then** bị từ chối; hợp lệ thì phòng nguồn thành chờ dọn và phòng đích có khách ở cả hai bên (v3.3.0) |
| AC-128 | IN | **When** tắt HotelOps test rồi bật lại, **Then** Simulator báo mất kết nối, giữ `INTEGRATED`, không mất dữ liệu và tự đồng bộ lại (v3.3.0) |
| AC-129 | SA | **When** chạy `STANDALONE`, **Then** không có request tới HotelOps, nghiệp vụ cũ giữ nguyên, sự kiện Standalone không bao giờ được gửi, reset giữ dữ liệu HotelOps (v3.3.0) |
| AC-130 | SA | **When** kiểm tra response, log, database và Git, **Then** không có mật khẩu hay token (v3.3.0) |
| AC-131 | SA | **When** tạo booking cho `DEMO-STD`/`DEMO-SUITE`, **Then** đơn giá đúng cấu hình và có nhãn giá mô phỏng (v3.3.0) |
| AC-132 | SA | **Given** bản sao database Simulator, **When** áp migration tích hợp, **Then** dữ liệu hiện có giữ nguyên; khởi động không bật `Database:AutoMigrate` thì schema không đổi (v3.3.0) |
| AC-133 | IN | **Given** yêu cầu hỗ trợ khách hoặc chi tiết bảo trì HotelOps không cung cấp, **Then** `BLOCKED`: không gửi, không giả lập thành công (v3.3.0) |
| AC-134 | SA | **Given** booking đang lưu trú mà phòng đã được trả trên HotelOps, **When** xác nhận đóng booking, **Then** booking thành `CHECKED_OUT`, không có lệnh nào gửi sang HotelOps và phòng giữ nguyên; HotelOps còn ghi nhận khách đang ở thì bị từ chối (v3.4.0) |
| AC-135 | IN | **Given** đã cấu hình địa chỉ HotelOps và API Key tích hợp, **When** khởi động lại API, **Then** chế độ là `INTEGRATED`; HotelOps tắt thì vẫn `INTEGRATED` và báo mất đồng bộ (v4.0.0) |
| AC-136 | IN | **Given** chế độ `INTEGRATED`, **When** thao tác chưa được HotelOps xác nhận, **Then** không hiện thông báo thành công và không hiện "Chạy độc lập" (v3.5.0) |
| AC-137 | SA | **Given** giao diện người vận hành, **Then** thanh bên không có Integration Data và đường dẫn `/integration` chuyển về Room Board (v3.5.0) |
| AC-138 | IN | **Given** không cấu hình tài khoản nhân viên nào, mọi ca bị tắt và mọi phiên đăng nhập HotelOps bị thu hồi, **When** đồng bộ rồi đặt, hủy, nhận, chuyển, trả phòng và walk-in, **Then** đủ hai chi nhánh, 96 phòng và trạng thái hai bên khớp (v4.0.0) |
| AC-139 | IN | **When** gọi API tích hợp không có khóa hoặc khóa sai, hoặc dùng khóa đúng gọi API khác của HotelOps hay lệnh ngoài danh sách §10.6, **Then** bị từ chối và dữ liệu không đổi (v4.0.0) |
| AC-140 | IN | **When** một thao tác của Simulator được HotelOps chấp nhận, **Then** lịch sử phòng HotelOps ghi nguồn "Booking Simulator (PMS)" với người thực hiện không phải nhân viên (v4.0.0) |
| AC-141 | IN | **When** nhân viên HotelOps dọn, nghiệm thu hoặc bảo trì phòng, **Then** Simulator tự cập nhật; **When** nhân viên đăng nhập sau một thao tác PMS, **Then** thấy trạng thái mới nhất (v4.0.0) |

### 7.5 Requirement Traceability

| REQ | FR | Business Rule / Context | AC |
| :--- | :--- | :--- | :--- |
| REQ-001..REQ-007, REQ-098, REQ-113 | FR-01 | §7.1 hai trục trạng thái, brief 2026-12-06 | AC-014, AC-018, AC-021, AC-054, AC-069, AC-072 |
| REQ-008..REQ-014, REQ-086..REQ-089, REQ-099 | FR-02 | GBR-166 (reserve), GBR-039, HD-01, AS-11 | AC-001..AC-004, AC-014, AC-039..AC-041, AC-056, AC-068 |
| REQ-015..REQ-020, REQ-090, REQ-091 | FR-03 | GBR-166, GBR-183, §7.2 A4, HD-01 | AC-005, AC-006, AC-017, AC-039, AC-040, AC-042..AC-044 |
| REQ-021..REQ-023 | FR-04 | §9 UNKNOWN — tiện ích của Simulator, HD-01 | AC-007, AC-008, AC-045 |
| REQ-024..REQ-030 | FR-05 | GBR-167, §7.2 A5, §8 T1 | AC-009, AC-015, AC-017, AC-018 |
| REQ-031..REQ-039, REQ-100..REQ-106 | FR-06 | GBR-168, §7.2 A6/A8, §8 T2, HD-02 | AC-011..AC-013, AC-016, AC-056, AC-059..AC-065, AC-068 |
| REQ-040..REQ-043, REQ-092 | FR-07 | §7.2 A3, §8 T4, HD-01, HD-02 | AC-010, AC-046, AC-067 |
| REQ-044..REQ-047 | FR-08 | §9 booking event history | AC-001, AC-009, AC-010 |
| REQ-048..REQ-053 | FR-09 | §10.1, §10.6, §11.4 | AC-015, AC-016, AC-030 |
| REQ-054..REQ-061, REQ-093..REQ-096, REQ-107 | FR-10 | GBR-043, GBR-183, §7.3, §7.4, HD-02 | AC-018..AC-026, AC-047..AC-051, AC-066 |
| REQ-062..REQ-068 | FR-11 | §11.2, §11.5 | AC-030..AC-034 |
| REQ-069..REQ-074, REQ-108..REQ-111 | FR-12 | §11.1, §11.5, §5.5 | AC-027..AC-029, AC-033, AC-034, AC-057, AC-058, AC-071 |
| REQ-075..REQ-080 | FR-13 | §8 T1/T2, §10.2 | AC-028, AC-029, AC-032 |
| REQ-081..REQ-085, REQ-097, REQ-112 | FR-14 | Human Decision Q-01, DATA-01 | AC-035..AC-038, AC-052, AC-070 |
| REQ-114..REQ-116 | FR-14a | GBR-039, C-23..C-25 | AC-055..AC-058 |
| REQ-117..REQ-128 | FR-15 | HD-04.1..HD-04.4, C-33..C-44 | AC-073..AC-079, AC-084 |
| REQ-129..REQ-132 | FR-15 | HD-04.5, C-37 | AC-080..AC-083 |
| REQ-133, REQ-134 | FR-15 | C-34 | AC-079, AC-087 |
| REQ-135..REQ-137 | FR-15 | HD-04.4, HD-04.6, HD-04.8 | AC-084..AC-086 |
| REQ-138..REQ-142 | FR-15 | brief UI | AC-088..AC-090 |
| REQ-143, NFR-018, NFR-019 | FR-15 | HD-04.7 | AC-074, AC-086, AC-091 |
| REQ-144..REQ-159 | FR-14b | HD-v31-01, HD-v31-04..HD-v31-07 | AC-096..AC-108 |
| REQ-160..REQ-165 | FR-14c | HD-v31-03, HD-v32-02, HD-v31-06 | AC-092, AC-093, AC-096, AC-101, AC-102 |
| REQ-166, REQ-167 | FR-14c | HD-v32-02 | AC-094, AC-095 |
| REQ-182..REQ-184 | FR-17 | HD-v32-01, HD-v32-03 | AC-118..AC-120 |
| REQ-168..REQ-181 | FR-16 | HD-v31-08 | AC-109..AC-117 |
| REQ-185..REQ-202 | FR-18 | HD-v33 (`hotelops-integration-delta.md`), yêu cầu Human 2026-12-07 (v4.0.0: xác thực hệ thống) | AC-121..AC-141 |
| NFR-005, NFR-006, NFR-017 | — | Concurrency | AC-053 |

---

## 8. Out of Scope

### 8.1 Ngoài phạm vi sản phẩm

Thanh toán, giá động, quản trị doanh thu, cổng khách hàng, loyalty, quản lý khách hàng chuyên sâu, quản lý tài sản, quản lý vật tư, quản lý nhân sự, phân công cleaning task, stay-over cleaning, deep cleaning, no-show, do not disturb, tích hợp yêu cầu hỗ trợ khách với HotelOps (BL-02), kho vật tư, nhân viên và phân công cho yêu cầu hỗ trợ, bảng lý do chuyển phòng riêng, message broker, Kafka, RabbitMQ, microservices, background worker ngoài vòng đọc trạng thái (REQ-194), tự retry lệnh ghi, WebSocket, báo cáo sâu, ghi trực tiếp database HotelOps.

### 8.2 Ngoài phạm vi MVP của Simulator

| Hạng mục | Lý do |
| :--- | :--- |
| Extend Stay | Không nằm trong danh sách FR của Human; là sự kiện UNKNOWN trong `CONTEXT.md` §9 |
| Stay-over cleaning | Thuộc nghiệp vụ Housekeeping của HotelOps, không phải nguồn dữ liệu của Simulator |
| No-show | Cần business rule chưa được xác minh |
| Do Not Disturb | Cần business rule chưa được xác minh |
| Guest Cleaning Request tích hợp HotelOps | v3.1.0 chỉ hỗ trợ yêu cầu hỗ trợ khách cục bộ ở Standalone (FR-16); contract với HotelOps chưa có nên `BLOCKED` (BL-02) |
| Room Move cho booking `RESERVED` | FR-06 chỉ áp dụng cho khách đang lưu trú (C-07) |
| Quản lý room issue và room block | Thuộc HotelOps; Simulator chỉ nhận cờ trạng thái |
| Tạo Cleaning Task, gán nhân viên, cấp vật tư | Thuộc HotelOps; Simulator không gửi các field này |
| Đăng nhập và phân quyền nhiều người dùng | Assumption AS-03 cho MVP cục bộ |
| HotelOps đẩy dữ liệu sang Simulator | HotelOps không có webhook; Simulator tự đọc theo chu kỳ (REQ-194) |
| Sửa ngày reservation, chuyển phòng khác chi nhánh ở Integrated | HotelOps không hỗ trợ |
| Thanh toán, hóa đơn, hoàn tiền, thuế, voucher, bảng giá động | v3.0.0 chỉ có tài chính mô phỏng mức tối thiểu (REQ-125..REQ-128) |
| Đăng nhập, JWT, phân quyền, CRM, trang đặt phòng cho khách, tích hợp OTA thật, email/SMS, khai báo lưu trú | Ngoài phạm vi brief v3.0.0 |
| Chính sách giường phụ | `guestCount` không được vượt sức chứa (REQ-121) |

---

## 9. Business Rules áp dụng

Simulator chỉ áp dụng rule thuộc quyền sở hữu của nó. Rule Housekeeping thuộc HotelOps được dùng làm điều kiện đầu vào, không được sao chép vào Simulator.

| Rule | Nội dung liên quan | Chủ sở hữu | Áp dụng tại |
| :--- | :--- | :--- | :--- |
| GBR-039 | Phòng mới tạo mặc định `DIRTY`, chưa được coi là sạch | HotelOps | Giá trị khởi tạo phòng mẫu và điều kiện `READY` (REQ-016) |
| GBR-043 | Điều kiện phòng sẵn sàng | HotelOps | REQ-059, REQ-061 |
| GBR-045 | Mỗi phòng chỉ có một cleaning task đang mở | HotelOps | Không triển khai; chỉ ghi nhận là ràng buộc phía HotelOps |
| GBR-052 | Hoàn tất cleaning cần vật tư đã dự trữ | HotelOps | Không triển khai; không gửi vật tư |
| GBR-059 | Người nghiệm thu không được là người làm sạch | HotelOps | Không triển khai; ghi nhận trong Assumption |
| GBR-166 | Reception phải trong ca để reserve | HotelOps | Không mô phỏng session; ghi nhận là thay đổi phía HotelOps |
| GBR-167 | Check-out làm phòng `DIRTY` và tăng turnover | HotelOps và Simulator (mỗi bên tự quản lý) | REQ-025, REQ-026 |
| GBR-168 | Move rời phòng đang có khách làm phòng nguồn `DIRTY` | HotelOps và Simulator | REQ-035 — v2.0.0 Simulator mở rộng thành bốn nhánh `sourceRoomCondition`; nhánh `USED` giữ đúng GBR-168, ba nhánh còn lại là đề xuất contract (H-08) |
| GBR-172 | Số lượng vật tư theo số khách và sức chứa | HotelOps | Không triển khai |
| GBR-173 | Tiêu hao vật tư đúng một lần | HotelOps | Không triển khai |
| GBR-183 | Điều kiện khách có thể nhận phòng | HotelOps | REQ-059, REQ-016, REQ-017 |

---

## 10. Integration Contract (PROPOSED)

> **v3.3.0:** hợp đồng đang áp dụng là §10.6 (API thực tế của HotelOps). §10.2 (outbound) và §10.4 (thay đổi phía HotelOps) là đề xuất cũ, **không còn áp dụng**: HotelOps không có các endpoint đó và không được sửa. §10.3 chỉ còn là endpoint inbound của Simulator, HotelOps không gọi.

### 10.1 Phân loại dữ liệu

| Lớp | Nội dung | Trạng thái |
| :--- | :--- | :--- |
| Dữ liệu đã xác minh từ Report | Check-out làm phòng `DIRTY`, tăng turnover; move rời phòng có khách làm phòng nguồn `DIRTY`; danh sách trạng thái phòng; điều kiện `READY` | VERIFIED — dùng làm nền |
| Dữ liệu do Simulator đề xuất | `eventId`, `schemaVersion`, `bookingCode`, `turnoverNo` do Simulator quản lý, mã lỗi, thời điểm | PROPOSED |
| Dữ liệu thuộc Integration Contract mới | Đường dẫn endpoint, header xác thực, cấu trúc payload, mã phản hồi | PROPOSED — cần HotelOps chấp thuận |

### 10.2 Outbound — Simulator gửi sự kiện

```http
POST {hotelOpsBaseUrl}/api/integration/booking-events
Authorization: ApiKey <key>
Content-Type: application/json
Idempotency-Key: <eventId>
```

```json
{
  "schemaVersion": "1.1",
  "eventId": "3f1c9a52-8e4b-4a13-9c2e-6f0f1a7d2b11",
  "eventType": "CHECK_OUT",
  "occurredAt": "2026-12-05T08:30:00Z",
  "branchCode": "HQ",
  "bookingCode": "BK-2026-00042",
  "roomCode": "301",
  "sourceRoomCode": null,
  "targetRoomCode": null,
  "roomStatus": "DIRTY",
  "turnoverNo": 4,
  "sourceRoomCondition": null,
  "reason": null
}
```

`eventType` ∈ `RESERVATION | CHECK_IN | CHECK_OUT | ROOM_MOVE | CANCELLATION`.

**v3.0.0 không đổi payload này.** Số CCCD/hộ chiếu, điện thoại, email, tiền cọc, đơn giá, tổng dự kiến, kênh đặt phòng, mã OTA và số người lớn/trẻ em không bao giờ được gửi (REQ-137); `schemaVersion` vẫn `"1.1"`.

Với `ROOM_MOVE`: `sourceRoomCode`, `targetRoomCode` và `sourceRoomCondition` bắt buộc; `roomCode` bằng `sourceRoomCode`; `roomStatus` là trạng thái phòng nguồn sau chuyển; `reason` là mô tả lý do hoặc `null`. Với sự kiện khác, `sourceRoomCondition` và `reason` là `null`.

| `sourceRoomCondition` | `roomStatus` gửi đi | Ý nghĩa cho HotelOps |
| :--- | :--- | :--- |
| `INSPECTION_REQUIRED` | `INSPECTION` | Phòng nguồn cần nghiệm thu |
| `USED` | `DIRTY` | Phòng nguồn cần làm sạch (GBR-168) |
| `MAINTENANCE_REQUIRED` | `MAINTENANCE` | Phòng nguồn cần bảo trì; `reason` mô tả |
| `UNUSED_CONFIRMED` | `INSPECTION` (Integrated) | Lễ tân xác nhận chưa sử dụng; HotelOps quyết định `READY` |

Simulator không bao giờ gửi `READY` như trạng thái đã xác nhận: ở Integrated, nhánh `UNUSED_CONFIRMED` gửi `INSPECTION`; sự kiện tạo ở Standalone ở `PENDING`, không tự gửi và không gửi lại được (REQ-078). Ở Standalone, `roomStatus` trong lịch sử sự kiện nội bộ phản ánh đúng trạng thái thực tế của phòng nguồn (`READY` hoặc `INSPECTION`); dữ liệu mô phỏng không bao giờ được gửi sang HotelOps thật (HD-03.5).

Ví dụ `ROOM_MOVE`:

```json
{
  "schemaVersion": "1.1",
  "eventId": "7b0d1e2f-3a4b-4c5d-8e9f-0a1b2c3d4e5f",
  "eventType": "ROOM_MOVE",
  "occurredAt": "2026-12-06T09:00:00Z",
  "branchCode": "HCM",
  "bookingCode": "BK-2026-00043",
  "roomCode": "201",
  "sourceRoomCode": "201",
  "targetRoomCode": "301",
  "roomStatus": "MAINTENANCE",
  "turnoverNo": 6,
  "sourceRoomCondition": "MAINTENANCE_REQUIRED",
  "reason": "Vòi sen rò nước"
}
```

Phản hồi:

| Status | Ý nghĩa | Xử lý phía Simulator |
| :--- | :--- | :--- |
| `202` | Đã nhận và xếp hàng xử lý | `ACKNOWLEDGED` |
| `200` với `duplicate = true` | `eventId` đã xử lý | `ACKNOWLEDGED` |
| `400` | Payload không hợp lệ | `FAILED` |
| `401` | Sai hoặc thiếu API key | `FAILED`, không retry tự động |
| `409` | Xung đột trạng thái | `FAILED`, hiển thị lỗi |
| `5xx` / timeout | Lỗi phía HotelOps | `FAILED`, cho phép gửi lại thủ công |

### 10.3 Inbound — HotelOps gửi trạng thái phòng

```http
POST {simulatorBaseUrl}/api/integration/room-status
X-Api-Key: <key>
Content-Type: application/json
```

```json
{
  "schemaVersion": "1.0",
  "eventId": "9c2a41d7-1b0e-4f3a-8b77-2d5d6c1a0f34",
  "occurredAt": "2026-12-05T10:15:00Z",
  "branchCode": "HQ",
  "roomCode": "301",
  "roomStatus": "READY",
  "turnoverNo": 4,
  "cleaningCompleted": true,
  "inspectionResult": "PASSED",
  "blocked": false,
  "hasOpenIssue": false
}
```

`schemaVersion` ∈ `"1.0" | "1.1"` (cùng shape inbound).

`roomStatus` ∈ `DIRTY | CLEANING | INSPECTION | READY | MAINTENANCE | OUT_OF_SERVICE`. `AVAILABLE`, `RESERVED`, `OCCUPIED` bị từ chối `VALIDATION_ERROR`.

`inspectionResult` ∈ `PASSED | FAILED | NOT_APPLICABLE`.

Phản hồi:

| Status | Body | Ý nghĩa |
| :--- | :--- | :--- |
| `200` | `{ "accepted": true, "applied": true }` | Đã cập nhật trạng thái phòng |
| `200` | `{ "accepted": true, "applied": false, "duplicate": true }` | `eventId` đã xử lý |
| `401` | `UNAUTHORIZED` | Sai API key |
| `404` | `ROOM_NOT_FOUND` | `roomCode` không tồn tại |
| `400` | `VALIDATION_ERROR` | Thiếu field, sai kiểu, enum không hợp lệ hoặc `schemaVersion` không thuộc `"1.0"`/`"1.1"` |
| `409` | `STALE_TURNOVER` | `turnoverNo` nhỏ hơn giá trị đang lưu |
| `409` | `STALE_EVENT` | Cùng `turnoverNo` nhưng `occurredAt` cũ hơn cập nhật đã áp dụng |
| `409` | `ROOM_STATE_CONFLICT` | Phòng đang có khách (`OCCUPIED`) |
| `422` | `READY_CONDITION_NOT_MET` | `READY` không thỏa đủ bốn điều kiện |

### 10.4 Thay đổi tối thiểu phía HotelOps

| # | Thay đổi | Mục đích |
| :--- | :--- | :--- |
| H-01 | Thêm endpoint nhận sự kiện đặt phòng và trả phòng | Simulator có nơi gửi dữ liệu |
| H-02 | Thêm cơ chế phát trạng thái phòng sau khi nghiệm thu đạt | Simulator nhận được `READY` |
| H-03 | Xác thực bằng API key hoặc cơ chế tương đương cho hai chiều | SEC-01, SEC-02 |
| H-04 | Ánh xạ `roomCode` và `branchCode` sang khóa nội bộ | Tránh chia sẻ khóa nội bộ |
| H-05 | Xử lý idempotency theo `eventId` | Không tạo cleaning task trùng |
| H-06 | Trả mã lỗi theo bảng phản hồi ở §10.2 và §10.3 | Simulator phân biệt thành công và thất bại |
| H-07 | Nhận và phát `MAINTENANCE`; chấp nhận `schemaVersion = "1.1"` | Đồng bộ trạng thái bảo trì |
| H-08 | Xử lý `sourceRoomCondition` và `reason` của `ROOM_MOVE` theo bảng §10.2 | Phân biệt bốn nhánh phòng nguồn |

Không yêu cầu thay đổi schema nghiệp vụ, không yêu cầu xóa dữ liệu, không yêu cầu Simulator ghi vào database HotelOps.

---

### 10.5 Ghi chú v3.1.0 — không đổi contract

v3.1.0 **không** đổi endpoint, `eventType`, `schemaVersion` hay shape payload §10.2 và §10.3. `housekeepingStep` và `GuestRequest` là dữ liệu cục bộ, không gửi HotelOps. Phân tích ngữ nghĩa inbound và giới hạn `BL-01` ở §5.9; tích hợp yêu cầu hỗ trợ khách `BLOCKED` (BL-02) cho tới khi Human xác nhận contract.

### 10.6 Hợp đồng đang áp dụng — API tích hợp PMS `/api/v2/pms` (v4.0.0)

Simulator là API client của HotelOps; không truy cập database HotelOps. Phía HotelOps được bổ sung ở mức tối thiểu cơ chế xác thực hệ thống và ba endpoint dưới đây (Human cho phép ngày 2026-12-07); không đổi schema HotelOps.

**Xác thực:** header `X-Pms-Api-Key`. Khóa cấu hình ở `Integration:HotelOps:ApiKey` (Simulator) và `PmsIntegration:ApiKey` (HotelOps, tối thiểu 32 ký tự; không cấu hình thì API tích hợp tắt). Khóa chỉ mở được các endpoint này.

| Mục đích | Endpoint |
| :--- | :--- |
| Chi nhánh đang hoạt động | `GET /api/v2/pms/branches` |
| Phòng, tầng, loại phòng, sức chứa, trạng thái | `GET /api/v2/pms/rooms` |
| Lệnh phòng | `POST /api/v2/pms/rooms/{roomId}/actions/{command}` với `rowVersion`, `operationKey`, `reason`, `targetRoomId`, `targetRowVersion` |

| Thao tác Simulator | `command` |
| :--- | :--- |
| Reservation giữ phòng trong hôm nay | `reserve` |
| Hủy reservation đang giữ phòng | `cancel-reservation` |
| Nhận phòng | `reserve` (nếu chưa giữ) → `check-in` |
| Walk-in | `reserve` → `check-in` |
| Trả phòng | `check-out` |
| Chuyển phòng (cùng chi nhánh) | `move` |

HotelOps áp dụng cùng quy tắc trạng thái phòng, `rowVersion` và chống trùng thao tác như lệnh của lễ tân; chỉ bỏ các kiểm tra gắn với cá nhân (quyền, vai trò, ca). Thay đổi được ghi vào audit log với người thực hiện để trống và nguồn "Booking Simulator (PMS)".

Kết quả: `2xx` và `409 OPERATION_ALREADY_APPLIED` là đã chấp nhận; `4xx` khác là từ chối; `5xx`, timeout hoặc mất phản hồi là chưa rõ (REQ-190). Không tự gửi lại lệnh ghi và không theo redirect.

API nội bộ cho giao diện: `GET /api/integration/hotelops/status`, `POST /api/integration/hotelops/sync`, `GET /api/integration/operations`, `POST /api/integration/operations/{id}/resume`, `POST /api/integration/operations/{id}/abandon`. Endpoint gửi lại bản ghi outbound cũ bị bỏ.

Giới hạn đã biết: phòng bị đổi trực tiếp trên HotelOps khiến lệnh của Simulator bị từ chối; booking giữ nguyên và chỉ được cảnh báo. HotelOps không có giá, tên khách sạn, tòa nhà, yêu cầu hỗ trợ khách. Khóa đi qua HTTP loopback khi chạy cục bộ; ngoài máy cục bộ phải dùng HTTPS.

## 11. Adversarial Quality Pass

### 11.1 Pre-mortem

| # | Failure scenario | Impact | Disposition |
| :--- | :--- | :--- | :--- |
| P-01 | Người vận hành bấm trả phòng hai lần do mạng chậm | Hai sự kiện, hai cleaning task, turnover nhảy hai bậc | **Clarified rule**: REQ-029 idempotent theo trạng thái booking; REQ-068 idempotent theo `eventId` |
| P-02 | HotelOps gửi lại trạng thái cũ sau khi đã gửi `READY` | Phòng bị đẩy về `DIRTY` sau khi đã sạch | **Clarified rule**: REQ-057 từ chối `turnoverNo` nhỏ hơn |
| P-03 | Simulator tự đánh dấu `READY` khi thấy dữ liệu cleaning hoàn tất | Phòng chưa nghiệm thu vẫn nhận khách | **Clarified rule**: REQ-061 và REQ-059 chặn |
| P-04 | Phòng bị block nhưng vẫn nhận khách do chỉ kiểm tra `roomStatus` | Khách vào phòng không an toàn | **Clarified rule**: REQ-017 kiểm tra `isBlocked` độc lập |
| P-05 | Reset trong Integrated Mode tạo lại phòng `READY` | Bỏ qua kiểm tra sẵn sàng | **Clarified rule**: REQ-085 |
| P-06 | Reservation tương lai đặt phòng về `RESERVED` | Phòng đang trống bị khóa sai | **Approved assumption**: AS-02, REQ-013; v1.0.3 bổ sung REQ-086, REQ-087, REQ-092 |
| P-07 | Hai hệ thống đếm turnover lệch nhau | Stale check từ chối nhầm hoặc bỏ sót | **Approved assumption**: AS-01, REQ-057; ghi nhận rủi ro còn lại RR-02 |
| P-08 | API key lọt vào log hoặc JSON hiển thị | Lộ bí mật tích hợp | **Clarified rule**: NFR-007, REQ-063 |

### 11.2 Domain walkthrough

| Khía cạnh | Kết quả | Disposition |
| :--- | :--- | :--- |
| Normal flow | Đặt → nhận → trả → bẩn → làm sạch → nghiệm thu → `READY` → nhận khách mới | Được mô tả đủ bởi FR-02, FR-03, FR-05, FR-09, FR-10 |
| Error flow | Phòng không đủ điều kiện, lỗi kết nối, lỗi validation, lỗi trùng | §6 và các REQ `Unwanted` |
| Boundary / state transition | Chỉ chấp nhận chuyển trạng thái trong tập đã xác minh | §5.1; không thêm giá trị |
| Actor / authorization | Một vai trò vận hành; API key cho hệ thống ngoài | §2, REQ-054, REQ-063; rủi ro RR-01 |
| Duplicate / concurrency | Idempotent theo `eventId` và theo trạng thái; ràng buộc overlap | REQ-010, REQ-020, REQ-029, REQ-039, REQ-056, REQ-068, NFR-005, NFR-006 |
| Data lifecycle | Reset chỉ tác động database Simulator; không gửi lệnh xóa sang HotelOps | REQ-081..REQ-085, NFR-009 |

### 11.3 Rủi ro còn lại

| ID | Rủi ro | Mức | Biện pháp |
| :--- | :--- | :--- | :--- |
| RR-01 | MVP không có xác thực người dùng Simulator | Trung bình | Chỉ chạy cục bộ; bổ sung xác thực trước khi mở truy cập mạng |
| RR-02 | Hai hệ thống có thể lệch `turnover_no` | Trung bình | Theo dõi qua cảnh báo kết nối HotelOps và log backend; xử lý khi phát sinh lệch thực tế |
| RR-03 | Integration Contract chưa được HotelOps chấp thuận | Cao | Chặn mọi AC `[IN]`; cần Human và phía HotelOps phê duyệt trước khi triển khai thật |
| RR-04 | Chưa có exact verification command | Trung bình | Chặn `/sdd-plan`; bổ sung sau khi scaffold solution |
| RR-05 | Business rule Housekeeping chỉ mô phỏng ở mức điều kiện đầu vào | Thấp | Ghi rõ trong §9; không sao chép nghiệp vụ HotelOps |
| RR-06 | `MAINTENANCE` và `sourceRoomCondition` không có trong mô hình HotelOps hiện tại | Cao | H-07, H-08 PROPOSED; AC [IN] liên quan giữ BLOCKED tới khi HotelOps chấp thuận |
| RR-07 | Migration dữ liệu `AVAILABLE` → `DIRTY` không đảo ngược tự động | Trung bình | Backup bắt buộc trước migration; rollback bằng restore (§5.4) |
| RR-08 | Client cũ gọi chuyển phòng không có `sourceRoomCondition` bị từ chối 400 | Thấp | Breaking change có chủ ý (HD-02 Q3); frontend cập nhật cùng phiên bản |
| RR-09 | Client cũ tạo reservation/walk-in chỉ với `guestCount`, không có điện thoại/`adultCount` bị từ chối 400 | Thấp | Breaking change có chủ ý (AS-15); frontend, test và E2E cập nhật cùng phiên bản |
| RR-10 | Dữ liệu cá nhân (giấy tờ, điện thoại, email) lưu rõ trong database cục bộ | Trung bình | Chỉ chạy cục bộ (RR-01); không log, không gửi HotelOps, che một phần trên giao diện; chỉ dùng dữ liệu giả cho test và ảnh chụp |
| RR-11 | Migration thêm cột vào bảng có dữ liệu thật | Trung bình | Diễn tập trên DB cô lập, Human Migration Gate, backup `COPY_ONLY` + `CHECKSUM`, rollback bằng restore (§5.7) |
| RR-12 | HotelOps không biết `housekeepingStep`; inbound `roomStatus ≠ MAINTENANCE` kèm `hasOpenIssue = true` làm Simulator mất nghĩa vụ bảo trì (BL-01) | Trung bình | Ghi nhận giới hạn §5.9; không sửa contract; chờ Human quyết định nếu cần biểu diễn đầy đủ |
| RR-13 | Có nhiều đường đổi `Room.Status` nên dễ để `housekeepingStep` sai | Trung bình | REQ-145, AC-103 kiểm tra từng đường; test bất biến |
| RR-14 | API mô phỏng cũ từ `MAINTENANCE` bị thu hẹp (AS-24) có thể làm client cũ nhận 400/422 | Thấp | Thay đổi có chủ ý để không có đường bỏ qua; frontend cập nhật cùng đợt C |
| RR-15 | Hai migration mới (đợt C, D) trên `BookingSimulatorDB` | Trung bình | Human Migration Gate riêng, backup, diễn tập, rollback bằng restore (§5.8) |

---

## 12. Feature Lock

- **Locked scope**: hai màn hình chính (Room Board, Bookings) cùng Settings/Reset; năm sự kiện nghiệp vụ Reservation, Check-in, Walk-in, Check-out, Room Move, Cancellation; trao đổi hai chiều REST với HotelOps; hai chế độ Standalone và Integrated; reset dữ liệu mô phỏng.
- **Locked scope bổ sung v2.0.0**: trạng thái `MAINTENANCE`, bỏ `AVAILABLE`, Room Move bốn nhánh `sourceRoomCondition`, payload schema `1.1`; không thêm màn hình.
- **Locked scope bổ sung v3.0.0**: thông tin khách, kênh đặt phòng, số người lớn/trẻ em, giờ dự kiến, tài chính mô phỏng (đơn giá theo cấu hình, tổng dự kiến, cọc), giấy tờ bắt buộc khi nhận phòng và walk-in, truy vấn phòng khả dụng, popup Reservation/Walk-in và chi tiết booking theo nhóm; không thêm màn hình, không thêm bảng, không đổi payload tích hợp.
- **Locked scope bổ sung v3.1.0**: vệ sinh và bảo trì độc lập qua một trường nullable `housekeepingStep` (giữ tám trạng thái), popup hoàn thành bảo trì, thu gọn nhãn, lý do chuyển phòng nhanh, yêu cầu hỗ trợ khách cục bộ Standalone; không thêm màn hình hay sidebar; không đổi payload tích hợp; không phục hồi mô hình bốn chiều của v4.
- **Locked scope bổ sung v3.2.0**: chi tiết booking là trang riêng `/bookings/:bookingCode` (không còn ngăn trượt), bốn lựa chọn tình trạng phòng nguồn khi Room Move, thanh bên thu gọn được; chỉ giao diện, không đổi API, payload, database hay integration contract. Đây là mở rộng có chủ ý của "ba màn hình chính": thêm route chi tiết booking, không thêm menu.
- **Đợt giao hàng v3.1.0** (mỗi đợt dừng tại Human Checkpoint để Project Owner nghiệm thu trên trình duyệt trước khi sang đợt sau; PLAN/TASKS chưa cập nhật):

  | Đợt | Phạm vi | REQ | Database | Human Checkpoint |
  | :--- | :--- | :--- | :--- | :--- |
  | A | Thu gọn nhãn giao diện | REQ-160..REQ-163 | không | Nghiệm thu AC-092, AC-093 |
  | B | Tình trạng phòng nguồn bốn lựa chọn, trang chi tiết booking, thanh bên thu gọn | REQ-166, REQ-167, REQ-182..REQ-184 | không | Nghiệm thu AC-094, AC-095, AC-118..AC-120 |
  | C | Vệ sinh và bảo trì độc lập | REQ-144..REQ-159, REQ-164, REQ-165 | thêm 1 trường nullable (Gate) | Nghiệm thu AC-096..AC-108 |
  | D | Yêu cầu hỗ trợ khách | REQ-168..REQ-181 | thêm 1 bảng (Gate) | Nghiệm thu AC-109..AC-117 |

- **Locked scope bổ sung v3.3.0**: tích hợp qua API thực tế của HotelOps (FR-18), đồng bộ Master Data và trạng thái theo ID, polling, lịch sử thao tác, migration additive nullable (chờ Human Migration Gate); Standalone giữ đầy đủ chức năng; không sửa HotelOps; không thêm màn hình.
- **Locked scope bổ sung v4.0.0**: xác thực hệ thống bằng API Key thay tài khoản và ca lễ tân; được sửa backend HotelOps ở mức tối thiểu cho API tích hợp PMS (thay giới hạn "không sửa HotelOps" của v3.3.0); không đổi schema HotelOps; không thêm màn hình đăng nhập.
- **Deferred work**: Early Check-in, Extend Stay, Stay-over, No-show, Do Not Disturb, tích hợp Guest Request với HotelOps (BL-02), biểu diễn đầy đủ bảo trì còn mở trong contract (BL-01), room move cho booking `RESERVED`, quản lý room issue và room block, tạo Cleaning Task và phân công, xác thực nhiều người dùng, maintenance task/checklist/tài sản/nhân sự, tự gửi sự kiện `PENDING` của Standalone (I-06).
- **Known Issues (không sửa trong v2.0.0)**: I-06, I-08, I-15, I-16, I-17 (`sourceTurnoverNo` chưa lưu trong lịch sử), I-29 deferred theo brief; các mục I-03..I-05, I-07, I-09..I-11, I-13, I-14, I-18..I-23, I-27 giữ là Known Issue trong `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` §11. I-01, I-02 được giải quyết bằng việc bỏ `AVAILABLE`; I-10 được hợp thức hóa bởi §5.5; I-12 bởi REQ-042; I-24, I-25, I-26, I-28 bởi REQ-099, REQ-113, REQ-112, REQ-106.
- **Change path**: `/sdd-update --feature=booking-simulator --artifact=spec --bump=<patch|minor|major> --reason="..."`
- **Lock boundary**: chỉ khóa phạm vi feature này. Không khóa công việc khác của dự án.

---

## 13. Changelog

| Version | Ngày | Thay đổi |
| :--- | :--- | :--- |
| `1.0.0` | 2026-12-05 | Bản Spec đầu tiên từ `CONTEXT.md` đã APPROVED. 85 functional requirement, 16 NFR, 38 acceptance criteria, 14 clarification disposition, 5 approved assumption, 5 residual risk |
| `1.0.1` | 2026-12-05 | Lint pass: chuyển REQ-069, REQ-070, REQ-071 từ `Optional` (`WHERE`) sang `State-driven` (`WHILE`) vì chế độ `STANDALONE`/`INTEGRATED` là trạng thái runtime, không phải feature-inclusion. Bổ sung pattern EARS còn thiếu. Không đổi hành vi, không đổi số hiệu requirement |
| `1.0.2` | 2026-12-05 | Scope control: đổi tên màn hình "Housekeeping Data" thành "Integration Data" (FR-13, Feature Lock, traceability, Actor, RR-02) để không ngụ ý Simulator có module Housekeeping; thay "bản ghi dữ liệu Housekeeping" bằng "bản ghi trao đổi" tại REQ-019, REQ-027, REQ-037 và AC-015, AC-016, AC-028, loại bản ghi trùng lặp không có nghiệp vụ riêng; REQ-043 và AC-010 phát biểu lại bằng hành vi kiểm chứng được (cancellation không chuyển phòng sang `DIRTY`). Không thêm hoặc xóa requirement, không đổi số hiệu REQ/AC, không đổi phạm vi nghiệp vụ |
| `1.0.3` | 2026-12-06 | Post-implementation fix theo Human Decision HD-01 (brief review 2026-12-06): giải quyết mâu thuẫn reservation/check-in. Sửa REQ-013, REQ-015, REQ-016, REQ-022, REQ-042, REQ-043, REQ-055, REQ-085, NFR-011; thêm REQ-086..REQ-097 và NFR-017; sửa AC-005, AC-006, AC-014, AC-035..AC-038; thêm AC-039..AC-053; thêm mã lỗi `CHECK_IN_DATE_INVALID`, `ROOM_STATE_CONFLICT`, `STALE_EVENT`, `RESET_NOT_ALLOWED`, `CONCURRENCY_CONFLICT`; bổ sung phản hồi inbound §10.3; thêm Early Check-in vào Deferred work. Không thêm màn hình, không đổi technology stack, không đổi shape payload §10. AS-06..AS-10 là đề xuất chờ Human xác nhận |
| `3.0.0` | 2026-12-06 | **Breaking.** Booking Information Enhancement: đảo ngược REQ-014 và §1.3 (cho phép tài chính mô phỏng tối thiểu); thêm thông tin khách, `bookingChannel`, `adultCount`/`childCount`, giờ dự kiến, đơn giá theo cấu hình, tổng dự kiến, tiền cọc mô phỏng, `actualCheckInAt`; giấy tờ bắt buộc cho walk-in và mọi đường nhận phòng; truy vấn phòng khả dụng; xử lý booking cũ không dữ liệu giả; payload tích hợp không đổi. Sửa REQ-008, REQ-012, REQ-014, REQ-015, REQ-021, REQ-045, REQ-049, REQ-099; thêm REQ-117..REQ-143, NFR-018, NFR-019; thêm AC-073..AC-091; thêm mã lỗi `GUEST_ID_REQUIRED`, `ROOM_RATE_NOT_CONFIGURED`; thêm §5.6, §5.7, HD-04, C-33..C-45, AS-12..AS-18, RR-09..RR-11. Tổng: 143 REQ, 19 NFR, 91 AC. Không thêm màn hình, không đổi stack. HD-04 do Human cung cấp |
| `3.0.1` | 2026-12-06 | Patch theo HD-06: nhận phòng cho booking cũ có thể bổ sung số điện thoại còn thiếu cùng giấy tờ (REQ-131, REQ-132, REQ-136, AC-082, AC-084). Không thêm REQ/AC, không đổi schema, payload hay mã lỗi |
| `2.0.0` | 2026-12-06 | **Breaking.** Bỏ `AVAILABLE`, thêm `MAINTENANCE` (tám trạng thái); migration `AVAILABLE` → `DIRTY` có backup; Room Move bốn nhánh `sourceRoomCondition` bắt buộc; payload outbound `schemaVersion = "1.1"` thêm `sourceRoomCondition`, `reason`; inbound nhận `"1.0"`/`"1.1"` và `MAINTENANCE`; I-12 hủy reservation giữ phòng bị block; ghi HD-03 (AS-11 approved, điều kiện migration/simulation, làm rõ I-12 và payload). Sửa REQ-016, REQ-022, REQ-031, REQ-033, REQ-035, REQ-038, REQ-042, REQ-070, REQ-089, REQ-096; thêm REQ-098..REQ-116; sửa AC-006, AC-011, AC-041, AC-046, AC-051; thêm AC-054..AC-072; thêm §5.4, §5.5, H-07, H-08, RR-06..RR-08. Tổng: 116 REQ, 17 NFR, 72 AC. Không thêm màn hình, không đổi stack. HD-02, HD-03 do Human cung cấp |
| `3.1.0` | 2026-12-06 | **Minor (additive trên v3.0.1).** Vệ sinh và bảo trì độc lập qua trường nullable `housekeepingStep` (FR-14b, REQ-144..REQ-159, §5.5, §5.9); nhãn giao diện và lý do chuyển phòng nhanh (FR-14c, REQ-160..REQ-167); yêu cầu hỗ trợ khách cục bộ Standalone (FR-16, REQ-168..REQ-181, thực thể `GuestRequest`). Sửa REQ-107, REQ-115, AC-058, AC-072, §8, §12; thêm mã lỗi `GUEST_REQUEST_NOT_FOUND`, `GUEST_REQUEST_STATE_INVALID`; thêm §5.8, §5.9, §10.5, HD-v31-01..08, AS-19..AS-28, BL-01, BL-02, RR-12..RR-15, AC-092..AC-117. Tổng: 181 REQ, 19 NFR, 117 AC. Contract tích hợp, tám trạng thái, endpoint và payload hiện có không đổi; không phục hồi v4. Hai migration (đợt C, D) chờ Human Migration Gate riêng |

| `3.2.0` | 2026-12-07 | **Minor (additive giao diện trên v3.1.0).** Theo yêu cầu Human: chi tiết booking thành trang riêng hai cột (REQ-182, sửa REQ-045, REQ-178); Room Move còn bốn lựa chọn tình trạng phòng nguồn thay ô tick lý do nhanh (viết lại REQ-166, REQ-167; sửa REQ-161, AC-092, AC-094, AC-095); thanh bên thu gọn được (REQ-183, REQ-184). Thêm HD-v32-01..03, FR-17, AC-118..AC-120. Tổng: 184 REQ, 19 NFR, 120 AC. Không đổi API, payload, database, integration contract; không cần migration |
| `3.3.0` | 2026-12-07 | **Tích hợp HotelOps (HD-v33).** Thay contract đề xuất bằng API thực tế `/api/v2` (§10.6): thêm FR-18 (REQ-185..REQ-198), AC-121..AC-133; viết lại REQ-062, 063, 065, 067, 071, 077, 078; bỏ gửi lại từng bản ghi outbound; thêm polling, lịch sử thao tác, migration additive. Tổng: 198 REQ, 19 NFR, 133 AC |
| `3.3.1` | 2026-12-07 | Bổ sung REQ-189 theo kết quả kiểm thử hai chiều thật: reservation vào phòng chưa sẵn sàng chỉ lưu cục bộ; từ chối trả/chuyển phòng khi HotelOps đã trả phòng đó sau lần booking vào ở. Agent bổ sung, chờ Human xác nhận tại post-code review |
| `3.4.0` | 2026-12-07 | Thêm REQ-199, AC-134: đóng booking cục bộ khi HotelOps đã trả phòng (Human đưa vào điều kiện Migration Gate); quy tắc chi tiết do Agent đề xuất, chờ Human xác nhận tại post-code review. Tổng: 199 REQ, 19 NFR, 134 AC |
| `3.5.0` | 2026-12-07 | Theo REVISE nghiệm thu của Human: mặc định `INTEGRATED` khi đã cấu hình kết nối (REQ-200), không báo thành công khi HotelOps chưa xác nhận (REQ-201), bỏ màn hình Integration Data (REQ-075, 076, 079, 080, 193, AC-028), thêm AC-135..AC-137. Không đổi API, database hay contract HotelOps. Tổng: 201 REQ, 19 NFR, 137 AC |
| `4.0.0` | 2026-12-07 | **Breaking (tích hợp).** Theo quyết định kiến trúc của Human: thay đăng nhập tài khoản lễ tân và kiểm tra ca bằng API Key hệ thống và API `/api/v2/pms` (viết lại §10.6, REQ-063, 187, 188, 189, 193, 199, 200, AC-124, AC-135); thêm REQ-202, AC-138..AC-141. Cấu hình tài khoản cũ bị bỏ. Không đổi database hay schema hai bên. Tổng: 202 REQ, 19 NFR, 141 AC |

---

## Change Impact Record

**v3.3.0 (2026-12-07)**

- Changed intent, requirement, architecture, or task assumption: HotelOps là hệ thống chủ đạo; Simulator gọi API thực tế thay contract đề xuất (§10.6, FR-18). Bump `minor` theo phạm vi Human đã duyệt, dù bỏ endpoint gửi lại từng bản ghi (client duy nhất là giao diện của chính Simulator, cập nhật cùng lượt).
- Feature Lock boundary affected: thêm tích hợp qua API thực tế và polling; Standalone không đổi.
- Material state-change classification: DB schema (cột nullable, bảng thao tác), public API nội bộ, business-data mutation trên HotelOps (chỉ database cô lập cho tới khi Human cho phép), cấu hình bí mật.
- Downstream artifacts invalidated: `PLAN.md`, `TASKS.md`, adapter outbound cũ và test gửi lại, `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md`.
- Required trace, test, and sync actions: build và test backend, typecheck/lint/test/build/E2E frontend, kiểm thử hai chiều trên database cô lập, `/sdd-trace`, `/sdd-sync`.
- Review follow-up: Human Migration Gate trước khi đổi `BookingSimulatorDB`; Human cho phép trước khi ghi lên database HotelOps dev.

**v3.2.0**

- Changed intent, requirement, architecture, or task assumption: giao diện theo yêu cầu Human 2026-12-07 — (1) chi tiết booking là trang riêng `/bookings/:bookingCode` hai cột thay ngăn trượt (REQ-182; sửa REQ-045, REQ-178); (2) tình trạng phòng nguồn Room Move còn bốn lựa chọn, thay ô tick lý do nhanh và nhãn "Cần vệ sinh lại" (REQ-166, REQ-167, REQ-161); (3) thanh bên thu gọn được (REQ-183). Không đổi actor, stack, tám trạng thái, API, payload, integration contract hay database.
- Feature Lock boundary affected: mở rộng giao diện có kiểm soát trong §12 (thêm route chi tiết booking, không thêm menu); không đổi deferred work, BL-01, BL-02.
- Material state-change classification: UI contract (route, bố cục, nhãn, bốn lựa chọn, thanh bên). Không có DB schema, public API, room state transition hay business-data mutation mới.
- Downstream artifacts invalidated: `PLAN.md` §18 (cập nhật cùng lượt này), `TASKS.md` (T059, T060 và Execution Record A2 đã phản ánh); code đã triển khai trước SPEC theo yêu cầu Human: `BookingDetailPage.tsx`, `BookingDetailDrawer.tsx` (nay là thân trang), `BookingsPage.tsx`, `RoomBoardPage.tsx`, `App.tsx`, `AppLayout.tsx`, `labels.ts`; test `BookingDetailDrawer.test.ts`, E2E `booking-information.spec.ts`, `room-turnover-loop.spec.ts`; `@ears` REQ-166, REQ-167, REQ-182..REQ-184; `docs/BOOKING_SIMULATOR_BUSINESS_LOGIC.md` (nhãn và trang chi tiết).
- Required trace, test, and sync actions: `npm run typecheck`, `npm run lint`, `npm run test`, `npm run build`, `npm run test:e2e` (DB cô lập) tại `web/`; `/sdd-trace --feature=booking-simulator`; `/sdd-sync`. E2E hiện phủ AC-094, AC-095 một phần và AC-118; AC-119, AC-120 (bố cục hai cột, thanh bên) chưa có test tự động — cần bổ sung hoặc Human nghiệm thu thủ công.
- Review follow-up: Human Final Review của `tranc (Project Owner)` cho SPEC v3.2.0; code giao diện đã chạy trước review theo yêu cầu trực tiếp của Human, nên post-code review của đợt B gộp vào bước này; không bắt đầu đợt C/D.

**Giả định ghi nhận (Clarification-First, chưa có xác nhận riêng):** AS-29 — bump là `minor` (thêm hành vi giao diện tương thích ngược), không phải `patch`; AS-30 — nhãn lý do nhanh dùng đúng chữ Human gửi "Khách thấy phòng không sạch" (v3.1.0 ghi "cảm thấy"); AS-31 — `INSPECTION_REQUIRED` bỏ khỏi giao diện nhưng API giữ nguyên để tương thích; AS-32 — lịch sử Room Move cũ vẫn hiển thị nhãn "Cần kiểm tra" cho giá trị `INSPECTION_REQUIRED`.

---

## 14. AI Agent Recommendation

### Scope

`SPEC.md` v4.0.0: xác thực hệ thống giữa hai backend (FR-18, §10.6).

### Recommendation

Spec ghi lại quyết định kiến trúc Human đưa ra ngày 2026-12-07. Câu chữ của v4.0.0 chưa được Human đọc lại; nghiệm thu cuối nằm ở post-code review.

### Evidence

Kiểm thử trên cặp database cô lập và bộ test hai repository; số liệu ghi trong `TASKS.md` và post-code review.

### Risks and assumptions

Ai có khóa thì thao tác được trạng thái lưu trú của mọi chi nhánh; HTTP loopback không mã hóa khóa; giá phòng là giả định; `RoomCode` trùng giữa chi nhánh.

### Alternatives considered

| Phương án | Lý do không chọn |
| :--- | :--- |
| Giữ tài khoản lễ tân và ca (v3.x) | Human loại bỏ: kết nối phụ thuộc người trực |
| Tạo tài khoản dịch vụ giả làm nhân viên | Mạo danh nhân viên, cần ca giả |
| Tự retry lệnh ghi | Có thể tạo thao tác trùng |

### Required human decision

Chấp nhận kết quả ở post-code review.

---

## 15. Human Final Review

- **Status**: APPROVED (phạm vi)
- **Decision**: Quyết định của Human, trích nguyên văn: "Tôi thay đổi và chốt lại kiến trúc tích hợp chính thức giữa hai hệ thống." và "Cập nhật SPEC/PLAN/TASKS theo quyết định mới và triển khai code trực tiếp, không tạo nhiều vòng duyệt tài liệu." Không bao gồm nghiệm thu kết quả triển khai.
- **Reviewer**: tranc (Project Owner)
- **Reviewed at**: 2026-12-07
- **Follow-up**: Kiểm thử trên database cô lập trước; không reset database, không đổi dữ liệu HotelOps dev, không migration database thật khi chưa được duyệt, không commit hoặc push
- **Lịch sử**: phạm vi v3.3.0 APPROVED 2026-12-07 (chưa gồm Migration Gate). v3.2.0 APPROVED lúc 2026-12-07T12:39:27+07:00 (AS-29..AS-32). v3.0.1 (patch HD-06) và v3.0.0 được `tranc (Project Owner)` APPROVED lúc 2026-12-06T10:30:00+07:00 (bản chụp v3.0.1 ở `history/SPEC-v3.0.1.md`); v2.0.0 APPROVED lúc 2026-12-06T08:57:44+07:00; v1.0.3 APPROVED lúc 2026-12-06T02:10:12+07:00; v1.0.2 APPROVED lúc 2026-12-05T23:28:32+07:00. Các bản duyệt đó không áp dụng cho v3.2.0. v3.1.0 APPROVED lúc 2026-12-06T19:19:18+07:00 (bản chụp ở `history/SPEC-v3.1.0-approved.md`).
