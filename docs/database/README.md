# Database Booking Simulator v3

Từ 2026-12-07 file backup không còn được Git theo dõi: bản clone mới không có file này, còn máy đã có repository nên chép file ra nơi khác trước khi `git pull`, vì cập nhật có thể xóa nó khỏi thư mục làm việc. File vẫn nằm trong lịch sử Git cũ (commit `cd397f7`). Máy mới không cần backup: `START.bat` tạo database từ migrations.

`BookingSimulatorDB-github-20261206-v3.bak` là full backup SQL Server của dữ liệu hiện có ngày 2026-12-06, tạo bằng `COPY_ONLY, CHECKSUM`. `RESTORE VERIFYONLY ... WITH CHECKSUM` thành công. Người dùng xác nhận toàn bộ là dữ liệu thử nghiệm; không phải dữ liệu khách thật.

- Dung lượng: 5.689.344 byte.
- SHA-256: `9ED001E1CFE63906A9C44CB081FB539B60B4E98DE8E714133CBE08F07676E559`.
- Snapshot v3: 4 migration, 10 phòng, 7 booking, 45 booking event, 8 lịch sử chuyển phòng, 1 cấu hình tích hợp, 0 inbound receipt.
- `IntegrationSettings.ApiKeyRef` lưu tên biến môi trường `HOTELOPS_API_KEY`, không phải khóa API.
- Backup chỉ chứa `BookingSimulatorDB`; không chứa database HotelOps.

## Khôi phục trên máy khác

Dùng SQL Server 2022 hoặc mới hơn. Trong SQL Server Management Studio, chọn **Databases → Restore Database → Device**, chọn file `.bak`, đặt tên database và điều chỉnh vị trí data/log ở mục **Files**. Chọn database đích mới; không ghi đè database đang dùng.

Nếu chạy SQL, trước hết xem logical file names:

```sql
RESTORE FILELISTONLY
FROM DISK = N'<absolute-path-to-backup>';
```

Sau đó dùng logical names từ kết quả để đặt đường dẫn data/log trên máy đích:

```sql
RESTORE DATABASE [BookingSimulatorDB]
FROM DISK = N'<absolute-path-to-backup>'
WITH MOVE N'<logical-data-name>' TO N'<target-data-path>.mdf',
     MOVE N'<logical-log-name>' TO N'<target-log-path>.ldf',
     CHECKSUM, RECOVERY;
```

SQL Server service account phải có quyền đọc backup và ghi vào thư mục data/log. Không dùng `WITH REPLACE` trên database có dữ liệu cần giữ.

Cấu hình `ConnectionStrings:BookingSimulator` qua cấu hình cục bộ hoặc biến môi trường `ConnectionStrings__BookingSimulator` cho instance đích. Không commit mật khẩu hoặc khóa tích hợp. Schema/migrations và seed đi kèm tại `src/BookingSimulator.Api/Infra/Persistence/`; dữ liệu seed không thay thế snapshot trong file backup.
