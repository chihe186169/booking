#Requires -Version 7.2
<#
.SYNOPSIS
Một lệnh để cài đặt (lần đầu) và khởi động HotelOps cùng Booking Simulator ở chế độ tích hợp.

.DESCRIPTION
Hai repository mặc định nằm cạnh nhau; -HotelOpsRoot chỉ đường dẫn khác. Script kiểm tra .NET SDK, Node.js và
SQL Server; cài dependencies còn thiếu; sinh hoặc dùng lại API Key trong User Secrets; chuẩn bị database còn
thiếu của HotelOps; khởi động hai API và hai web; chờ tới khi Booking đọc được phòng từ HotelOps. Database đã
có không bị reset hay ghi đè. Booking Simulator không dùng database.
Tác vụ nền, email và AI của HotelOps bị tắt để không tự ghi dữ liệu. Tiến trình đang chạy của chính hai project
được dùng lại; -Restart dừng rồi chạy lại (cần sau khi đổi code backend), -Stop chỉ dừng.
Database của HotelOps được chọn theo thứ tự: (1) HotelOps API đang chạy sẵn thì không đụng tới database;
(2) database đã cấu hình cho HotelOps (biến môi trường hoặc User Secrets, không tính database mô phỏng);
(3) database HotelOps tìm thấy trên SQL Server của máy: một thì dùng, nhiều thì hỏi một lần và nhớ;
(4) không có thì dựng database mô phỏng. Database tìm được chỉ truyền cho HotelOps qua biến môi trường của tiến
trình: không ghi cấu hình HotelOps, không dựng hay sửa schema. -ExistingDatabase <tên> chỉ định database;
-UseSimulationDatabase bỏ qua bước tìm và dùng database mô phỏng.
-CopySimulationPassword chép mật khẩu của sim_admin/sim_manager (web HotelOps) vào clipboard.
-OpenBrowser mở hai web bằng trình duyệt mặc định sau khi đã tích hợp (START.bat và RESTART.bat dùng).
Log nằm ngoài repository, trong %LOCALAPPDATA%\booking-hotelops-integrated.
#>
param(
    [string]$HotelOpsRoot,
    [string]$SqlServer,
    [string]$HotelOpsDatabase = 'HotelOpsCompactSimulationTest',
    [string]$HotelOpsBackup,
    [string]$ExistingDatabase,
    [switch]$UseSimulationDatabase,
    [int]$HotelOpsApiPort = 5081,
    [int]$HotelOpsWebPort = 5173,
    [int]$BookingApiPort = 5220,
    [int]$BookingWebPort = 5174,
    [switch]$CopySimulationPassword,
    [switch]$OpenBrowser,
    [switch]$Restart,
    [switch]$Stop
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'user-secrets.ps1')
. (Join-Path $PSScriptRoot 'find-hotelops-database.ps1')

$booking = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$marker = 'src\HotelOps.Api\HotelOps.Api.csproj'
if (-not $HotelOpsRoot) {
    $siblings = @(Get-ChildItem (Split-Path $booking) -Directory | Where-Object { Test-Path (Join-Path $_.FullName $marker) })
    if ($siblings.Count -ne 1) {
        throw "Cần đúng một thư mục HotelOps cạnh '$booking' (thấy $($siblings.Count)). Clone HotelOps vào đó hoặc truyền -HotelOpsRoot <đường dẫn>."
    }
    $HotelOpsRoot = $siblings[0].FullName
}
if (-not (Test-Path (Join-Path $HotelOpsRoot $marker))) { throw "'$HotelOpsRoot' không phải thư mục repository HotelOps." }
$hotelOps = (Resolve-Path $HotelOpsRoot).Path

$logName = 'booking-hotelops-integrated'
if ($BookingApiPort -ne 5220) { $logName += "-$BookingApiPort" }
$logs = Join-Path $env:LOCALAPPDATA $logName
$ports = $HotelOpsApiPort, $HotelOpsWebPort, $BookingApiPort, $BookingWebPort

$bookingProject = Join-Path $booking 'src\BookingSimulator.Api'
$bookingCsproj = Join-Path $bookingProject 'BookingSimulator.Api.csproj'
$hotelOpsCsproj = Join-Path $hotelOps $marker

if ($CopySimulationPassword) {
    $password = (Read-Secrets (Get-ProjectSecretsPath $hotelOpsCsproj))['Simulation:LoginPassword']
    if (-not $password) { throw 'Máy này không có tài khoản mô phỏng (HotelOps đang dùng database cấu hình sẵn hoặc khôi phục từ backup).' }
    Set-Clipboard $password
    'Đã chép mật khẩu vào clipboard. Tên đăng nhập: sim_manager (vận hành) hoặc sim_admin (quản trị).'
    return
}

# Chỉ coi là "của mình" khi dòng lệnh trỏ vào một trong hai repository.
function Get-PortOwner([int]$port) {
    $listener = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $listener) { return $null }
    $command = [string](Get-CimInstance Win32_Process -Filter "ProcessId=$($listener.OwningProcess)").CommandLine
    $ours = $command.IndexOf("$booking\", [StringComparison]::OrdinalIgnoreCase) -ge 0 -or
        $command.IndexOf("$hotelOps\", [StringComparison]::OrdinalIgnoreCase) -ge 0
    [pscustomobject]@{ Id = $listener.OwningProcess; Ours = $ours }
}

if ($Stop -or $Restart) {
    foreach ($port in $ports) {
        $owner = Get-PortOwner $port
        if ($owner -and $owner.Ours) {
            Stop-Process -Id $owner.Id -Confirm:$false
            Wait-Process -Id $owner.Id -Timeout 20 -ErrorAction SilentlyContinue
            "Đã dừng tiến trình ở cổng $port."
        }
    }
    if ($Stop) { return }
}

foreach ($port in $ports) {
    $owner = Get-PortOwner $port
    if ($owner -and -not $owner.Ours) { throw "Cổng $port đang do tiến trình khác giữ (PID $($owner.Id)). Chưa khởi động gì." }
}

# --- Công cụ cần có ---
foreach ($tool in 'dotnet', 'node', 'npm') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "Chưa có '$tool'. Cài .NET SDK 10 (https://dotnet.microsoft.com/download) và Node.js 22 LTS (https://nodejs.org), mở lại PowerShell rồi chạy lại."
    }
}
foreach ($directory in $booking, $hotelOps) {
    Push-Location $directory
    try { $sdk = dotnet --version 2>$null; $sdkFailed = $LASTEXITCODE -ne 0 }
    finally { Pop-Location }
    if ($sdkFailed -or [int]($sdk -split '\.')[0] -lt 10) { throw "Thiếu .NET SDK 10 phù hợp cho '$directory' (xem global.json)." }
}
$node = [version]((node --version).TrimStart('v') -split '-')[0]
if (-not (($node.Major -eq 20 -and $node -ge [version]'20.19') -or $node -ge [version]'22.12')) {
    throw "Node.js $node quá cũ; cần 20.19+ hoặc 22.12+."
}

# --- Khóa tích hợp và PMS Integrated ---
$baseUrl = "http://127.0.0.1:$HotelOpsApiPort"
$bookingSecrets = Read-Secrets (Get-ProjectSecretsPath $bookingCsproj)
$configuredUrl =[string]$bookingSecrets['Integration:HotelOps:BaseUrl']
if ($configuredUrl) {
    $uri = [uri]$configuredUrl
    if ($uri.Host -notin 'localhost', '127.0.0.1' -or $uri.Port -ne $HotelOpsApiPort) {
        throw "Booking đang trỏ HotelOps tới '$configuredUrl' nhưng lần chạy này dùng $baseUrl. Script không tự đổi; sửa bằng: pwsh -File scripts/set-hotelops-integration.ps1 -BaseUrl $baseUrl"
    }
}
$integration = @{ HotelOpsRoot = $hotelOps }
if (-not $configuredUrl) { $integration.BaseUrl = $baseUrl }
& (Join-Path $PSScriptRoot 'set-hotelops-integration.ps1') @integration

# --- Khóa đồng bộ HotelOps -> Booking ---
# Chỉ ghi User Secrets của Booking. HotelOps nhận khóa qua biến môi trường của chính tiến trình do script khởi động,
# không ghi vào cấu hình HotelOps và không in ra.
$bookingSecretsPath = Get-ProjectSecretsPath $bookingCsproj
$bookingSecrets = Read-Secrets $bookingSecretsPath
$syncKey = [string]$bookingSecrets['Integration:BookingSync:ApiKey']
if ($syncKey -and $syncKey.Length -lt 32) {
    throw 'Integration:BookingSync:ApiKey của Booking ngắn hơn 32 ký tự nên HotelOps sẽ từ chối. Chưa ghi gì. Đặt khóa dài hơn bằng dotnet user-secrets (xem README).'
}
if (-not $syncKey) {
    $syncKey = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
    $bookingSecrets['Integration:BookingSync:ApiKey'] = $syncKey
    Save-Secrets $bookingSecretsPath $bookingSecrets
}

# --- Database HotelOps ---
# Thứ tự: HotelOps đang chạy > database HotelOps đã cấu hình > database HotelOps tìm thấy trên máy > mô phỏng.
function Get-SqlMajorVersion([string]$server) {
    try { [int]@(Read-SqlRows $server 'master' "SELECT CONVERT(int,SERVERPROPERTY('ProductMajorVersion')) AS major")[0].major }
    catch { 0 }
}

$bookingSecretsPath = Get-ProjectSecretsPath $bookingCsproj
$configured = [string](Read-Secrets (Get-ProjectSecretsPath $hotelOpsCsproj))['ConnectionStrings:HotelOpsDb']
if ($env:ConnectionStrings__HotelOpsDb) { $configured = $env:ConnectionStrings__HotelOpsDb }
$configuredServer = ''
$configuredName = ''
if ($configured) {
    $target = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($configured)
    $configuredServer = [string]$target['Data Source']
    $configuredName = [string]$target['Initial Catalog']
}
# Database mô phỏng do script tạo không được coi là database HotelOps của người dùng.
$configuredIsOwn = $configured -and $configuredName -notlike "$HotelOpsDatabase*"

$hotelOpsConnection = @{}
$databaseMode = 'simulation'
$discovered = @()

function Use-HotelOpsDatabase($chosen) {
    # Chỉ truyền cho tiến trình HotelOps qua biến môi trường; nhớ lựa chọn ở User Secrets của Booking.
    $script:databaseMode = 'existing'
    $script:hotelOpsConnection.ConnectionStrings__HotelOpsDb = "Server=$($chosen.Server);Database=$($chosen.Database);Integrated Security=True;TrustServerCertificate=True"
    $memory = Read-Secrets $bookingSecretsPath
    $memory['Integration:HotelOps:DatabaseServer'] = $chosen.Server
    $memory['Integration:HotelOps:Database'] = $chosen.Database
    Save-Secrets $bookingSecretsPath $memory
    "HotelOps dùng database '$($chosen.Database)' trên '$($chosen.Server)' (không ghi cấu hình HotelOps, không sửa schema)."
}

if (Get-PortOwner $HotelOpsApiPort) {
    $databaseMode = 'running'
    "HotelOps đang chạy ở cổng ${HotelOpsApiPort}: chỉ kết nối qua API, không kiểm tra hay chọn database."
}
else {
    $askSimulation = $HotelOpsBackup -or $PSBoundParameters.ContainsKey('HotelOpsDatabase') -or
        $UseSimulationDatabase
    $chosen = $null
    if ($env:ConnectionStrings__HotelOpsDb) { $databaseMode = if ($configuredIsOwn) { 'configured' } else { 'simulation' } }
    elseif (-not $askSimulation -and ($ExistingDatabase -or -not $configuredIsOwn)) {
        $servers = if ($SqlServer) { @($SqlServer) } else { @(Get-LocalSqlServers) }
        $exclude = if ($ExistingDatabase) { '' } else { $HotelOpsDatabase }
        $found = @(Find-HotelOpsDatabases $servers $exclude |
            Where-Object { -not $ExistingDatabase -or $_.Database -eq $ExistingDatabase })
        if ($ExistingDatabase -and -not $found) {
            throw "Không thấy database HotelOps '$ExistingDatabase' có tài khoản trên $($servers -join ', '). Kiểm tra tên, hoặc thêm -SqlServer <tên>."
        }
        if ($ExistingDatabase) { $chosen = $found | Select-Object -First 1 }
        elseif ($found.Count -gt 0) {
            # Database nào dùng được phụ thuộc code HotelOps hiện tại: kiểm tra sau khi build, bằng chính HotelOps.
            $discovered = $found
            $databaseMode = 'discover'
        }
    }
    elseif ($configuredIsOwn) { $databaseMode = 'configured' }

    if ($chosen) { Use-HotelOpsDatabase $chosen }
    elseif ($databaseMode -eq 'discover') { "Tìm thấy $($discovered.Count) database HotelOps trên máy; sẽ kiểm tra database nào tương thích với code HotelOps hiện tại." }
    else {
        if ($databaseMode -eq 'configured') {
            # Database người dùng đã cấu hình: chỉ kiểm tra mở được, không đổi gì.
            $SqlServer = $configuredServer
        }
        else {
            if (-not $SqlServer) { $SqlServer = $configuredServer }
            if (-not $SqlServer) {
                # Dựng database HotelOps cần SQL Server 2022 (16) trở lên.
                $candidates = @(Get-LocalSqlServers)
                $SqlServer = $candidates | Where-Object { (Get-SqlMajorVersion $_) -ge 16 } | Select-Object -First 1
                if (-not $SqlServer) { $SqlServer = $candidates | Where-Object { (Get-SqlMajorVersion $_) -gt 0 } | Select-Object -First 1 }
            }
            if (-not $SqlServer -or (Get-SqlMajorVersion $SqlServer) -eq 0) {
                throw 'Không kết nối được SQL Server bằng Windows Authentication. Cài SQL Server 2022 Developer/Express, bật dịch vụ, rồi chạy lại (instance khác mặc định: thêm -SqlServer <tên>).'
            }
        }
        $database = @{ HotelOpsRoot = $hotelOps; SqlServer = $SqlServer; Database = $HotelOpsDatabase }
        if ($HotelOpsBackup) { $database.Backup = $HotelOpsBackup }
        & (Join-Path $PSScriptRoot 'initialize-hotelops-database.ps1') @database
    }
}

# --- Dependencies web (dotnet build tự restore package) ---
function Install-WebDependencies([int]$port, [string]$directory) {
    if (Get-PortOwner $port) { return }
    $installed = Join-Path $directory 'node_modules\.package-lock.json'
    $current = (Test-Path (Join-Path $directory 'node_modules\vite\bin\vite.js')) -and (Test-Path $installed) -and
        (Get-Item $installed).LastWriteTimeUtc -ge (Get-Item (Join-Path $directory 'package-lock.json')).LastWriteTimeUtc
    if ($current) { return }
    "Đang cài dependencies trong $directory ..."
    Push-Location $directory
    try { npm ci --no-audit --no-fund; if ($LASTEXITCODE -ne 0) { throw "npm ci thất bại trong $directory." } }
    finally { Pop-Location }
}
Install-WebDependencies $HotelOpsWebPort (Join-Path $hotelOps 'frontend')
Install-WebDependencies $BookingWebPort (Join-Path $booking 'web')

# --- Khởi động ---
New-Item -ItemType Directory -Force $logs | Out-Null

function Start-Service-OnPort([int]$port, [string]$name, [string]$file, [string[]]$arguments, [string]$directory, [hashtable]$variables, [string]$probe) {
    if (Get-PortOwner $port) { "$name đang chạy ở cổng $port, dùng lại."; return }
    $saved = @{}
    try {
        foreach ($key in $variables.Keys) {
            $saved[$key] = [Environment]::GetEnvironmentVariable($key)
            [Environment]::SetEnvironmentVariable($key, [string]$variables[$key])
        }
        $start = @{ FilePath = $file; WorkingDirectory = $directory; WindowStyle = 'Hidden'; PassThru = $true
            RedirectStandardOutput = (Join-Path $logs "$name.log"); RedirectStandardError = (Join-Path $logs "$name.err.log") }
        if ($arguments) { $start.ArgumentList = $arguments }
        $process = Start-Process @start
    }
    finally {
        foreach ($key in $saved.Keys) {
            if ($null -eq $saved[$key]) { Remove-Item "env:$key" -ErrorAction SilentlyContinue }
            else { [Environment]::SetEnvironmentVariable($key, $saved[$key]) }
        }
    }
    # Lần đầu API có thể khởi động chậm nên chờ lâu hơn bình thường.
    foreach ($attempt in 1..360) {
        if ($process.HasExited) { break }
        try { Invoke-WebRequest $probe -TimeoutSec 3 -SkipHttpErrorCheck | Out-Null; "$name đã chạy ở cổng $port."; return }
        catch { Start-Sleep -Milliseconds 500 }
    }
    # In luôn phần đầu lỗi: người chạy bằng START.bat không phải đi tìm file log.
    Get-Content (Join-Path $logs "$name.err.log") -TotalCount 15 | Out-Host
    Get-Content (Join-Path $logs "$name.log") -Tail 10 | Out-Host
    throw "$name không khởi động được. Xem log $name.log và $name.err.log trong $logs."
}

function Build-Project([int]$port, [string]$project) {
    if (Get-PortOwner $port) { return }
    dotnet build $project --nologo -v quiet
    if ($LASTEXITCODE -ne 0) { throw "Build $project thất bại." }
}

$development = @{ ASPNETCORE_ENVIRONMENT = 'Development'; DOTNET_ENVIRONMENT = 'Development' }

Build-Project $HotelOpsApiPort $hotelOpsCsproj
$hotelOpsOutput = Join-Path $hotelOps 'src\HotelOps.Api\bin\Debug\net10.0'

if ($databaseMode -eq 'discover') {
    $probePort = $HotelOpsApiPort + 10
    if (Get-PortOwner $probePort) { throw "Cổng $probePort (dùng để kiểm tra database) đang bị chiếm. Giải phóng cổng hoặc chỉ định database bằng -ExistingDatabase <tên>." }
    $keys = Join-Path $hotelOps 'artifacts\local-runtime\Development-keys'
    $accepted = @()
    foreach ($candidate in $discovered) {
        $connection = "Server=$($candidate.Server);Database=$($candidate.Database);Integrated Security=True;TrustServerCertificate=True"
        if (Test-HotelOpsAcceptsDatabase $hotelOpsOutput $connection $probePort $keys) { $accepted += $candidate }
        else { Write-Host "Bỏ qua '$($candidate.Database)': HotelOps hiện tại từ chối schema của database này." }
    }
    if ($accepted.Count -gt 0) {
        $memory = Read-Secrets $bookingSecretsPath
        Use-HotelOpsDatabase (Select-HotelOpsDatabase $accepted $memory['Integration:HotelOps:DatabaseServer'] $memory['Integration:HotelOps:Database'])
    }
    else {
        Write-Host ''
        Write-Host 'Không database HotelOps nào trên máy có đủ schema mà code HotelOps hiện tại yêu cầu (HotelOps\database\patches). Booking không tự sửa database của HotelOps.'
        Write-Host 'Muốn dùng tài khoản cũ: nâng schema database theo quy trình migration của HotelOps (sao lưu trước), hoặc đưa code HotelOps về bản khớp với database, rồi chạy RESTART.bat.'
        Write-Host ''
        $databaseMode = 'simulation'
        & (Join-Path $PSScriptRoot 'initialize-hotelops-database.ps1') -HotelOpsRoot $hotelOps -SqlServer $discovered[0].Server -Database $HotelOpsDatabase
    }
}
function Start-HotelOpsApi {
    Start-Service-OnPort $HotelOpsApiPort 'hotelops-api' 'dotnet' @(('"' + (Join-Path $hotelOpsOutput 'HotelOps.Api.dll') + '"'), '--urls', $baseUrl) $hotelOpsOutput ($development + $hotelOpsConnection + @{
        AllowedHosts = 'localhost;127.0.0.1'
        BookingSync__BaseUrl = "http://127.0.0.1:$BookingApiPort"
        BookingSync__ApiKey = $syncKey
        Compact__WorkerEnabled = 'false'
        Compact__CleaningOverdueEnabled = 'false'
        Compact__AutoEndShiftsEnabled = 'false'
        Email__Enabled = 'false'
        Email__AllowLiveDelivery = 'false'
        Email__DataProtectionKeysPath = (Join-Path $hotelOps 'artifacts\local-runtime\Development-keys')
        AI__Enabled = 'false'
    }) "$baseUrl/health"
}

$schemaPattern = '(schema|contract) required'   # HotelOps đổi nội dung thông báo theo từng contract.
function Test-SchemaRejected { Select-String -Path (Join-Path $logs 'hotelops-api.err.log') -Pattern $schemaPattern -Quiet }

$started = $false
try { Start-HotelOpsApi; $started = $true } catch { $startError = $_ }

if (-not $started) {
    # HotelOps đổi schema thì database mô phỏng tạo từ trước bị từ chối. Chỉ database mô phỏng do script quản lý
    # mới được thay, bằng một database mới; database cũ giữ nguyên, database khác không đụng tới.
    $secretsPath = Get-ProjectSecretsPath $hotelOpsCsproj
    $secrets = Read-Secrets $secretsPath
    $configured = [string]$secrets['ConnectionStrings:HotelOpsDb']
    $schemaRejected = Test-SchemaRejected
    if ($schemaRejected -and $databaseMode -ne 'simulation') {
        Write-Host ''
        Write-Host 'HotelOps từ chối database đang dùng: database này chưa có đủ schema mà code HotelOps hiện tại yêu cầu (các patch mới trong HotelOps\database\patches).'
        Write-Host 'Booking không tự sửa database của HotelOps. Chọn một trong các cách:'
        Write-Host '  1. Nâng schema database theo quy trình migration của HotelOps (sao lưu trước), rồi chạy lại RESTART.bat.'
        Write-Host '  2. Đưa code HotelOps về đúng phiên bản khớp với database này (git checkout bên HotelOps), rồi chạy lại RESTART.bat.'
        Write-Host '  3. Chỉ để thử tích hợp: .\RESTART.bat -UseSimulationDatabase -- dùng database mô phỏng dựng từ code HotelOps hiện tại (chỉ có sim_admin, sim_manager).'
        Write-Host ''
    }
    $outdated = $databaseMode -eq 'simulation' -and $configured -and -not $env:ConnectionStrings__HotelOpsDb -and $schemaRejected
    if (-not $outdated) { throw $startError }
    $current = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($configured)
    if ($current.InitialCatalog -notlike "$HotelOpsDatabase*") { throw $startError }

    $fresh = '{0}_{1:yyyyMMddHHmmss}' -f $HotelOpsDatabase, (Get-Date)
    "Database mô phỏng '$($current.InitialCatalog)' có schema cũ. Tạo database mới '$fresh' (database cũ được giữ nguyên) ..."
    $secrets.Remove('ConnectionStrings:HotelOpsDb')
    Save-Secrets $secretsPath $secrets
    try {
        & (Join-Path $PSScriptRoot 'initialize-hotelops-database.ps1') -HotelOpsRoot $hotelOps -SqlServer $current.DataSource -Database $fresh
    }
    catch {
        # Dựng database mới thất bại thì trả lại cấu hình cũ, không để HotelOps mất connection string.
        $failure = $_
        $secrets = Read-Secrets $secretsPath
        $secrets['ConnectionStrings:HotelOpsDb'] = $configured
        Save-Secrets $secretsPath $secrets
        throw $failure
    }
    Start-HotelOpsApi
}

Start-Service-OnPort $HotelOpsWebPort 'hotelops-web' 'node' @(('"' + (Join-Path $hotelOps 'frontend\node_modules\vite\bin\vite.js') + '"'), '--host', '127.0.0.1', '--port', "$HotelOpsWebPort", '--strictPort') (Join-Path $hotelOps 'frontend') @{
    API_PROXY_TARGET = $baseUrl
} "http://127.0.0.1:$HotelOpsWebPort/"

$bookingApi = "http://localhost:$BookingApiPort"
Build-Project $BookingApiPort $bookingCsproj
Start-Service-OnPort $BookingApiPort 'booking-api' 'dotnet' @(('"' + (Join-Path $bookingProject 'bin\Debug\net10.0\BookingSimulator.Api.dll') + '"')) $bookingProject ($development + @{
    ASPNETCORE_URLS = $bookingApi
}) "$bookingApi/api/rooms"

Start-Service-OnPort $BookingWebPort 'booking-web' 'node' @(('"' + (Join-Path $booking 'web\node_modules\vite\bin\vite.js') + '"'), '--host', '127.0.0.1', '--port', "$BookingWebPort", '--strictPort') (Join-Path $booking 'web') @{
    BOOKING_SIMULATOR_API_URL = $bookingApi
} "http://127.0.0.1:$BookingWebPort/"

# --- Booking không gọi HotelOps: phòng chỉ có sau khi HotelOps đẩy sang qua /api/sync/rooms ---
$response = Invoke-WebRequest "$bookingApi/api/rooms" -TimeoutSec 30 -SkipHttpErrorCheck
if ($response.StatusCode -eq 200) {
    $rooms = @(($response.Content | ConvertFrom-Json).rooms)
    $branches = @($rooms | ForEach-Object { $_.room.branchCode } | Sort-Object -Unique)
    "Booking đã nhận $($rooms.Count) phòng ở $($branches.Count) chi nhánh từ HotelOps."
}
else {
    'Booking đã chạy nhưng chưa nhận phòng từ HotelOps (HotelOps đẩy sang mỗi vài giây). Chờ vài giây rồi mở lại; nếu HotelOps đã chạy từ trước khi có khóa đồng bộ thì chạy lại với -Restart.'
}
"Booking: http://localhost:$BookingWebPort · HotelOps: http://localhost:$HotelOpsWebPort"
if ($databaseMode -eq 'running') { 'Đăng nhập web HotelOps bằng tài khoản của database mà HotelOps đang chạy dùng.' }
elseif ($databaseMode -in 'existing', 'configured') { 'Đăng nhập web HotelOps bằng tài khoản bạn vẫn dùng.' }
elseif ((Read-Secrets (Get-ProjectSecretsPath $hotelOpsCsproj))['Simulation:LoginPassword']) {
    'Đăng nhập web HotelOps: sim_manager hoặc sim_admin; lấy mật khẩu bằng pwsh -File scripts/start-integrated.ps1 -CopySimulationPassword'
}
if ($OpenBrowser) {
    Start-Process "http://localhost:$BookingWebPort"
    Start-Process "http://localhost:$HotelOpsWebPort"
}
