# CONTEXT — booking-simulator

# Version: 1.0.0
# Status: DRAFT
# Feature: booking-simulator
# Last-Updated: 2026-12-05
# Owner: Human project owner (`Project Ownership: solo`)

> Artifact này là **Context Phase 0**. Nó chốt bài toán, phạm vi, glossary, state và data contract của feature
> `booking-simulator` để `/sdd-spec` có thể viết requirement mà không phải đọc lại Report.
> Nó **không** chọn technology stack, **không** thiết kế database và **không** viết implementation.

---

## 0. Governance và phạm vi phân tích

### 0.1 Architecture Profile preflight

Đọc và tuân thủ `.sdd/architecture-profile.md` (Version 1.0.0):

| Mối quan tâm | Giá trị | Status |
| :--- | :--- | :--- |
| Ngôn ngữ / Runtime / Kiến trúc | TypeScript + Node.js + Clean Architecture | APPROVED (core-only baseline) |
| HTTP framework / DB / ORM / Validation / Test command / Build-lint | Chưa chọn | **BLOCKED** |

Kết luận preflight: `CONTEXT.md` được phép tạo với core-only baseline. Không có binding nào được resolve trong artifact này.
`PLAN.md`, `TASKS.md`, `/add-execute` và `/sdd-layer-edit` **chưa eligible** cho tới khi Human chọn binding và exact command.

**Không áp dụng stack của HotelOps cho feature này.** Report 2 §I.2 và Report 4 §I.1 chốt C# / ASP.NET Core Web API / React + TypeScript / SQL Server **cho hệ thống HotelOps**. Đó là evidence về hệ thống đích, không phải lựa chọn technology cho Booking Simulator. Feature này giữ binding `BLOCKED`.

### 0.2 Phân loại nguồn

| Loại nguồn | File | Vai trò |
| :--- | :--- | :--- |
| Report nghiệp vụ | `docs/Report-1_Project_Introdution.docx` | Scope, stakeholder, feature list, exclusion |
| Report nghiệp vụ | `docs/Report-2_Project_Management_Plan_.docx` | Assumption, constraint, stack của HotelOps |
| Report nghiệp vụ | `docs/Report-3_Software Requirement Specification.docx` | **Nguồn chính**: actor, UC, GBR, status, field |
| Report nghiệp vụ | `docs/Report-4_Software Design Specification.docx` | Schema, enum, API endpoint, ERD |
| Tài liệu SDDADD | `docs/sdd-add-*.md`, `docs/testing-*.md`, `docs/test-case-governance.md`, `docs/architecture-profile-guide.md`, `docs/multi-agent-orchestration-guide.md` | **Không đọc lại** — không phải nguồn nghiệp vụ |

### 0.3 Nhãn xác minh dùng trong artifact này

| Nhãn | Nghĩa |
| :--- | :--- |
| **VERIFIED** | Report quy định rõ; có trích dẫn section/UC/GBR/bảng |
| **INFERRED** | Suy luận có căn cứ từ nhiều chỗ trong Report, không phát biểu nguyên văn |
| **PROPOSED** | Đề xuất cho Booking Simulator, **chưa** phải yêu cầu nghiệp vụ đã xác minh |
| **UNKNOWN** | Report không quy định |
| **CONFLICT** | Mâu thuẫn giữa các Report |

---

## 1. Intent Packet

- **WHAT**: Một ứng dụng web độc lập, nhẹ, giả lập các sự kiện đặt phòng và lưu trú của một khách sạn (giữ chỗ, nhận phòng, trả phòng, chuyển phòng, hủy giữ chỗ) trên một tập phòng, chi nhánh và loại phòng có sẵn, và tạo ra dữ liệu đầu vào đủ để module Housekeeping của HotelOps khởi tạo và vận hành vòng dọn phòng — kiểm tra — sẵn sàng.
- **WHY**: HotelOps hiện chỉ nhận trạng thái phòng bằng thao tác tay của lễ tân và **không** có dữ liệu đặt phòng, khách hay lưu trú (Report 3, UC-145: "HotelOps does not manage guest, booking or payment data"). Vì vậy không có nguồn sự kiện lưu trú nào để kiểm thử, trình diễn hay làm đầy dữ liệu cho Housekeeping. Simulator lấp đúng khoảng trống đó mà không phải xây một PMS thương mại.
- **Definition of Done** (kiểm chứng được):
  1. Có thể tạo và huỷ giữ chỗ trên một phòng đang sẵn sàng; trạng thái phòng đích thay đổi đúng như ma trận ở §7.
  2. Có thể nhận phòng và trả phòng; trả phòng làm phòng chuyển sang "cần dọn" và tăng số lượt luân chuyển (turnover).
  3. Có thể chuyển phòng đang ở sang một phòng sẵn sàng khác; phòng nguồn đang ở chuyển sang "cần dọn", phòng nguồn đang giữ chỗ trở về sẵn sàng.
  4. Mỗi thao tác để lại một bản ghi sự kiện phòng có: phòng, hành động, trạng thái trước/sau, thời điểm, actor.
  5. Với mỗi sự kiện, hệ thống xác định đúng **có hay không** kích hoạt Housekeeping, và nếu có thì loại công việc dọn phòng tương ứng.
  6. Dữ liệu đầu ra đủ để HotelOps tạo được một Cleaning Task hợp lệ theo §10, hoặc — nếu Human chọn hướng khác — đủ để đối chiếu thủ công.
- **Boundaries** (trong phạm vi): dữ liệu phòng/chi nhánh/loại phòng phục vụ giả lập; sự kiện giữ chỗ, nhận phòng, trả phòng, chuyển phòng, huỷ giữ chỗ; dấu vết sự kiện và lịch sử luân chuyển; xuất dữ liệu cho Housekeeping; giao diện web để điều khiển kịch bản giả lập.
- **Exclusions** (ngoài phạm vi): giá phòng, doanh thu, thanh toán, kênh OTA, CRM khách, loyalty, POS, kế toán, HRM/lương, quản lý kho vật tư đầy đủ, ứng dụng mobile native, AI dự báo. Cũng **không** bao gồm việc tự động hoá nghiệp vụ dọn phòng của HotelOps — đó là hệ thống đích.
- **Decision owner**: Human project owner (`solo`). Các quyết định còn treo ở §15 thuộc thẩm quyền của Human này.

---

## 2. Report Inventory

### 2.1 Kiểm kê

| # | File | Kích thước | Định dạng | Trạng thái đọc |
| :--- | :--- | ---: | :--- | :--- |
| R1 | `Report-1_Project_Introdution.docx` | 53.498 B | DOCX | **Đọc đầy đủ** phần văn bản + bảng |
| R2 | `Report-2_Project_Management_Plan_.docx` | 111.957 B | DOCX | **Đọc đầy đủ** phần văn bản + bảng |
| R3 | `Report-3_Software Requirement Specification.docx` | 8.982.929 B | DOCX | **Đọc đầy đủ** phần văn bản + bảng; **58 hình** không đọc được nội dung |
| R4 | `Report-4_Software Design Specification.docx` | 6.192.028 B | DOCX | **Đọc đầy đủ** phần văn bản + bảng; **72 hình** không đọc được nội dung |
| — | `Report-5` (Test Plan), `Report-6` (User Guide), `Report-7` (Final) | — | — | **Không có trong `docs/`** |

Tổng: **4 Report nghiệp vụ**, **4 đọc đầy đủ phần văn bản**.

### 2.2 Nội dung không đọc được

Các hình là ảnh nhúng, không có text layer. Đã ghi nhận vị trí bằng placeholder `[[IMAGE_OR_DIAGRAM #n]]`. Phần lớn nội dung hình có bản thay thế bằng văn bản/bảng ngay cạnh, nhưng **một số thì không**:

| Report | Hình | Nội dung không đọc được | Mức ảnh hưởng |
| :--- | :--- | :--- | :--- |
| R3 | #2 | Context Diagram | Thấp — actor đã có ở bảng §4.1 |
| R3 | #3–#8 | 6 sơ đồ luồng nghiệp vụ BF-01..BF-06 | Thấp — mỗi BF có trigger/end condition bằng văn bản |
| R3 | #9 | ERD khái niệm | Thấp — bảng Entity Descriptions thay thế |
| R3 | #10–#18 | 9 sơ đồ Use Case theo actor | Thấp — bảng UC thay thế |
| R3 | #33–#37 và sau đó | Layout màn hình (Room Readiness Board, Cleaning Task List/Detail, Inspection Queue/Room Inspection…) | Trung bình — mô tả field bằng bảng đã có, bố cục hình ảnh không cần cho Context |
| R4 | #1–#3 | Kiến trúc tổng thể, package diagram, DB overview | Thấp — có bảng mô tả thành phần |
| R4 | #4–#13 | 10 ERD | Thấp — 49 bảng đã có mô tả cột đầy đủ ở §3.1–§3.49 |
| R4 | #14–#70 | **~57 class/sequence diagram của 6 controller + 2 background worker** | **Cao** — xem ghi chú dưới |

**Ghi chú quan trọng**: Request DTO / response DTO chi tiết của từng endpoint chỉ tồn tại trong các sequence diagram dạng ảnh. Văn bản Report 4 chỉ ghi tên endpoint và tên method. Vì vậy §11 chỉ xác định được **hình dạng lời gọi ở mức endpoint**, không xác định được **schema request body**. Đây là gap thực, không phải thiếu sót phân tích.

### 2.3 Khiếm khuyết tài liệu phát hiện được

**D-01 — Phụ lục V.3 của Report 3 bị thiếu nội dung (VERIFIED).**
Mục lục liệt kê `V.3 Other Requirements` gồm 3.1 Common Exception Flows, 3.2 System Parameters, **3.3 Status Catalog**, **3.4 Status Transitions**, 3.5 KPI and Report Catalog, 3.6 Scheduled Processing, 3.7 Implementation Status. Trong body, Report 3 kết thúc ngay sau heading `3. Other Requirements` và **không còn nội dung nào**. Đã xác minh trực tiếp trên `word/document.xml`: 0 text node sau heading cuối.

Hệ quả: **bảng Status Catalog và Status Transitions — nguồn chuẩn cho state machine — không tồn tại trong tài liệu**. Nhiều GBR và bảng Permission Matrix còn dẫn chiếu tới `V.3.7`. Ma trận ở §7 vì vậy được dựng lại từ Entity Description + UC flow + GBR + CHECK constraint của schema, và các ô không suy ra được đánh **INFERRED**.

---

## 3. System Context

### 3.1 Hệ thống đích — HotelOps

| Thuộc tính | Giá trị | Nguồn |
| :--- | :--- | :--- |
| Tên | HotelOps — Integrated Operations Management System for Duc Vuong Hotel | R1 §I.1 |
| Loại | Responsive web application, internal back-office | R1 §I.1 |
| Bối cảnh khách hàng | Đức Vượng Hotel, TP.HCM, 2 chi nhánh (>65 phòng) | R1 §II |
| Hiện trạng | Vận hành nội bộ bằng Excel + trao đổi tay, **không** có PMS | R1 §II.1 |
| Phạm vi | 15 feature (FE-01..FE-15), back-office | R1 §V.1 |
| Stack (của HotelOps) | C# / ASP.NET Core Web API / React + TypeScript / SQL Server | R2 §I.2; R4 §I.1 |
| Phiên bản schema | 3.0.0 — 49 bảng, 6 view | R4 §I.1, §I.3 |
| Số endpoint | 128 trên 16 controller, prefix `/api/v2` | R4 §I.1 |

### 3.2 Ranh giới và điểm nối với Booking Simulator

```text
┌───────────────────────┐        ┌────────────────────────────────────────┐
│  Booking Simulator    │        │  HotelOps (hệ thống đích)               │
│  (feature này)        │        │                                        │
│                       │        │  FE-03 Room Operations                  │
│  - phòng/chi nhánh    │  ???   │   rooms.operational_status               │
│  - sự kiện giữ chỗ,   │ ─────► │   rooms.turnover_no                      │
│    nhận/trả phòng,    │  (chưa │   room_events                            │
│    chuyển phòng       │   có   │   room_blocks                            │
│  - dấu vết sự kiện    │  hợp   │                                        │
│                       │  đồng) │  FE-04 Housekeeping                     │
└───────────────────────┘        │   work_items (kind=CLEANING/REWORK)      │
                                 │   work_assignments, work_intervals        │
                                 │   supply_reservations                    │
                                 │  FE-05 Room Inspection                   │
                                 │   work_checklist_items, findings         │
                                 └────────────────────────────────────────┘
```

**Kết luận về điểm nối (VERIFIED, đây là phát hiện quan trọng nhất của Context):**

1. HotelOps **không có** bảng hay entity cho booking, reservation, guest hay stay. 49 bảng của schema 3.0.0 không có bảng nào như vậy (R4 §I.3).
2. HotelOps **không có** API đầu vào cho hệ thống ngoài. R3 §17 ghi rõ: kênh ngoài duy nhất là SMTP gửi mật khẩu tạm, chiều **ra**, và "**no external system calls HotelOps**".
3. Trạng thái phòng được cập nhật **thủ công** bởi lễ tân trong HotelOps; R2 §I.1 khẳng định "Room status is **not** synchronized automatically with another system".
4. Bề mặt lệnh duy nhất hiện có để thay đổi trạng thái phòng là `POST /api/v2/rooms/{id}/actions/{command}` với `command ∈ {reserve, cancel-reservation, check-in, check-out, move, block, unblock}` (R4 §II.5.2–5.5).

Nghĩa là: **hợp đồng tích hợp chưa tồn tại và phải được Human quyết định** (§15, Q-01). Context này không được phép tự chốt nó thành yêu cầu đã xác minh.

### 3.3 Module liên quan trực tiếp

| Module | Feature | Vai trò với Booking Simulator |
| :--- | :--- | :--- |
| Room Operations | FE-03 | **Đích chính**: nhận sự kiện lưu trú, giữ trạng thái phòng và turnover |
| Housekeeping Management | FE-04 | Tạo và thực thi cleaning/rework task từ trạng thái phòng |
| Room Quality Inspection | FE-05 | Quyết định phòng có đạt để chuyển Ready |
| Incident & Maintenance | FE-06 | Room issue chặn phòng, có thể chặn cả sau khi dọn xong |
| Hotel Structure | FE-02 | Nguồn phòng, tầng, loại phòng, chi nhánh |
| Inventory / Supplies | FE-08 | Cấp vật tư đầu ca và định mức theo sức chứa phòng |
| Work-Time & Shifts | FE-12 | Điều kiện "đang trong ca" cho mọi thao tác nghiệp vụ |

---

## 4. Actor and Module Mapping

### 4.1 Actor của HotelOps (VERIFIED — R3 §4.1)

| # | Actor | Liên quan tới luồng từ Booking Simulator |
| :--- | :--- | :--- |
| 1 | Administrator | Không |
| 2 | Operations Manager | Khoá/mở khoá phòng; duyệt bổ sung kho |
| 3 | Housekeeping Supervisor | **Tạo/phân công cleaning task**, kiểm tra phòng, xử lý room issue |
| 4 | Housekeeping Staff | Nhận và thực hiện dọn/rework |
| 5 | Maintenance Supervisor | Sửa chữa room issue |
| 6 | **Reception** | **Giữ chỗ, nhận phòng, trả phòng, chuyển phòng** — actor duy nhất thực hiện sự kiện lưu trú |
| 7 | Storekeeper | Cấp vật tư |
| 8 | Owner | Chỉ xem |
| 9 | Maintenance Staff | Thực hiện sửa chữa |

Ghi chú: bảng actor liệt kê 9 dòng nhưng Permission Matrix và Report 4 chỉ dùng **8 role** (`SYS_ADMIN, OPERATION_MANAGER, OWNER, HOUSEKEEPING_SUPERVISOR, HK_STAFF, MAINTENANCE_SUPERVISOR, RECEPTION, STOREKEEPER`). Dòng "Maintainance Staff" (lỗi chính tả trong Report) không có cột trong Permission Matrix — xem C-04.

### 4.2 Actor của Booking Simulator (PROPOSED)

| Actor | Mục đích | Ghi chú |
| :--- | :--- | :--- |
| Simulator Operator | Điều khiển kịch bản: tạo sự kiện, xem trạng thái phòng, phát dữ liệu | Người dùng duy nhất cần thiết cho một công cụ giả lập nội bộ |
| Simulator System | Sinh sự kiện theo kịch bản/thời gian, ghi dấu vết | Không phải actor con người |
| HotelOps Integration (ngoài) | Nhận dữ liệu | **Hình thức chưa xác định** — Q-01 |

Không đề xuất tái tạo 8 role của HotelOps trong Simulator: đó là mở rộng phạm vi không có yêu cầu. Nếu Human muốn giả lập cả ca làm việc của lễ tân thì đó là quyết định riêng (Q-04).

### 4.3 Mapping sự kiện → module → actor

| Sự kiện | Module HotelOps | Actor thực hiện | UC |
| :--- | :--- | :--- | :--- |
| Giữ chỗ / huỷ giữ chỗ | FE-03 | Reception | UC-145 |
| Nhận phòng / trả phòng | FE-03 | Reception | UC-146 |
| Chuyển phòng | FE-03 | Reception | UC-147 |
| Khoá / mở khoá phòng | FE-03 | Operations Manager | UC-148 |
| Tạo việc dọn phòng | FE-04 | Housekeeping Supervisor | UC-028 |
| Dọn lại | FE-04 + FE-05 | HK Staff / HK Supervisor | UC-035, UC-036, UC-046 |
| Báo room issue | FE-06 | HK Staff, HK Supervisor, Reception | UC-156 |

---

## 5. Domain glossary

| Thuật ngữ | Nghĩa trong Report | Nhãn |
| :--- | :--- | :--- |
| **Turnover** (lượt luân chuyển) | Một chu kỳ phòng từ lúc khách rời đi đến lúc phòng sẵn sàng đón khách kế tiếp. `rooms.turnover_no` tăng 1 khi trả phòng; cleaning/rework gắn với turnover hiện tại. | VERIFIED — R3 §3.2 Room; R4 §3.16 |
| **Occupancy status** | Trạng thái sử dụng phòng: Available/Ready, Reserved, Occupied, Dirty, Out of Service | VERIFIED — R3 §3.2 |
| **Readiness** (mức sẵn sàng) | Trạng thái **suy ra** từ cleaning, inspection, rework, room issue và block: Ready, Pending Cleaning, Cleaning In Progress, Pending Inspection, Rework Required, Blocked, Inactive. Người dùng **không được** gán tay Ready. | VERIFIED — R3 §3.2 Room; GBR-043 |
| **Cleaning Task** | Công việc dọn một phòng trong một turnover, giao cho một HK Staff đang trong ca, có giới hạn thời gian 20/25/30 phút, có vật tư được giữ trước. | VERIFIED — R3 UC-028; §4.1.2 |
| **Rework Task** | Công việc khắc phục các lỗi của một lần kiểm tra **thất bại**. Chỉ sinh ra từ failed inspection; mỗi chu kỳ chỉ một rework mở. Không tiêu hao vật tư lần hai. | VERIFIED — GBR-064; GBR-173; UC-046 |
| **Inspection** (paper inspection) | Kiểm tra chất lượng phòng bằng phiếu giấy, kết quả Pass/Fail, ghi inspector, thời điểm, ghi chú; Fail bắt buộc có mô tả lỗi. | VERIFIED — UC-042..045; GBR-187 |
| **Room Block** | Cơ chế khoá phòng có lý do, khiến phòng **không thể** trở thành Ready. Mỗi block độc lập; đóng một issue không giải phóng block không liên quan. | VERIFIED — GBR-075; R4 §3.17 |
| **Room Issue** | Sự cố phòng thuộc đúng hai loại: **Broken** (thiết bị nhóm C hỏng) và **Missing** (đồ bền nhóm B thiếu). Báo issue sẽ **khoá phòng**. | VERIFIED — UC-156; GBR-178 |
| **Supply groups A/B/C** | A = đồ tiêu hao, B = đồ bền, C = thiết bị. Nhóm C **không** tính vào tồn kho. Định mức dọn phòng = sức chứa phòng × định mức mỗi khách. | VERIFIED — GBR-170; UC-028 |
| **Time limit** | Giới hạn thời gian dọn: chỉ 20, 25 hoặc 30 phút. Due time = thời điểm giao + time limit. | VERIFIED — GBR-185; §4.1.2 |
| **Overdue** | Quá due time. Được **ghi nhận** một lần cho mỗi assignment nhưng **không** đổi trạng thái task. | VERIFIED — GBR-185; UC-172 |
| **Operation key** | Khoá idempotency cho mỗi lệnh; lặp lại không tạo giao dịch thứ hai. | VERIFIED — R4 §II.2.3; §III.2.3 |
| **Row version** | Token optimistic concurrency; lệch → 409 `STALE_ROW_VERSION`. | VERIFIED — R4 §3.16; §III.2.3 |
| **Sẵn sàng đón khách** | Phòng đạt Ready: turnover hiện tại có cleaning Completed + inspection Passed, **không** có block hiệu lực, **không** có room issue mở. | VERIFIED — GBR-183; §3.3 Data Business Rule "Ready room requires valid inspection" |

---

## 6. Business Rules Mapping

Các rule dưới đây lấy nguyên văn từ R3 §V.1 (GBR) và §3.3 (Data Business Rules), chỉ giữ rule ảnh hưởng tới Booking Simulator.

### 6.1 Rule về trạng thái phòng và sẵn sàng

| ID | Nội dung | Ảnh hưởng tới Simulator |
| :--- | :--- | :--- |
| GBR-039 | Phòng mới phải được dọn và kiểm tra trước khi Ready. | Phòng khởi tạo ở Simulator không được giả định là Ready. |
| **GBR-043** | Readiness phụ thuộc cleaning, inspection và room issue. **Người dùng không được gán tay Ready.** | Simulator không được gửi lệnh "set Ready". Chỉ gửi được các lệnh ở §7 bảng B. |
| GBR-044 | Readiness theo thứ tự ưu tiên đã định; cleaning task bị Huỷ không ảnh hưởng readiness. | Hệ quả của mọi lệnh phải được đọc lại từ readiness, không tự suy. |
| GBR-183 | Phòng chỉ Ready khi cleaning + inspection pass, không issue, không rework, không block. | Điều kiện tiên quyết của "giữ chỗ". |
| GBR-075 | Mỗi block cần lý do hợp lệ; xử lý một issue không giải phóng block khác. | Simulator không được giả định một hành động mở khoá mọi block. |

### 6.2 Rule về sự kiện lưu trú

| ID | Nội dung | Ảnh hưởng |
| :--- | :--- | :--- |
| **GBR-166** | Chỉ Reception **đang trong ca** được quản lý occupancy. Giữ chỗ và nhận phòng yêu cầu phòng đã Ready. | Simulator phải hoặc giả lập ca Reception, hoặc dùng đường khác (Q-04). |
| **GBR-167** | Trả phòng yêu cầu phòng Occupied **không** có cleaning/inspection chưa xong. Sau trả phòng phòng thành Dirty. | Trả phòng là **điểm kích hoạt Housekeeping chính**. |
| GBR-168 | Chuyển phòng yêu cầu đích Ready cùng chi nhánh và lý do hợp lệ; cả hai phòng cập nhật. | Một sự kiện, hai bản ghi trạng thái. |
| GBR-169 | Chỉ Operations Manager khoá/mở khoá tay; issue chưa xử lý phải xong trước. | Simulator không tự khoá phòng bằng quyền lễ tân. |
| GBR-012 | Huỷ, từ chối, đảo, mở lại, ghi đè tay cần lý do **≥10 ký tự**. | Mọi `reason` của Simulator phải ≥10 ký tự. |
| GBR-006 | Hành động phải khớp trạng thái hiện tại và không xử lý hai lần. | Bắt buộc idempotency. |
| GBR-007 | Bản ghi và stock movement phải cập nhật cùng nhau, không có thay đổi một phần. | Atomic. |

### 6.3 Rule về Housekeeping mà Simulator phải tôn trọng khi sinh dữ liệu

| ID | Nội dung |
| :--- | :--- |
| GBR-045 | Mỗi phòng chỉ một cleaning task chưa xong tại một thời điểm. |
| GBR-046 | Chỉ giao cho HK Staff đang trực, cùng chi nhánh. |
| GBR-049 | Chỉ người được giao mới được bắt đầu/tiếp tục. |
| GBR-052 | Chỉ hoàn thành khi task In Progress **và** có vật tư đã giữ trước. |
| GBR-054 | Rework xong phải được tái kiểm tra và **không** tiêu hao vật tư lần hai. |
| GBR-062 | Inspection Pass kết thúc cleaning; phòng chỉ Ready khi đủ mọi điều kiện. |
| GBR-063 | Inspection Fail bắt buộc rework và tái kiểm tra đạt. |
| GBR-064 | Rework chỉ sinh từ failed inspection; mỗi chu kỳ một rework mở. |
| GBR-065 | Tái kiểm tra phải bao trùm mọi lỗi chưa xử lý. |
| GBR-172 | Phân công dọn cần đủ vật tư giữ trước theo sức chứa phòng và định mức mỗi khách. |
| GBR-173 | Vật tư giữ trước bị tiêu hao khi hoàn thành dọn, **không** trừ hai lần. |
| GBR-178 | Room issue phải xác định đúng thiết bị nhóm C hỏng hoặc đồ bền nhóm B thiếu **thuộc phòng đó**. Báo issue sẽ khoá phòng. |
| GBR-185 | Time limit chỉ 20/25/30 phút; quá hạn được ghi nhận mà không đổi trạng thái. |
| GBR-187 | Paper inspection ghi Pass/Fail, inspector, thời điểm, ghi chú ≤2.000 ký tự; Fail bắt buộc ghi chú. |
| GBR-194 | Priority và severity dùng **4 mức cố định**: Low, Normal, High, Critical. |

### 6.4 Rule về kiểm soát truy cập

| ID | Nội dung |
| :--- | :--- |
| GBR-001 / GBR-002 | Phải đăng nhập; chỉ truy cập trong quyền, chi nhánh, bộ phận được giao. |
| GBR-013 | Không tự duyệt/tự xác minh công việc của mình (trừ khi được cho phép rõ ràng). |
| GBR-059 | Nhân viên **không** được kiểm tra phòng do chính mình dọn. |
| GBR-179 | Room issue phải được HK Supervisor **không** thực hiện việc đó xác minh. |

---

## 7. Room State Transition Matrix

### 7.1 Hai trục trạng thái

Report 3 phân biệt **hai trục độc lập** (VERIFIED — R3 §3.2 Entity Room):

**Trục A — Occupancy (lưu trong `rooms.operational_status`):**

| Giá trị (SRS) | Giá trị enum (R4 §3.16) | Ghi chú |
| :--- | :--- | :--- |
| Available / Ready | `AVAILABLE`, `READY` | SRS dùng "Available/Ready" như một mốc; schema tách hai giá trị |
| Reserved | `RESERVED` | Đã giữ chỗ |
| Occupied | `OCCUPIED` | Đang có khách |
| Dirty | `DIRTY` (DEFAULT) | Cần dọn — giá trị mặc định khi tạo phòng |
| Out of Service | `OUT_OF_SERVICE` | Ngừng sử dụng |
| — | `CLEANING`, `INSPECTION` | **Chỉ có trong schema**, không có trong enum occupancy của SRS |

**Trục B — Readiness (suy ra, không lưu thành cột riêng):**

`Ready`, `Pending Cleaning`, `Cleaning In Progress`, `Pending Inspection`, `Rework Required`, `Blocked`, `Inactive` — 7 giá trị, **tất cả suy ra** (VERIFIED — R3 §3.2).

### 7.2 Bảng A — Chuyển đổi Occupancy (VERIFIED)

| # | Từ | Hành động | Sang | Điều kiện | UC | GBR |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| A1 | (tạo mới) | Tạo phòng | `DIRTY` | Phải qua dọn + kiểm tra mới Ready | UC-020 | GBR-039 |
| A2 | Ready/Available | Reserve | `RESERVED` | Phòng Ready, chưa block, Reception trong ca | UC-145 | GBR-166 |
| A3 | Reserved | Cancel reservation | `READY` | Phòng vẫn sẵn sàng | UC-145 alt 3.1 | GBR-166 |
| A4 | Reserved | Check in | `OCCUPIED` | Đúng trạng thái Reserved | UC-146 | GBR-166 |
| A5 | Occupied | Check out | `DIRTY`, `turnover_no += 1` | Không có cleaning/inspection/rework mở | UC-146 alt 1.1 | GBR-167 |
| A6 | Occupied | Move (nguồn) | `DIRTY` | Đích Ready cùng chi nhánh, lý do ≥10 | UC-147 | GBR-168 |
| A7 | Reserved | Move (nguồn) | `READY` | Đích Ready cùng chi nhánh, lý do ≥10 | UC-147 | GBR-168 |
| A8 | Ready | Move (đích) | `OCCUPIED` hoặc `RESERVED` | Nhận occupancy/reservation từ nguồn | UC-147 | GBR-168 |
| A9 | Bất kỳ | Block | `Blocked` | Operations Manager, lý do ≥10 | UC-148 | GBR-169 |
| A10 | Blocked | Unblock | Đánh giá lại | Không còn issue mở, work liên quan đã đóng | UC-148 alt | GBR-169, GBR-183 |

### 7.3 Bảng B — Chuyển đổi Readiness do công việc dọn phòng (VERIFIED, trừ khi ghi khác)

| # | Từ | Sự kiện | Sang | Điều kiện | UC | GBR |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| B1 | Pending Cleaning (`Dirty`) | Tạo cleaning task | Pending Cleaning (không đổi) | Một task mở / phòng | UC-028 | GBR-045 |
| B2 | Pending Cleaning | Start cleaning | Cleaning In Progress | Đúng assignee, đang trong ca, không có interval khác | UC-031 | GBR-043/044, GBR-049 |
| B3 | Cleaning In Progress | Report blocker | Pending Cleaning (On Hold) | Lý do ≥10, đóng interval | UC-033 | GBR-051 |
| B4 | Cleaning In Progress | Complete cleaning | Pending Inspection | Có vật tư đã giữ trước | UC-034 | GBR-052, GBR-173 |
| B5 | Pending Inspection | Inspection Pass | **Ready** | Không block, không issue mở | UC-044 | GBR-183 |
| B6 | Pending Inspection | Inspection Fail | Rework Required | Ghi chú lỗi bắt buộc | UC-045 | GBR-063 |
| B7 | Rework Required | Rework complete | Pending Reinspection | Đúng assignee | UC-036 | GBR-054 |
| B8 | Pending Reinspection | Reinspect Pass | **Ready** | Không block, không issue mở | UC-047 | GBR-183 |
| B9 | Pending Reinspection | Reinspect Fail | Rework Required | Vòng rework mới | UC-047 alt 5.1 | GBR-065 |
| B10 | Bất kỳ (trừ Ready?) | Report room issue | **Blocked** | Issue thuộc đúng phòng | UC-156 | GBR-178 |
| B11 | Blocked | Issue reinspect Pass | Đánh giá lại → Ready nếu sạch | Chỉ giải phóng block của chính issue đó | UC-159 | GBR-182/183 |
| B12 | Bất kỳ | Cleaning task Cancelled | Tính lại readiness | Chỉ trước khi bắt đầu | UC-037 alt | GBR-048 |

### 7.4 Điều kiện "phòng đủ tiêu chuẩn đón khách" / "không được nhận khách"

**Đủ tiêu chuẩn (VERIFIED — GBR-183, Data Business Rule "Ready room requires valid inspection"):**
Đồng thời: (1) turnover hiện tại có cleaning Completed; (2) inspection của turnover đó Passed; (3) không có block hiệu lực; (4) không có room issue mở; (5) không có rework chưa xong.

**Không được nhận khách (VERIFIED):**
- Có block hiệu lực bất kỳ (GBR-075, GBR-169).
- Có room issue đang mở (chưa Closed) — UC-159, GBR-182.
- Inspection chưa Passed, hoặc đang Rework Required (GBR-063).
- Đang `OCCUPIED` (GBR-167).
- Chưa qua dọn lần đầu với phòng mới tạo (GBR-039).

### 7.5 Quy trình kiểm tra / nghiệm thu phòng (VERIFIED)

`Complete cleaning` → task `Pending Inspection` → Supervisor mở Inspection Queue → **từ chối nếu người kiểm tra chính là người dọn** (GBR-059, MSG22) → ghi Pass/Fail + ghi chú (Fail bắt buộc) + evidence tuỳ chọn → Pass: kết thúc chu kỳ, đánh giá readiness; Fail: tạo finding, task về `Rework Required`, mời tạo rework task.

### 7.6 Quy trình khoá / mở khoá phòng (VERIFIED)

- **Khoá**: chỉ Operations Manager (GBR-169), lý do ≥10 ký tự, có thể gắn work liên quan, tạo block hiệu lực + room event, audit trong cùng transaction (UC-148).
- **Mở khoá**: kiểm tra không còn room issue mở và work liên quan đã đóng; giải phóng block rồi **đánh giá lại** readiness (UC-148 alt, GBR-183).
- Block do room issue tạo ra: chỉ được giải phóng bởi chính issue đó khi reinspect Pass; nếu impact là **Safety**, block vẫn giữ cho tới khi Operations Manager mở (UC-159 flow 5).
- Ghi chú: không có bảng riêng cho block; block "hiệu lực" được suy ra từ `room_blocks` khi `released_at IS NULL` (R4 §3.17) — **INFERRED**, vì Report không định nghĩa "effective block" bằng công thức.

---

## 8. Housekeeping Trigger Mapping

| # | Sự kiện kích hoạt | Artifact Housekeeping | Cleaning type | Điều kiện | Nguồn | Nhãn |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| T1 | **Trả phòng** (check-out) | Cleaning Task mới | `CLEANING` | Phòng Occupied, không work mở; phòng → Dirty, turnover +1 | UC-146 alt 1.1; UC-028 | VERIFIED |
| T2 | **Chuyển phòng từ phòng đang ở** | Cleaning Task mới cho phòng nguồn | `CLEANING` | Phòng nguồn Occupied | UC-147 post; GBR-168 | VERIFIED |
| T3 | Chuyển phòng từ phòng đang giữ chỗ | **Không** — phòng nguồn về Ready | — | Phòng nguồn Reserved | UC-147 post | VERIFIED |
| T4 | Huỷ giữ chỗ | **Không** | — | Phòng về Ready | UC-145 alt 3.1 | VERIFIED |
| T5 | "Phòng được xác định là cần dọn" (thủ công) | Cleaning Task | `CLEANING` | Housekeeping Supervisor quyết định | BF-01 trigger | VERIFIED (định nghĩa) / **UNKNOWN** (điều kiện cụ thể) |
| T6 | **Inspection Fail** | Rework Task | `REWORK` | Ghi chú lỗi bắt buộc; một rework mở / chu kỳ | UC-045 → UC-046; GBR-064 | VERIFIED |
| T7 | **Reinspect Fail** | Rework Task mới | `REWORK` | Vòng mới, giữ lịch sử | UC-047 alt 5.1 | VERIFIED |
| T8 | **Room issue được báo** | **Không** tạo cleaning task; tạo block + room issue workflow | — | Broken (nhóm C) hoặc Missing (nhóm B) | UC-156 | VERIFIED |
| T9 | Room issue Missing đã xác minh | Material request cấp đồ bền cho phòng | — | Giao cho phòng, **không** giao cho vật tư của nhân viên | UC-158; GBR-181 | VERIFIED |
| T10 | Cleaning task bị huỷ | Không; tính lại readiness | — | Chỉ trước khi bắt đầu | UC-037 alt; GBR-048 | VERIFIED |
| T11 | Quá hạn dọn | Chỉ ghi event overdue | — | Không đổi trạng thái task | UC-172; GBR-185 | VERIFIED |
| T12 | Bắt đầu ca | Cấp vật tư theo ca (không phải dọn) | — | Đủ tồn mới cấp trọn bộ; thiếu thì không cấp và ghi thiếu | UC-152; GBR-171 | VERIFIED |
| T13 | Hết ca HK Staff | Trả vật tư còn lại, kết thúc ca | — | Phải xử lý work, reservation, refill trước | UC-154; GBR-174 | VERIFIED |

**Kết luận quan trọng**: Housekeeping **chỉ** có hai loại công việc phát sinh từ phòng: `CLEANING` (dọn theo turnover) và `REWORK` (khắc phục lỗi kiểm tra). **Không có phân loại cleaning type nào khác** — xem G-05.

---

## 9. Booking Event Mapping

12 sự kiện theo yêu cầu. Trong đó **4 sự kiện có định nghĩa trong Report**, **1 sự kiện suy luận**, **7 sự kiện hoàn toàn không tồn tại**.

| # | Sự kiện | Tham chiếu | Điều kiện | Trạng thái phòng trước → sau | Kích hoạt HK | Cleaning type | Dữ liệu cần truyền | Ràng buộc | Nhãn |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | **Reservation** (giữ chỗ) | R3 UC-145, GBR-166, screen 81 | Reception trong ca; phòng Ready, không block | Ready → Reserved | **Không** | — | room_id, action=reserve, operation_key, row_version | Phòng phải Ready; không quản lý dữ liệu khách | VERIFIED |
| 2 | **Check-in** (nhận phòng) | R3 UC-146, GBR-166 | Phòng Reserved | Reserved → Occupied | **Không** | — | room_id, action=check-in, operation_key, row_version | Chỉ từ Reserved | VERIFIED |
| 3 | **Walk-in** | — | — | — | — | — | — | Không có trong Report | **UNKNOWN** |
| 4 | **Check-out** (trả phòng) | R3 UC-146 alt, GBR-167 | Phòng Occupied, không cleaning/inspection mở | Occupied → Dirty; turnover +1 | **CÓ** | `CLEANING` | room_id, action=check-out, operation_key, row_version | Chặn nếu còn work mở (MSG34) | VERIFIED |
| 5 | **Stay-over** (khách lưu trú tiếp) | — | — | — | — | — | — | Không có khái niệm dọn phòng lưu trú | **UNKNOWN** |
| 6 | **Room Move** (chuyển phòng) | R3 UC-147, GBR-168 | Nguồn Occupied hoặc Reserved; đích Ready cùng chi nhánh | Nguồn: Occupied→Dirty **hoặc** Reserved→Ready; Đích → Occupied/Reserved | **CÓ nếu nguồn đang ở** | `CLEANING` | room_id nguồn, room_id đích, reason ≥10, operation_key, row_version | Hai bản ghi trong một transaction | VERIFIED |
| 7 | **Cancellation** (huỷ giữ chỗ) | R3 UC-145 alt 3.1, GBR-166 | Phòng Reserved | Reserved → Ready | **Không** | — | room_id, action=cancel-reservation, operation_key | Phòng phải còn sẵn sàng | VERIFIED |
| 8 | **Extend Stay** (gia hạn) | — | — | — | — | — | — | Không có trong Report | **UNKNOWN** |
| 9 | **Early Check-out** (trả sớm) | — | — | Về mặt cơ học giống check-out | **CÓ (INFERRED)** | `CLEANING` | Như check-out | Không có khái niệm riêng; Report không phân biệt | **UNKNOWN**, hành vi **INFERRED** |
| 10 | **No-show** | — | — | — | — | — | — | Không có trong Report | **UNKNOWN** |
| 11 | **Do Not Disturb** | — | — | — | — | — | — | Không có trong Report. Gần nhất là "guest still in room" như lý do blocker (UC-033) nhưng **không** phải DND | **UNKNOWN** |
| 12 | **Guest Cleaning Request** | — | — | — | — | — | — | Không có trong Report. Internal Request (FE-13) và Supply Refill (UC-153) **không** phải yêu cầu dọn phòng từ khách | **UNKNOWN** |

### 9.1 Diễn giải cho Booking Simulator (PROPOSED — không phải yêu cầu đã xác minh)

Nếu Human quyết định Simulator mô phỏng các sự kiện không có trong Report, cần chọn một trong hai thái độ:

- **(a) Chỉ mô phỏng 4 sự kiện đã xác minh** (giữ chỗ, nhận, trả, chuyển phòng, huỷ). Simulator trung thực với hệ thống đích, không tạo khái niệm mà HotelOps không hiểu. Đây là lựa chọn ít rủi ro nhất.
- **(b) Mô phỏng đầy đủ 12 sự kiện và tự định nghĩa cách quy đổi** các sự kiện UNKNOWN về một trong các hành động đã có (ví dụ: no-show → cancel reservation; stay-over → không có hành động; DND → ghi chú chặn dọn). Khi đó mỗi quy đổi là **PROPOSED** và phải được Human duyệt riêng.

Context này **không** tự chọn (a) hay (b) — xem Q-02.

---

## 10. Housekeeping Input Data Dictionary

Mô tả **dữ liệu Housekeeping cần nhận** để tạo và vận hành một cleaning task. Đây là mô tả theo schema HotelOps (R4 §3.23, §3.24, §3.26, §3.42) và field màn hình (R3 §4.1.2). **Không** phải thiết kế database cho Simulator.

### 10.1 Bắt buộc để tạo cleaning task

| Trường | Kiểu | Bắt buộc | Nguồn dữ liệu | Nhãn |
| :--- | :--- | :--- | :--- | :--- |
| `room_id` | BIGINT (FK phòng) | **Có** | Simulator phải biết phòng đích | VERIFIED — UC-028 |
| `branch_id` | BIGINT | **Có** | Suy từ phòng | VERIFIED — R4 §3.23 |
| `title` | NVARCHAR(250) | **Có** | Có thể sinh tự động từ phòng/turnover | VERIFIED — UC-028 step 2 |
| `time_limit` | enum 20/25/30 phút | **Có** | Chọn khi tạo | VERIFIED — GBR-185 |
| `assignee_user_id` | BIGINT | **Có trước khi thực thi** | HK Staff đang trực, cùng chi nhánh, không có việc chưa nhận | VERIFIED — GBR-046, GBR-186 |
| `turnover_no` | INT ≥ 0 | **Có (ngầm)** | Lấy từ phòng; tăng khi check-out | VERIFIED — R4 §3.23; UC-146 |
| `status` | VARCHAR(30) | Hệ thống đặt | `Pending Assignment` khi tạo | VERIFIED — UC-028 |
| `kind` | VARCHAR(24) | Hệ thống đặt | `CLEANING` hoặc `REWORK` | VERIFIED — R4 §3.28 |
| Vật tư giữ trước | `quantity = room.capacity × per_guest_quantity` | **Có** | Sức chứa phòng × định mức mỗi khách | VERIFIED — GBR-172; R4 §3.42 |
| `created_by` | BIGINT | **Có** | Supervisor tạo | VERIFIED — R4 §3.23 |

### 10.2 Bắt buộc khi hoàn thành

| Trường | Kiểu | Bắt buộc | Ghi chú | Nhãn |
| :--- | :--- | :--- | :--- | :--- |
| `actual_end_at` / `completed_at` | DATETIME2 | Có | Hệ thống đặt | VERIFIED |
| Tiêu hao vật tư | 1 lần duy nhất | Có | Không trừ hai lần | VERIFIED — GBR-173 |
| `completion_note` | NVARCHAR(MAX) | Không (tuỳ chọn) | Chỉ là ghi chú | VERIFIED — §4.1.2 |
| Evidence | JPG/PNG/PDF, ≤10 MB/file, ≤5 file | Không | Tuỳ chọn; upload phải xong trước khi lưu | VERIFIED — GBR-016; §4.1.2 |

### 10.3 Bắt buộc khi kiểm tra phòng

| Trường | Kiểu | Bắt buộc | Ghi chú | Nhãn |
| :--- | :--- | :--- | :--- | :--- |
| `result` | enum Pass / Fail | **Có** | Kết quả tổng của phiếu giấy | VERIFIED — UC-042 |
| `note` (`Criterion Note`) | NVARCHAR(2000) | **Có khi Fail**; 1..2000 ký tự | | VERIFIED — GBR-187 |
| `inspector_user_id` | BIGINT | Có | Không được là người dọn | VERIFIED — GBR-059 |
| `inspected_at` | DATETIME2 | Có | | VERIFIED — GBR-187 |
| Evidence | như trên | Không | | VERIFIED |

### 10.4 Bắt buộc khi báo room issue

| Trường | Kiểu | Bắt buộc | Ghi chú | Nhãn |
| :--- | :--- | :--- | :--- | :--- |
| `issue_type` | enum `Broken` / `Missing` | **Có** | Chỉ hai loại | VERIFIED — GBR-178, UC-162 |
| Đối tượng (`asset_id` / `item_id`) | FK | **Có** | Phải **thuộc đúng phòng** và đúng nhóm (B cho Missing, C cho Broken) | VERIFIED — GBR-178 |
| `quantity` | số | Có | Số lượng hỏng/thiếu | VERIFIED — UC-156 |
| `impact` | mức tác động | Có | Có mức `Safety` đặc biệt giữ block | VERIFIED — UC-159 |
| `note` | NVARCHAR | Không | | VERIFIED — UC-156 |
| `reason` (khi huỷ/từ chối) | text | ≥10 ký tự | | VERIFIED — GBR-012 |

### 10.5 Trường tuỳ chọn / không bắt buộc

`description`, `department_id`, `requester_department_id`, `category_id` (WORK_CATEGORY), `priority_id` (4 mức cố định), `severity_id`, `work_template_id`, `checklist_template_id`, `parent_work_id`, `planned_start_at`, `response_deadline_at`, `location_id`, `asset_id` (khi không phải room issue) — VERIFIED theo R4 §3.23.

### 10.6 Trường **không tồn tại** trong HotelOps

Đây là các trường một PMS thường có nhưng HotelOps **không** lưu — quan trọng để không thiết kế sai dữ liệu ra:

| Trường | Trạng thái |
| :--- | :--- |
| Tên khách, số giấy tờ, quốc tịch | Không tồn tại (UC-145: "does not manage guest … data") |
| Ngày đến / ngày đi dự kiến | Không tồn tại |
| Số khách / người lớn / trẻ em | Không tồn tại — chỉ có `room_types.capacity` |
| Mã đặt phòng, kênh OTA, giá, thanh toán | Không tồn tại |

Hệ quả: nếu Simulator muốn mô phỏng "số khách", nó phải **tự định nghĩa** và chỉ dùng để tính vật tư — vì HotelOps chỉ có `capacity` của loại phòng (Q-03).

---

## 11. Integration Data Contract

### 11.1 Trạng thái hợp đồng

> **Chưa có hợp đồng tích hợp. Không được freeze.** Lý do: R3 §17 xác nhận không hệ thống ngoài nào gọi được HotelOps; R4 §I.1 xác nhận chỉ có SMTP chiều ra. Không có endpoint ingest, không có bảng booking.

### 11.2 Bề mặt kỹ thuật hiện có (VERIFIED — R4 §II.5)

| Endpoint | Method | Mục đích | Bảng chạm tới |
| :--- | :--- | :--- | :--- |
| `/api/v2/rooms/{id}/actions/reserve` | POST | Giữ chỗ | `rooms`, `room_events` |
| `/api/v2/rooms/{id}/actions/cancel-reservation` | POST | Huỷ giữ chỗ | `rooms`, `room_events` |
| `/api/v2/rooms/{id}/actions/check-in` | POST | Nhận phòng | `rooms`, `room_events` |
| `/api/v2/rooms/{id}/actions/check-out` | POST | Trả phòng | `rooms`, `room_events` |
| `/api/v2/rooms/{id}/actions/move` | POST | Chuyển phòng | `rooms` (2), `room_events` (2) |
| `/api/v2/rooms/{id}/actions/block` / `unblock` | POST | Khoá / mở khoá | `room_blocks`, `room_events` |
| `/api/v2/work` | POST | Tạo cleaning task | `work_items`, `work_assignments`, `supply_reservations` |
| `/api/v2/work/{id}/actions/complete` | POST | Hoàn thành dọn | `work_items`, `work_intervals` |

Yêu cầu kỹ thuật của các endpoint này (VERIFIED — R4 §III.1, §III.2):

- Xác thực: Bearer token phiên, lưu server-side trong `user_sessions`; không JWT, không cookie xác thực.
- Phân quyền: permission code + data scope `ALL | BRANCH | OWN`; **Reception phải đang trong ca** (`RECEPTION_NOT_ON_SHIFT` → 403) — GBR-166.
- Idempotency: `OperationKey` mỗi lệnh; lặp → 409 `OPERATION_ALREADY_APPLIED` hoặc trả kết quả cũ.
- Concurrency: `RowVersion`; lệch → 409 `STALE_ROW_VERSION`.
- Transaction: một SERIALIZABLE transaction mỗi lệnh; deadlock → 409 `TRANSACTION_RETRY_REQUIRED`.

### 11.3 Dữ liệu mà Housekeeping nhận được **như hệ quả** (VERIFIED)

Khi một lệnh check-out thành công, hệ thống đích có:

| Đối tượng | Thay đổi |
| :--- | :--- |
| `rooms.operational_status` | `OCCUPIED` → `DIRTY` |
| `rooms.turnover_no` | +1 |
| `rooms.current_cleaning_work_id` | Được nối khi cleaning task được tạo |
| `room_events` | Một dòng: `event_type`, `from_status`, `to_status`, `actor_user_id`, `operation_key`, `occurred_at` |
| Cleaning queue | Phòng xuất hiện trong "Rooms Needing Cleaning" (BF-01) |

### 11.4 Dữ liệu **không** truyền được (VERIFIED)

Tên khách, ngày đến/đi, số khách, mã đặt phòng, kênh OTA, giá — không có cột, không có bảng, không có DTO.

### 11.5 Ba hướng tích hợp (PROPOSED — cần Human chọn, Q-01)

| Hướng | Cơ chế | Ưu | Nhược |
| :--- | :--- | :--- | :--- |
| **I-A** Gọi REST API | Simulator gọi `POST /api/v2/rooms/{id}/actions/*` với session Reception và ca đang mở | Đi qua đúng nghiệp vụ, để lại audit + room_events, không bypass rule | Cần giả lập đăng nhập + ca Reception; phụ thuộc môi trường chạy; schema request body của từng endpoint chưa có trong Report |
| **I-B** Xuất tệp dữ liệu | Simulator xuất tệp (JSON/CSV) mô tả sự kiện; một bước nhập riêng đưa vào HotelOps | Đơn giản, không cần session; dễ kiểm thử | Không phải tích hợp thật; cần bước nhập chưa tồn tại |
| **I-C** Chỉ đối chiếu thủ công | Simulator là công cụ tạo kịch bản; người vận hành tự thao tác trên HotelOps | Không phụ thuộc kỹ thuật | Không tự động; không chứng minh được tích hợp |

**Khuyến nghị kỹ thuật (để Human quyết)**: I-A là hướng duy nhất đi qua nghiệp vụ đã được bảo vệ bởi GBR và để lại bằng chứng; I-B phù hợp nếu mục tiêu chỉ là sinh dữ liệu demo. Không chọn thay Human.

---

## 12. Relevant Test Case Mapping

**Không có tài liệu test case trong `docs/`.** Report 5 (Test Plan) không được cung cấp. Vì vậy mapping dưới đây dựa trên **exception flow của UC** và **GBR**, là những điều kiện kiểm thử đã được Report quy định. Đây là nguồn hợp lệ để `/sdd-spec` viết acceptance criteria.

| # | Điều kiện kiểm thử | Nguồn | Nhãn |
| :--- | :--- | :--- | :--- |
| TC-01 | Không thể giữ chỗ phòng chưa Ready | UC-145 exc 4.1, MSG24; GBR-166 | VERIFIED |
| TC-02 | Không thể thao tác khi Reception chưa vào ca | UC-145 exc 4.2, MSG30 | VERIFIED |
| TC-03 | Không thể check-out khi còn cleaning/inspection/rework mở | UC-146 exc 1.2, MSG34; GBR-167 | VERIFIED |
| TC-04 | Check-out tăng turnover và xoá chu kỳ dọn trước | UC-146 alt 1.1 | VERIFIED |
| TC-05 | Không thể chuyển tới phòng không Ready / cùng phòng | UC-147 exc 4.1 | VERIFIED |
| TC-06 | Chuyển phòng cập nhật cả hai phòng trong một transaction | UC-147 step 5; GBR-007 | VERIFIED |
| TC-07 | Không thể mở khoá khi còn room issue mở | UC-148 exc 1.2, MSG34; GBR-169 | VERIFIED |
| TC-08 | Mỗi phòng chỉ một cleaning task mở | UC-028 exc 4.1, MSG03; GBR-045 | VERIFIED |
| TC-09 | Không tạo được cleaning task khi thiếu vật tư giữ trước | UC-028 exc 6.1, MSG38; GBR-172 | VERIFIED |
| TC-10 | Không hoàn thành dọn khi không có vật tư giữ trước | UC-034 exc 4.1; GBR-052 | VERIFIED |
| TC-11 | Hoàn thành dọn lặp lại không tiêu hao vật tư lần hai | UC-034 exc 4.2, MSG28; GBR-173 | VERIFIED |
| TC-12 | Hoàn thành dọn **không** làm phòng Ready | UC-034 step 7; Data Rule 2 | VERIFIED |
| TC-13 | Không thể tự kiểm tra phòng mình dọn | UC-044 PRE-02; GBR-059; MSG22 | VERIFIED |
| TC-14 | Inspection Fail bắt buộc có ghi chú | UC-045; GBR-187; MSG03 | VERIFIED |
| TC-15 | Inspection Fail chuyển phòng sang Rework Required | UC-045 step 3 | VERIFIED |
| TC-16 | Chỉ một rework mở mỗi chu kỳ | UC-046 exc 4.1; GBR-064 | VERIFIED |
| TC-17 | Rework xong chuyển sang Pending Reinspection, không tiêu hao vật tư | UC-036 step 5; GBR-173 | VERIFIED |
| TC-18 | Báo room issue khoá phòng ngay | UC-156 step 6; GBR-178 | VERIFIED |
| TC-19 | Chỉ đóng issue sau khi tái kiểm tra đạt | UC-159; GBR-182 | VERIFIED |
| TC-20 | Block mức Safety không tự mở khi đóng issue | UC-159 flow 5 | VERIFIED |
| TC-21 | Quá hạn dọn được ghi nhận mà không đổi trạng thái task | UC-172; GBR-185 | VERIFIED |
| TC-22 | Lý do dưới 10 ký tự bị từ chối | GBR-012; MSG03 | VERIFIED |
| TC-23 | Gửi lặp cùng `OperationKey` không tạo giao dịch thứ hai | R4 §III.2.3; GBR-006 | VERIFIED |
| TC-24 | `RowVersion` cũ trả 409 | R4 §III.2.3 | VERIFIED |

---

## 13. Requirement Gap Analysis

| ID | Khoảng trống | Bằng chứng | Mức độ | Nhãn |
| :--- | :--- | :--- | :--- | :--- |
| **G-01** | Không có mô hình dữ liệu booking/reservation/guest/stay | R4 §I.3 — 49 bảng, không bảng nào như vậy | **Nghiêm trọng** | VERIFIED |
| **G-02** | Không có API đầu vào cho hệ thống ngoài | R3 §17 "no external system calls HotelOps"; R4 §I.1 chỉ SMTP ra | **Nghiêm trọng** | VERIFIED |
| **G-03** | Phụ lục Status Catalog / Status Transitions của SRS không tồn tại | R3: heading cuối không có body | **Cao** | VERIFIED |
| G-04 | Không có định nghĩa walk-in, stay-over, no-show, DND, extend stay, early check-out | Không xuất hiện trong cả 4 Report | Cao | VERIFIED |
| G-05 | Không có taxonomy "cleaning type" | Chỉ có `kind ∈ {CLEANING, REWORK, …}`; không có checkout-clean/stayover-clean/deep-clean | Cao | VERIFIED |
| G-06 | Hai mô hình trạng thái phòng khác nhau giữa SRS và SDS | SRS 2 trục (§3.2) vs SDS 1 cột 8 giá trị (§3.16) | Trung bình | VERIFIED |
| G-07 | Schema request body của các endpoint occupancy không có trong Report | Chỉ nằm trong sequence diagram dạng ảnh (R4 #61–#64) | **Cao** cho tích hợp | VERIFIED |
| G-08 | Không có quy tắc khi nào một phòng "otherwise identified as needing cleaning" | BF-01 nêu trigger nhưng không định nghĩa điều kiện | Trung bình | VERIFIED |
| G-09 | Không có tài liệu test case | Report 5 không có trong `docs/` | Trung bình | VERIFIED |
| G-10 | Không có định nghĩa "effective block" bằng công thức | `room_blocks` có `released_at`; ngữ nghĩa "hiệu lực" không được phát biểu | Thấp | INFERRED |
| G-11 | Không có quy tắc đồng bộ thời gian/giờ giữa Simulator và HotelOps | `branches.timezone` mặc định `Asia/Ho_Chi_Minh`; GBR-014 yêu cầu giờ khách sạn | Trung bình | VERIFIED |

---

## 14. Report Conflict Analysis

| ID | Mâu thuẫn | Nguồn A | Nguồn B | Ảnh hưởng | Nhãn |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **C-01** | Reservation / check-in / check-out vừa **bị loại khỏi phạm vi**, vừa **được triển khai** | R1 §V.2 LI-02: "Reservation, room pricing, check-in/check-out and guest payment" bị loại. R2 §I.1: "Online booking, reservation, room pricing, check-in/check-out … outside the baseline scope" | R3 (cập nhật 25/11/2026) định nghĩa UC-145 Reserve/Cancel, UC-146 Check In/Out, UC-147 Move, GBR-166..169, screen 81/82. R4 §II.5 triển khai `RoomsController` với 5 action | **Cao** — quyết định Simulator có cần tồn tại hay không | **CONFLICT** |
| C-02 | Mô hình trạng thái phòng | R3 §3.2: hai trục (occupancy + readiness suy ra, 7 giá trị readiness) | R4 §3.16: một cột `operational_status`, 8 giá trị, có `CLEANING`/`INSPECTION`, không có `Pending Cleaning`/`Rework Required`/`Blocked` | Trung bình — readiness phải suy từ work + block, không đọc cột | **CONFLICT** (khác biệt cài đặt) |
| C-03 | Có nhận trạng thái phòng từ PMS không | R1 §I.2 và FE-03: "basic occupancy/room context may be received from an existing PMS" | R2 §I.1: "Room status is **not** synchronized automatically with another system". R3 §2.1/R4: cập nhật tay | **Cao** — xác định Simulator là nguồn hay chỉ là công cụ | **CONFLICT** |
| C-04 | Số lượng actor | R3 §4.1 liệt kê **9** actor, gồm "Maintainance Staff" (sai chính tả, trùng mô tả với HK Staff) | R4 §III.1.2 và Permission Matrix dùng **8** role, không có Maintenance Staff riêng | Thấp — chỉ ảnh hưởng mô hình actor của HotelOps, không ảnh hưởng Simulator | **CONFLICT** |
| C-05 | Ngôn ngữ giao diện | R4 §I.1: "React SPA in Vietnamese" | R3 §IV.4.1.1: "The user interface shall use **English** as the primary language" | Thấp cho Simulator; đáng ghi nhận | **CONFLICT** |

### 14.1 Nhận định về C-01

C-01 không nhất thiết là sai sót nghiêm trọng: nhiều khả năng đội dự án đã **bổ sung** "occupancy context" vào FE-03 (giữ chỗ/trả phòng **không kèm dữ liệu khách**) nhưng **chưa cập nhật** phần exclusion ở Report 1 và Report 2. Cách đọc này khớp với:

- UC-145 mô tả rõ "HotelOps does **not** manage guest, booking or payment data".
- UC-146 chỉ đổi trạng thái phòng, không tạo bản ghi lưu trú.
- Report 2 §I.1 nói trạng thái phòng cập nhật tay, không đồng bộ.

Tuy vậy, **đây là mâu thuẫn phạm vi chưa được giải quyết bởi tài liệu**, nên Human phải xác nhận (Q-05). Đây cũng chính là lý do tồn tại của Booking Simulator: nếu HotelOps đã có occupancy thì Simulator sinh sự kiện; nếu Human muốn giữ nguyên exclusion ban đầu thì Simulator phải là công cụ độc lập chỉ để luyện tập, không tích hợp.

---

## 15. Open Questions for Human Review

| ID | Câu hỏi | Vì sao cần Human | Ảnh hưởng nếu không quyết | Disposition |
| :--- | :--- | :--- | :--- | :--- |
| **Q-01** | Booking Simulator đưa dữ liệu sang HotelOps bằng cách nào: **(I-A)** gọi REST `/api/v2/rooms/{id}/actions/*`, **(I-B)** xuất tệp, hay **(I-C)** chỉ mô phỏng để đối chiếu tay? | HotelOps không có API ingest (G-02). Không thể suy ra từ Report. | SPEC không viết được requirement tích hợp; §11 phải để `PROPOSED` | **deferred → blocking decision tại `/sdd-spec`**. Owner: Human project owner |
| **Q-02** | Mô phỏng **4 sự kiện đã xác minh** (giữ chỗ, nhận, trả, chuyển phòng, huỷ) hay **cả 12 sự kiện** với quy đổi tự định nghĩa? | 7 sự kiện không tồn tại trong Report (G-04). Quy đổi là quyết định nghiệp vụ. | Nếu tự định nghĩa mà không duyệt, ta biến suy luận thành yêu cầu | **deferred**. Owner: Human project owner |
| **Q-03** | Simulator có sở hữu dữ liệu khách (số khách, ngày đến/đi) mà HotelOps thiếu không? Nếu có, dùng để làm gì? | HotelOps chỉ có `room_types.capacity` (G-01). Định mức vật tư tính theo capacity × per-guest. | Không xác định được dữ liệu đầu vào nào là thật sự cần | **deferred**. Owner: Human project owner |
| **Q-04** | Simulator có phải giả lập đăng nhập + ca làm việc của Reception để gọi được API không? | GBR-166 bắt buộc Reception đang trong ca. | Nếu không, hướng I-A bất khả thi về kỹ thuật | **deferred**, phụ thuộc Q-01 |
| **Q-05** | Xác nhận C-01: occupancy (giữ chỗ/nhận/trả/chuyển) **thuộc** phạm vi HotelOps, và exclusion LI-02 của Report 1 chỉ áp dụng cho **booking bán phòng, giá, thanh toán, dữ liệu khách**? | Mâu thuẫn phạm vi giữa R1/R2 và R3/R4 | Simulator có thể bị coi là ngoài phạm vi đồ án | **blocking decision**. Owner: Human project owner |
| Q-06 | Simulator có cần sinh cả **room issue** (Broken/Missing) không, hay chỉ cleaning? | Room issue là nguồn block chính; nhưng là FE-06, không phải booking | Dữ liệu giả lập thiếu tình huống chặn phòng | **deferred**. Owner: Human project owner |
| Q-07 | Ngôn ngữ giao diện của Simulator: tiếng Việt hay tiếng Anh? | C-05 cho thấy HotelOps chưa nhất quán | Ảnh hưởng SPEC acceptance, không ảnh hưởng kiến trúc | **deferred**. Owner: Human project owner |
| Q-08 | Có cần đồng bộ giờ với `branches.timezone` (`Asia/Ho_Chi_Minh`) và dùng chung quy ước với GBR-014 không? | G-11 | Lệch giờ làm sai due time, overdue | **approved assumption**: dùng `Asia/Ho_Chi_Minh` và quy ước GBR-014. Có thể đổi ở Spec |

### 15.1 Tổng hợp disposition

- **Resolved**: không có (chưa có câu hỏi nào được Human trả lời trong phiên này).
- **Approved assumption**: Q-08 (giả định kỹ thuật, có thể đảo ở Spec).
- **Deferred**: Q-01, Q-02, Q-03, Q-04, Q-06, Q-07.
- **Blocking decision**: **Q-05** (mâu thuẫn phạm vi C-01). Q-01 cũng là blocking ở bước Spec.

Không có câu hỏi nào bị bỏ trống disposition.

---

## 16. Methodology Profile

- **Depth**: `DETAILED`
- **Rationale**: Feature chạm vào một hệ thống đích có state machine nhiều nhánh (cleaning → inspection → rework → block), có phân quyền theo role/branch/shift, có idempotency và optimistic concurrency, và có hợp đồng tích hợp chưa tồn tại. Đây là integration + authorization + cross-system consistency — đúng tiêu chí `DETAILED` của protocol.
- **Risk posture**: `elevated`
- **High-risk review route**: Bắt buộc Human Final Review trên `CONTEXT.md` và `SPEC.md` trước khi chuyển phase, vì phạm vi còn mâu thuẫn (C-01) và hợp đồng tích hợp chưa chốt (G-02). Route: `/sdd-review` trên feature artifact; không dùng chat thay thế.
- **Unresolved-decision owner**: Human project owner (`Project Ownership: solo`). Các quyết định Q-01, Q-02, Q-05 phải được ghi trong `Human Final Review` hoặc trong `SPEC.md` trước khi Spec lock.

Không nâng lên `FORMAL` vì feature **chưa** xử lý tiền, dữ liệu pháp lý, migration phá huỷ hay public/external contract đã freeze. Nếu Q-01 chọn I-A (gọi API thật vào HotelOps) và Q-03 xác nhận lưu dữ liệu khách, Depth nên được nâng lên `FORMAL` ở bước Spec.

---

## 17. Describe-back record

- **WHAT understood**: Một web app nhỏ, độc lập, cho phép người vận hành tạo ra các sự kiện giữ chỗ / nhận phòng / trả phòng / chuyển phòng / huỷ giữ chỗ trên một tập phòng có sẵn, và từ đó sinh ra dữ liệu đủ để module Housekeeping của HotelOps tạo việc dọn phòng và chạy vòng dọn — kiểm tra — dọn lại — sẵn sàng. Nó không phải PMS, không bán phòng, không quản lý khách.
- **WHY understood**: HotelOps được thiết kế cho công việc **sau khi** phòng đã vào vận hành. Nó cố tình không có dữ liệu đặt phòng hay khách, và cập nhật trạng thái phòng bằng tay. Vì vậy không có nguồn sinh ra sự kiện "khách trả phòng" — chính là điểm khởi động của toàn bộ chuỗi Housekeeping. Simulator lấp đúng chỗ đó. Nó cũng không nhằm thay thế hay cạnh tranh với PMS thương mại.
- **Definition of Done understood**: Sáu điều kiện ở §1, trong đó điều kiện then chốt là: mỗi sự kiện phải xác định đúng có kích hoạt Housekeeping hay không, và trả phòng phải làm phòng sang "cần dọn" kèm tăng turnover.
- **Boundaries and exclusions understood**: Trong phạm vi là dữ liệu phòng/chi nhánh/loại phòng phục vụ giả lập, năm sự kiện lưu trú, dấu vết sự kiện, và đầu ra cho Housekeeping. Ngoài phạm vi là giá, thanh toán, OTA, CRM, POS, kế toán, HRM, mobile native, AI. Đặc biệt: **không** triển khai lại nghiệp vụ dọn phòng — đó là của HotelOps.
- **Assumptions and unknowns**:
  - *Assumption*: Simulator không cần mô hình 8 role; chỉ cần một người vận hành. Ảnh hưởng: giảm mạnh phạm vi; nếu Human muốn giả lập ca Reception thì phải mở rộng (Q-04).
  - *Assumption*: Dùng `Asia/Ho_Chi_Minh` và quy ước thời gian GBR-014 (Q-08).
  - *Unknown*: cơ chế tích hợp (Q-01) — chặn SPEC.
  - *Unknown*: phạm vi sự kiện (Q-02) — chặn SPEC.
  - *Unknown*: có dữ liệu khách hay không (Q-03).
  - *Unknown*: C-01 có được xác nhận là "occupancy thuộc phạm vi" hay không (Q-05).
- **Material questions and disposition**:
  - Q-01 — **blocking decision** tại Spec (cơ chế tích hợp chưa tồn tại).
  - Q-02 — **deferred** (Human chọn tập sự kiện).
  - Q-03 — **deferred** (dữ liệu khách).
  - Q-04 — **deferred**, phụ thuộc Q-01.
  - Q-05 — **blocking decision** (mâu thuẫn phạm vi C-01).
  - Q-06 — **deferred** (có sinh room issue hay không).
  - Q-07 — **deferred** (ngôn ngữ UI).
  - Q-08 — **approved assumption** (timezone).
- **Consistency check**: Đã đối chiếu §1 Intent Packet với §5 glossary, §6 GBR và `.sdd/constraints/{global,business,safety}.md`.
  - Intent Packet không chứa technology: đúng — mọi binding vẫn `BLOCKED`.
  - Không có requirement nào được nâng từ `PROPOSED`/`UNKNOWN` thành đã xác minh: đã rà §9, §11.
  - Không có mâu thuẫn nội tại giữa §7 (state) và §8 (trigger): T1 khớp A5; T2 khớp A6; T6/T7 khớp B6/B9.
  - Mâu thuẫn Report được giữ nguyên và ghi nhận ở §14, không tự hoà giải.
  - **Không** thiết kế database, **không** viết Spec, **không** chọn stack.

---

## 18. AI Agent Recommendation

- **Status**: PENDING HUMAN REVIEW
- **Scope**: `.sdd/features/booking-simulator/CONTEXT.md` — Context Phase 0 cho feature `booking-simulator`
- **Recommendation**: Approve `CONTEXT.md` làm baseline cho `/sdd-spec`, **đồng thời** ra quyết định cho hai điểm chặn: (1) xác nhận C-01/Q-05 rằng occupancy (giữ chỗ, nhận, trả, chuyển phòng) thuộc phạm vi HotelOps và exclusion LI-02 chỉ áp dụng cho bán phòng/giá/thanh toán/dữ liệu khách; (2) chọn cơ chế tích hợp Q-01 giữa I-A (REST), I-B (tệp) và I-C (đối chiếu tay) trước khi Spec viết requirement tích hợp.
- **Evidence**:
  - 4 Report DOCX trong `docs/` đã đọc đầy đủ phần văn bản: R1 246 dòng, R2 335, R3 5.777, R4 1.489.
  - R3 §3.2 xác nhận hai trục trạng thái phòng; R4 §3.16 xác nhận enum `operational_status` 8 giá trị.
  - R3 §V.1 chứa 194 GBR; §3.3 chứa 12 Data Business Rule; §4.4 là Permission Matrix 8 role.
  - R4 §I.3 mô tả 49 bảng, **không có** bảng booking/reservation/guest/stay.
  - R3 §17 xác nhận "no external system calls HotelOps"; R4 §I.1 xác nhận chỉ SMTP chiều ra.
  - R2 §I.1 xác nhận cập nhật trạng thái phòng bằng tay, không đồng bộ tự động.
  - R3 kết thúc không có nội dung sau heading `3. Other Requirements` — xác minh trên `word/document.xml` (0 text node).
  - `.sdd/architecture-profile.md` Version 1.0.0: baseline APPROVED, toàn bộ binding BLOCKED.
- **Risks and assumptions**:
  - Nếu Q-05 bị trả lời "occupancy ngoài phạm vi", thì Booking Simulator mất lý do tích hợp và toàn bộ §11 phải viết lại; feature có thể chỉ còn là công cụ huấn luyện độc lập.
  - Nếu Q-01 chọn I-A, schema request body của `/api/v2/rooms/{id}/actions/*` **vẫn chưa có** trong Report (G-07) — cần lấy từ source code hoặc OpenAPI của HotelOps; nếu không có, Spec phải để contract ở dạng `PENDING`.
  - Ma trận §7 có các ô INFERRED vì V.3.3/V.3.4 của SRS bị thiếu (D-01).
  - Không đọc được nội dung 58 hình của R3 và 72 hình của R4; đã ghi rõ phần nào bị ảnh hưởng ở §2.2.
- **Alternatives considered**:
  - *Không tạo Context, chỉ trả lời trong chat*: bị loại — governance yêu cầu artifact bền vững, và yêu cầu của Human là lưu vào Context Artifact.
  - *Chọn sẵn hướng tích hợp I-A và viết như yêu cầu đã xác minh*: bị loại — không có evidence trong Report, vi phạm nguyên tắc không biến suy luận thành yêu cầu.
  - *Dùng stack C#/React/SQL Server của HotelOps cho Simulator*: bị loại — đó là stack của hệ thống đích; Human chưa chọn stack cho feature này và Architecture Profile đang BLOCKED.
  - *Thiết kế database cho Simulator ngay trong Context*: bị loại — ngoài phạm vi Phase 0 và bị cấm bởi yêu cầu của Human.
- **Required human decision**:
  1. `APPROVED` / `REVISE` / `REJECTED` cho `CONTEXT.md`.
  2. Quyết định Q-05 (xác nhận C-01).
  3. Quyết định Q-01 (cơ chế tích hợp) — bắt buộc trước khi Spec lock requirement tích hợp.
  4. Tuỳ chọn: Q-02, Q-03, Q-06, Q-07.

---

## 19. Human Final Review

- **Status**: APPROVED
- **Decision**: Phê duyệt CONTEXT.md làm baseline cho /sdd-spec. Q-05: ưu tiên Report 3 và Report 4 cho nghiệp vụ đã đặc tả; Report 1 và Report 2 giữ vai trò mục tiêu/phạm vi ban đầu; giữ Reservation, Check-in, Check-out, Room Move, Cancellation. Q-01: Booking Simulator là website độc lập có database riêng; trao đổi hai chiều qua REST API là yêu cầu bắt buộc của MVP; không ghi trực tiếp database hệ thống còn lại; không xây cơ chế đồng bộ phức tạp; Simulator phải chạy độc lập khi HotelOps chưa kết nối; đặc tả Integration Contract tối thiểu dưới dạng yêu cầu mới, không giả định API đã tồn tại. Chấp nhận limitation: 130 hình ảnh Report 3/4 chưa đọc được, Report 5/6/7 chưa có, một số Request DTO và nghiệp vụ/trạng thái còn thiếu hoặc mâu thuẫn; thông tin chưa xác minh phải ghi nhận trung thực.
- **Reviewer**: tranc (Project Owner)
- **Reviewed at**: 2026-12-05T22:45:26+07:00
- **Follow-up**: /sdd-spec --feature=booking-simulator
