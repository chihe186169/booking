# Sửa lỗi khi chạy START.bat trên máy khác

Bạn clone project vào ổ đĩa hay thư mục nào cũng được. Trong tài liệu này, những chỗ viết `<...>` cần thay bằng giá trị trên máy của bạn.

## 1. Chuẩn bị thư mục

Đặt `booking` và `HotelOps` **cạnh nhau trong cùng một thư mục cha**:

```text
<thư mục bất kỳ>\
├── booking\     ← chạy START.bat ở đây
└── HotelOps\
```

Tải mới:

```powershell
git clone https://github.com/chihe186169/booking.git
git clone https://github.com/tuananh65/HotelOps.git
```

### Cập nhật máy đã clone từ trước

Nhánh chính của cả hai repository là `main`. Nhánh `feat/booking-initial` của `booking` đã được đổi tên thành `main`. **Không cần clone lại.**

Nếu máy đã có code mới nhất thì không phải chạy lệnh nào. Khi muốn lấy bản mới:

1. Mở **File Explorer** và vào thư mục `booking` (thư mục có file `START.bat`).
2. Bấm vào **thanh địa chỉ** ở trên cùng, xóa đường dẫn đang hiện, gõ `cmd` rồi nhấn **Enter**. Cửa sổ lệnh hiện ra, đã đứng đúng thư mục.
3. Chạy **từng lệnh**, chờ lệnh chạy xong rồi mới làm lệnh tiếp theo:

   ```powershell
   git fetch origin --prune
   git switch main
   git pull
   ```

   - `git fetch origin --prune`: lấy danh sách nhánh mới nhất từ GitHub.
   - `git switch main`: chuyển sang nhánh `main`.
   - `git pull`: tải code mới nhất về.

4. Làm lại ba bước trên với thư mục `HotelOps`.

Thành công khi lệnh cuối báo `Already up to date` hoặc hiện danh sách file vừa tải về. Nếu có dòng bắt đầu bằng `error:` hoặc `fatal:`, hãy dừng lại, chụp cửa sổ và gửi cho người phụ trách project; đừng xóa file nào.

Từ lần sau chỉ cần chạy `git pull`. Cấu hình đã lưu trên máy (API Key, kết nối SQL) không bị ảnh hưởng.

### Mở cửa sổ lệnh để chạy START.bat

Mở cửa sổ lệnh trong thư mục `booking` như bước 1 và 2 ở trên. Các lệnh `.\START.bat ...` bên dưới đều chạy trong cửa sổ này.

## 2. Tra lỗi theo thông báo

| Thông báo có đoạn | Xem mục |
| :--- | :--- |
| `Chưa có PowerShell 7 (lệnh pwsh)` | [2.1](#21-chưa-có-powershell-7) |
| `Chưa có 'dotnet'`, `'node'`, `Thiếu .NET SDK 10`, `Node.js ... quá cũ` | [2.2](#22-thiếu-hoặc-cũ-net-sdk-nodejs) |
| `cần SQL Server 2022 trở lên (... phiên bản 15)` | [2.3](#23-sql-server-quá-cũ-phiên-bản-15) |
| `Không kết nối được SQL Server` | [2.4](#24-không-kết-nối-được-sql-server) |
| `Cần đúng một thư mục HotelOps cạnh ...` | [2.5](#25-không-tìm-thấy-hotelops) |
| Lỗi khác | [2.6](#26-các-lỗi-khác) |

### 2.1. Chưa có PowerShell 7

```powershell
winget install --id Microsoft.PowerShell --source winget
```

Cài xong, **đóng cửa sổ cũ** rồi chạy lại `START.bat`. Nếu vẫn báo lỗi, khởi động lại máy. Máy không có `winget` thì tải file `.msi` (win-x64) tại https://github.com/PowerShell/PowerShell/releases/latest.

### 2.2. Thiếu hoặc cũ .NET SDK, Node.js

```powershell
winget install --id Microsoft.DotNet.SDK.10 --source winget
winget install --id OpenJS.NodeJS.LTS --source winget
```

Đóng cửa sổ cũ rồi chạy lại. Cần .NET SDK 10.0.402 trở lên và Node.js 22.12+ (hoặc 20.19+).

### 2.3. SQL Server quá cũ (phiên bản 15)

Phiên bản 15 là SQL Server 2019. HotelOps cần SQL Server 2022 (phiên bản 16) trở lên, và chạy thủ công cũng không bỏ qua được yêu cầu này.

Một máy có thể cài nhiều bản SQL Server cùng lúc. Nếu không chỉ định, script thử `localhost` trước nên có thể chọn nhầm bản cũ dù máy đã có bản 2022. Xem các bản đang cài:

```powershell
reg query "HKLM\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL"
```

Ví dụ kết quả:

```text
SQLEXPRESS     REG_SZ    MSSQL15.SQLEXPRESS     ← 2019
MSSQLSERVER    REG_SZ    MSSQL15.MSSQLSERVER    ← 2019
SQL2022        REG_SZ    MSSQL16.SQL2022        ← 2022, dùng bản này
```

Lấy **tên ở cột đầu** của dòng có `MSSQL16` (hoặc số lớn hơn):

```powershell
.\START.bat -SqlServer .\<TÊN>
```

Với ví dụ trên là `.\START.bat -SqlServer .\SQL2022`. Riêng tên `MSSQLSERVER` thì dùng `-SqlServer localhost`.

Chỉ cần làm vậy đến khi chạy thành công một lần. Sau đó script nhớ server, bạn nhấp đúp `START.bat` như bình thường.

Nếu **không có dòng nào** từ `MSSQL16` trở lên, cài thêm SQL Server:

- Máy chưa có instance `SQLEXPRESS`: chạy `winget install --id Microsoft.SQLServer.2022.Express --source winget`, rồi `.\START.bat -SqlServer .\SQLEXPRESS`.
- Máy đã có `SQLEXPRESS` bản cũ: tải bộ cài tại https://www.microsoft.com/sql-server/sql-server-downloads, chọn cài instance mới và đặt tên khác, ví dụ `SQL2022`.

### 2.4. Không kết nối được SQL Server

Thường do dịch vụ SQL Server chưa chạy. Mở **PowerShell bằng quyền Administrator** rồi chạy:

```powershell
Start-Service 'MSSQL$<TÊN>'    # instance có tên, ví dụ 'MSSQL$SQL2022'
Start-Service MSSQLSERVER      # instance mặc định
```

Giữ nguyên dấu nháy đơn ở lệnh đầu. Sau đó chạy lại `.\START.bat -SqlServer .\<TÊN>`.

Nếu dịch vụ không lên được và máy có nhiều instance, hãy kiểm tra xem hai instance có cùng dùng cổng TCP 1433 không. Khi đó chỉ một instance chạy được: dừng instance không dùng (`Stop-Service <tên dịch vụ>`) rồi khởi động instance cần dùng.

### 2.5. Không tìm thấy HotelOps

Thông báo ghi `(thấy 0)` nghĩa là không có HotelOps cạnh thư mục `booking`; `(thấy 2)` trở lên nghĩa là có nhiều bản HotelOps ở đó. Sắp lại thư mục như [mục 1](#1-chuẩn-bị-thư-mục), hoặc chỉ đường dẫn:

```powershell
.\START.bat -HotelOpsRoot "<đường dẫn đầy đủ tới thư mục HotelOps>"
```

Script **không nhớ** đường dẫn này. Mỗi lần chạy `START.bat`, `STOP.bat` hay `RESTART.bat` đều phải truyền lại.

Cần nhiều tham số thì viết liền nhau:

```powershell
.\START.bat -HotelOpsRoot "<đường dẫn HotelOps>" -SqlServer .\<TÊN>
```

### 2.6. Các lỗi khác

| Thông báo có đoạn | Cách xử lý |
| :--- | :--- |
| `Cổng ... đang do tiến trình khác giữ (PID N)` | Một chương trình khác đang dùng cổng đó. Xem bằng `tasklist /fi "PID eq N"`, đóng chương trình rồi chạy lại. |
| `... không khởi động được. Xem log ...` | Mở thư mục `%LOCALAPPDATA%\booking-hotelops-integrated` (dán vào thanh địa chỉ File Explorer), đọc file `.err.log` và `.log` được nêu tên. Vài dòng đầu của lỗi cũng được in ngay phía trên thông báo. Lỗi `schema required` với database mô phỏng được script tự xử lý bằng cách tạo database mô phỏng mới; với database khác, cần nâng schema theo hướng dẫn của HotelOps. |
| `Hai web đã chạy nhưng chưa tích hợp` | Chạy `.\RESTART.bat`. |
| `API Key của hai hệ thống không khớp` | Chạy `pwsh -File scripts/set-hotelops-integration.ps1 -Rotate` để tạo khóa mới cho cả hai bên, rồi `.\RESTART.bat`. Thêm `-HotelOpsRoot` nếu HotelOps không nằm cạnh `booking`. |
| `npm ci thất bại` | Kiểm tra mạng, chạy `.\STOP.bat` rồi chạy lại `.\START.bat`. |
| `Dựng schema vào '...' thất bại` | Đọc nguyên nhân trong thông báo. Tài khoản Windows phải có quyền tạo database. Database dở dang được giữ lại và phải tự xóa trong SSMS trước khi chạy lại; chỉ xóa đúng database vừa tạo dở. |

## 3. Khi chạy thành công

Cửa sổ hiện dòng `Đã tích hợp, thấy ... phòng ...`, rồi mở hai web:

- Booking Simulator: http://localhost:5174
- HotelOps: http://localhost:5173, đăng nhập bằng `sim_manager` hoặc `sim_admin`

Trên máy vừa dựng database mô phỏng, lấy mật khẩu bằng lệnh sau (mật khẩu được chép vào clipboard):

```powershell
pwsh -File scripts/start-integrated.ps1 -CopySimulationPassword
```

Nếu vẫn lỗi, chụp toàn bộ cửa sổ, gồm cả các dòng phía trên chữ `KHỞI ĐỘNG KHÔNG THÀNH CÔNG`, rồi gửi cho người phụ trách project.
