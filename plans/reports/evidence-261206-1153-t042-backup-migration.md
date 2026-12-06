# Evidence T042-B — Backup và migration BookingInformation (BookingSimulatorDB)

Thời điểm: 2026-12-06 11:52–11:55 (+07). Human Migration Gate T037: APPROVED 2026-12-06T11:47:00+07:00.

## Preflight
- Không có tiến trình lắng nghe cổng 5230; không có process BookingSimulator; không có session người dùng trên `BookingSimulatorDB`; không còn DB `BookingSimulatorDB_Test_*`.

## Baseline ngay trước migration
- Migration cuối: `20261206021156_RoomStatusV2` (3 migration).
- Số dòng: Rooms 10 · Bookings 5 · BookingEvents 32 · RoomMoveHistories 7 · InboundReceipts 0 (khớp báo cáo gần nhất 10/5/32/7/0).
- Bookings có 12 cột. Giá trị nghiệp vụ từng dòng xuất ra scratchpad (không đưa vào Git): hash SHA-256 rút gọn Rooms F0EE6112CE3A, Bookings 9D59F36F5005, Moves 6F24AB649133, Events CABB98115BC3.

## Backup
- `BACKUP DATABASE ... WITH COPY_ONLY, CHECKSUM, INIT` → 682 trang, thành công.
- `RESTORE VERIFYONLY ... WITH CHECKSUM` → "The backup set on file 1 is valid."
- File: `BookingSimulatorDB_pre-BookingInformation_261206-1152.bak` (5.689.344 byte) trong thư mục Backup mặc định của instance SQL Server; SHA-256 `11FD24E156CF53F468CB83087929277E4572DFFA58E233E64A7C38B7EA7198B4`.
- Source snapshot trước migration: `D:\FULearning\Booking-backups\booking-source-pre-BookingInformation_261206-1152.zip` (≈15,9 MB; ngoài repo, không `.git`, `node_modules`, `bin`, `obj`, `plans`). Cả hai file nằm ngoài Git.

## Áp migration
- `dotnet tool run dotnet-ef database update 20261206034011_BookingInformation --project src/BookingSimulator.Api` → "Applying migration ... Done.", exit 0.

## Kiểm tra sau migration
| Hạng mục | Kết quả |
| :--- | :--- |
| Lịch sử migration | 4 dòng, cuối `20261206034011_BookingInformation` |
| Số dòng | 10 / 5 / 32 / 7 / 0 — không đổi |
| Số cột Bookings | 12 → 25 (+13: AdultCount, ChildCount, 11 cột nullable) |
| AdultCount = GuestCount | 5/5 booking cũ |
| ChildCount = 0 | 5/5 booking cũ |
| 11 cột mới còn lại (điện thoại, email, giấy tờ, kênh, mã OTA, giờ đến/đi, đơn giá, tổng dự kiến, tiền cọc, actualCheckInAt) | NULL ở mọi dòng — không dữ liệu giả |
| Rooms (trạng thái, IsBlocked, TurnoverNo, CurrentBookingId) | Xuất lại sau migration: giống hệt baseline |
| Bookings (mã, phòng, tên, số khách, ngày lưu trú, trạng thái, nguồn, ghi chú, mốc thời gian) | giống hệt baseline |
| RoomMoveHistories (7), BookingEvents (32) | giống hệt baseline |
| API đã khởi động trên DB thật? | Không |

## Giới hạn đã biết
- InboundReceipts có 0 dòng ở DB thật và không có dữ liệu mẫu trong lần diễn tập, nên việc bảo toàn bản ghi nhận inbound chưa được chứng minh bằng dữ liệu thật (migration không chạm bảng này).

## Rollback
Khôi phục bản `.bak` đã verify bằng `RESTORE DATABASE ... WITH REPLACE, CHECKSUM` cùng source snapshot ở trên; không dùng `Down`.
