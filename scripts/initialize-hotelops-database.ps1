<#
.SYNOPSIS
Chuẩn bị database HotelOps cho máy chưa có cấu hình. Không bao giờ restore đè, reset hay xóa database.

.DESCRIPTION
- Đã cấu hình ConnectionStrings:HotelOpsDb: giữ nguyên, chỉ kiểm tra database tồn tại.
- Chưa cấu hình: dựng database mô phỏng riêng từ deployment/render-migration.mjs (schema, vai trò, quyền) và nạp
  danh mục giả lập (chi nhánh, tầng, loại phòng, phòng sẵn sàng) cùng hai tài khoản đăng nhập web HotelOps.
  Mật khẩu sinh ngẫu nhiên trên từng máy, chỉ nằm trong User Secrets (Simulation:LoginPassword).
- -Backup <file.bak>: restore file đó vào database mô phỏng CHƯA tồn tại, thay cho việc dựng từ source.
  SQL Server (tài khoản dịch vụ) phải đọc được file.
#>
param(
    [Parameter(Mandatory)][string]$HotelOpsRoot,
    [Parameter(Mandatory)][string]$SqlServer,
    [string]$Database = 'HotelOpsCompactSimulationTest',
    [string]$Backup,
    [string]$SecretsRoot = (Join-Path $env:APPDATA 'Microsoft\UserSecrets')
)

$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'user-secrets.ps1')
$secretsPath = Get-ProjectSecretsPath (Join-Path $HotelOpsRoot 'src\HotelOps.Api\HotelOps.Api.csproj') $SecretsRoot
$secrets = Read-Secrets $secretsPath

function Save-Secret([string]$name, [string]$value) {
    $secrets[$name] = $value
    Save-Secrets $secretsPath $secrets
}

function Open-Sql([string]$server, [string]$catalog) {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new()
    $builder['Data Source'] = $server
    $builder['Initial Catalog'] = $catalog
    $builder['Integrated Security'] = $true
    $builder['TrustServerCertificate'] = $true
    $builder['Pooling'] = $false
    $connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    $connection.Open()
    $connection
}

function Invoke-Sql($connection, [string]$text, [hashtable]$parameters = @{}) {
    $command = $connection.CreateCommand()
    $command.CommandTimeout = 300
    $command.CommandText = $text
    foreach ($name in $parameters.Keys) { [void]$command.Parameters.AddWithValue("@$name", $parameters[$name]) }
    # Đọc hết mọi result set để lỗi ở câu lệnh phía sau không bị bỏ qua.
    $reader = $command.ExecuteReader()
    try { do { while ($reader.Read()) { $reader.GetValue(0) } } while ($reader.NextResult()) }
    finally { $reader.Dispose() }
}

$configured = [string]$secrets['ConnectionStrings:HotelOpsDb']
if ($env:ConnectionStrings__HotelOpsDb) { $configured = $env:ConnectionStrings__HotelOpsDb }

if ($configured) {
    $target = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($configured)
    $server = $target.DataSource
    $name = $target.InitialCatalog
    # Database do chính script này quản lý thì được phép dựng tiếp; database khác chỉ đọc để kiểm tra.
    if ($name -ne $Database) {
        $master = [System.Data.SqlClient.SqlConnection]::new($configured)
        try { $master.Open() }
        catch { throw "HotelOps đang cấu hình database '$name' trên '$server' nhưng không mở được. Script không tự đổi cấu hình; sửa ConnectionStrings:HotelOpsDb trong '$secretsPath' rồi chạy lại." }
        finally { $master.Dispose() }
        if ($Backup) { throw "Bỏ -Backup: HotelOps đã có database '$name', script không restore đè." }
        "HotelOps dùng database đã cấu hình '$name' (không thay đổi)."
        return
    }
}
else { $server = $SqlServer; $name = $Database }

# SchemaGate của HotelOps chỉ chấp nhận tên bắt đầu bằng HotelOpsCompact; dựng schema rỗng cần thêm chữ Test.
if ($name -cnotmatch '^HotelOpsCompact[A-Za-z0-9_]*Test[A-Za-z0-9_]*$') {
    throw "Tên database mô phỏng phải có dạng HotelOpsCompact...Test... (nhận được '$name')."
}

$master = Open-Sql $server 'master'
try {
    $exists = (Invoke-Sql $master "SELECT CASE WHEN DB_ID(@name) IS NULL THEN 0 ELSE 1 END" @{ name = $name }) -eq 1
    if ($Backup) {
        if ($exists) { throw "Database '$name' đã tồn tại; không restore đè. Bỏ -Backup, hoặc chọn tên khác bằng -HotelOpsDatabase." }
        if ($Backup -notlike '*.bak') { throw "-Backup cần file .bak. Gói .bak.enc trong deployment/database phải được giải mã bằng khóa riêng trước (deployment/database-package.mjs)." }
        $disk = (Resolve-Path $Backup).Path.Replace("'", "''")
        Invoke-Sql $master "RESTORE VERIFYONLY FROM DISK=N'$disk'"
        $command = $master.CreateCommand()
        $command.CommandText = "RESTORE FILELISTONLY FROM DISK=N'$disk'"
        $files = [System.Data.DataTable]::new()
        $reader = $command.ExecuteReader(); $files.Load($reader); $reader.Dispose()
        $folder = [string](Invoke-Sql $master "SELECT CONVERT(nvarchar(260),SERVERPROPERTY('InstanceDefaultDataPath'))")
        $index = 0
        $moves = foreach ($file in $files.Rows) {
            $index++
            $extension = if ($file.Type -eq 'L') { 'ldf' } else { 'mdf' }
            "MOVE N'$($file.LogicalName.Replace("'", "''"))' TO N'$folder${name}_$index.$extension'"
        }
        Invoke-Sql $master "RESTORE DATABASE [$name] FROM DISK=N'$disk' WITH $($moves -join ', ')"
        "Đã restore backup vào database mới '$name'. Tài khoản đăng nhập là tài khoản có trong backup."
    }
    elseif (-not $exists) {
        $major = [int](Invoke-Sql $master "SELECT CONVERT(int,SERVERPROPERTY('ProductMajorVersion'))")
        if ($major -lt 16) { throw "Dựng database HotelOps cần SQL Server 2022 trở lên (máy chủ '$server' là phiên bản $major)." }
        $script = (node (Join-Path $HotelOpsRoot 'deployment\render-migration.mjs') schema-only $name) -join "`n"
        if ($LASTEXITCODE -ne 0) {
            throw 'Không sinh được script schema HotelOps. HotelOps bản mới chỉ cho dựng schema rỗng trong Docker CI (Linux), nên không dựng được database mô phỏng trên Windows. Dùng database HotelOps đã có đủ schema, hoặc restore backup bằng -HotelOpsBackup <file.bak>.'
        }
        # Kết nối đã trỏ đúng database mới. Một patch của HotelOps có thể mang sẵn "USE [database khác]" + GO;
        # giữ lại thì batch bị cắt đôi (lỗi cú pháp) hoặc chạy nhầm database.
        $script = [regex]::Replace($script, '(?im)^[ \t]*USE[ \t]+\[[^\]\r\n]+\][ \t]*;?[ \t]*\r?\n[ \t]*GO[ \t]*\r?$', '')
        Invoke-Sql $master "CREATE DATABASE [$name]"
        $connection = Open-Sql $server $name
        try {
            # Script viết cho sqlcmd: tách theo GO và bỏ các dòng lệnh ":" của sqlcmd.
            foreach ($batch in [regex]::Split($script, '(?im)^\s*GO\s*\r?$')) {
                $text = [regex]::Replace($batch, '(?m)^:.*$', '')
                if (-not [string]::IsNullOrWhiteSpace($text)) { Invoke-Sql $connection $text | Out-Null }
            }
        }
        catch { throw "Dựng schema vào '$name' thất bại: $($_.Exception.Message) Database dở dang được giữ lại; tự xóa nó trước khi chạy lại." }
        finally { $connection.Dispose() }
        "Đã tạo database '$name' từ script trong repository HotelOps."
    }
}
finally { $master.Dispose() }

$connection = Open-Sql $server $name
try {
    $ready = (Invoke-Sql $connection "SELECT CASE WHEN OBJECT_ID('dbo.branches') IS NULL THEN 0 ELSE 1 END") -eq 1
    if (-not $ready) { throw "Database '$name' đã tồn tại nhưng không có schema HotelOps. Script không xóa hay ghi đè; chọn tên khác bằng -HotelOpsDatabase." }
    $empty = (Invoke-Sql $connection "SELECT CASE WHEN EXISTS(SELECT 1 FROM branches) OR EXISTS(SELECT 1 FROM users) THEN 0 ELSE 1 END") -eq 1
    if ($empty -and -not $Backup) {
        $password = [string]$secrets['Simulation:LoginPassword']
        if (-not $password) {
            $password = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(15)).Replace('+', 'x').Replace('/', 'y') + '!a1'
            # Lưu trước khi tạo tài khoản để không có tài khoản nào mang mật khẩu bị mất.
            Save-Secret 'Simulation:LoginPassword' $password
        }
        # Định dạng PasswordHasher v3 của ASP.NET Core Identity: PBKDF2-HMAC-SHA512.
        $salt = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(16)
        $subkey = [System.Security.Cryptography.Rfc2898DeriveBytes]::Pbkdf2($password, $salt, 100000, [System.Security.Cryptography.HashAlgorithmName]::SHA512, 32)
        $header = [byte[]](1, 0, 0, 0, 2, 0, 1, 0x86, 0xA0, 0, 0, 0, 16)
        $hash = [Convert]::ToBase64String([byte[]]($header + $salt + $subkey))
        Invoke-Sql $connection @'
SET XACT_ABORT ON;
BEGIN TRANSACTION;

INSERT INTO users(employee_code,username,full_name,employment_status,account_status,password_hash) VALUES
 (N'SIM001',N'sim_admin',N'Quản trị mô phỏng','ACTIVE','ACTIVE',@hash),
 (N'SIM002',N'sim_manager',N'Quản lý vận hành mô phỏng','ACTIVE','ACTIVE',@hash);
DECLARE @admin bigint=(SELECT user_id FROM users WHERE username=N'sim_admin');
DECLARE @manager bigint=(SELECT user_id FROM users WHERE username=N'sim_manager');

INSERT INTO branches(code,name) VALUES (N'SIM01',N'Chi nhánh mô phỏng 1'),(N'SIM02',N'Chi nhánh mô phỏng 2');
INSERT INTO user_roles(user_id,role_id,branch_id)
 SELECT @admin,role_id,NULL FROM roles WHERE code='SYS_ADMIN';
INSERT INTO user_roles(user_id,role_id,branch_id)
 SELECT @manager,r.role_id,b.branch_id FROM roles r CROSS JOIN branches b WHERE r.code='OPERATION_MANAGER';
INSERT INTO memberships(branch_id,user_id,kind) SELECT branch_id,@manager,'BRANCH_ACCESS' FROM branches;

INSERT INTO locations(branch_id,kind,code,name,floor_number)
 SELECT b.branch_id,'FLOOR',CONCAT(N'F',f.n),CONCAT(N'Tầng ',f.n),f.n FROM branches b CROSS JOIN (VALUES(1),(2)) f(n);
INSERT INTO room_types(branch_id,code,name,capacity)
 SELECT b.branch_id,t.code,t.name,t.capacity FROM branches b CROSS JOIN
 (VALUES(N'STD',N'Standard',2),(N'SUP',N'Superior',2),(N'DLX',N'Deluxe',3)) t(code,name,capacity);
-- Phòng phải vào DIRTY, có mốc baseline cùng turnover rồi mới được chuyển sang READY.
INSERT INTO rooms(branch_id,location_id,room_type_id,code,operational_status)
 SELECT l.branch_id,l.location_id,t.room_type_id,CONCAT(l.floor_number,'0',n.n),'DIRTY'
 FROM locations l CROSS JOIN (VALUES(1,N'STD'),(2,N'STD'),(3,N'SUP'),(4,N'DLX')) n(n,type)
 JOIN room_types t ON t.branch_id=l.branch_id AND t.code=n.type;
INSERT INTO room_events(branch_id,room_id,turnover_no,event_type,actor_user_id,operation_key)
 SELECT branch_id,room_id,turnover_no,'ADMIN_BASELINE_RESET',@admin,NEWID() FROM rooms;
UPDATE rooms SET operational_status='READY';

COMMIT;
'@ @{ hash = $hash }
        "Đã nạp danh mục mô phỏng và tài khoản sim_admin, sim_manager."
    }
}
finally { $connection.Dispose() }

if (-not $configured) {
    Save-Secret 'ConnectionStrings:HotelOpsDb' "Server=$server;Database=$name;Integrated Security=True;TrustServerCertificate=True"
}
"Database HotelOps sẵn sàng: '$name'."
