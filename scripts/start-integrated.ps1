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
-CopySimulationPassword chép mật khẩu của sim_admin/sim_manager (web HotelOps) vào clipboard.
-OpenBrowser mở hai web bằng trình duyệt mặc định sau khi đã tích hợp (START.bat và RESTART.bat dùng).
Log nằm ngoài repository, trong %LOCALAPPDATA%\booking-hotelops-integrated.
#>
param(
    [string]$HotelOpsRoot,
    [string]$SqlServer,
    [string]$HotelOpsDatabase = 'HotelOpsCompactSimulationTest',
    [string]$HotelOpsBackup,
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

# --- SQL Server ---
function Test-SqlConnection([string]$connectionString) {
    try {
        $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($connectionString)
        $builder['Initial Catalog'] = 'master'
        $builder['Connect Timeout'] = 5
        $builder['Pooling'] = $false
        $connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
        try { $connection.Open(); return $true } finally { $connection.Dispose() }
    }
    catch { return $false }
}

$bookingSecrets = Read-Secrets (Get-ProjectSecretsPath $bookingCsproj)
$hotelOpsDb = [string](Read-Secrets (Get-ProjectSecretsPath $hotelOpsCsproj))['ConnectionStrings:HotelOpsDb']

function Test-SqlServerName([string]$server) {
    Test-SqlConnection "Server=$server;Integrated Security=True;TrustServerCertificate=True"
}
if (-not $SqlServer) {
    if ($hotelOpsDb) { $SqlServer = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($hotelOpsDb).DataSource }
    else {
        $SqlServer = 'localhost,1433', 'localhost', '.\SQLEXPRESS' | Where-Object { Test-SqlServerName $_ } | Select-Object -First 1
    }
}
if (-not $SqlServer -or -not (Test-SqlServerName $SqlServer)) {
    throw 'Không kết nối được SQL Server bằng Windows Authentication. Cài SQL Server 2022 Developer/Express, bật dịch vụ, rồi chạy lại (instance khác mặc định: thêm -SqlServer <tên>).'
}

# --- Khóa tích hợp và PMS Integrated ---
$baseUrl = "http://127.0.0.1:$HotelOpsApiPort"
$configuredUrl = [string]$bookingSecrets['Integration:HotelOps:BaseUrl']
if ($configuredUrl) {
    $uri = [uri]$configuredUrl
    if ($uri.Host -notin 'localhost', '127.0.0.1' -or $uri.Port -ne $HotelOpsApiPort) {
        throw "Booking đang trỏ HotelOps tới '$configuredUrl' nhưng lần chạy này dùng $baseUrl. Script không tự đổi; sửa bằng: pwsh -File scripts/set-hotelops-integration.ps1 -BaseUrl $baseUrl"
    }
}
$integration = @{ HotelOpsRoot = $hotelOps }
if (-not $configuredUrl) { $integration.BaseUrl = $baseUrl }
& (Join-Path $PSScriptRoot 'set-hotelops-integration.ps1') @integration

# --- Database HotelOps ---
$database = @{ HotelOpsRoot = $hotelOps; SqlServer = $SqlServer; Database = $HotelOpsDatabase }
if ($HotelOpsBackup) { $database.Backup = $HotelOpsBackup }
& (Join-Path $PSScriptRoot 'initialize-hotelops-database.ps1') @database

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
function Start-HotelOpsApi {
    Start-Service-OnPort $HotelOpsApiPort 'hotelops-api' 'dotnet' @(('"' + (Join-Path $hotelOpsOutput 'HotelOps.Api.dll') + '"'), '--urls', $baseUrl) $hotelOpsOutput ($development + @{
        AllowedHosts = 'localhost;127.0.0.1'
        Compact__WorkerEnabled = 'false'
        Compact__CleaningOverdueEnabled = 'false'
        Compact__AutoEndShiftsEnabled = 'false'
        Email__Enabled = 'false'
        Email__AllowLiveDelivery = 'false'
        Email__DataProtectionKeysPath = (Join-Path $hotelOps 'artifacts\local-runtime\Development-keys')
        AI__Enabled = 'false'
    }) "$baseUrl/health"
}

try { Start-HotelOpsApi }
catch {
    # HotelOps đổi schema thì database mô phỏng tạo từ trước bị từ chối. Chỉ database mô phỏng do script quản lý
    # mới được thay, bằng một database mới; database cũ giữ nguyên, database khác không đụng tới.
    $secretsPath = Get-ProjectSecretsPath $hotelOpsCsproj
    $secrets = Read-Secrets $secretsPath
    $configured = [string]$secrets['ConnectionStrings:HotelOpsDb']
    $outdated = $configured -and -not $env:ConnectionStrings__HotelOpsDb -and
        (Select-String -Path (Join-Path $logs 'hotelops-api.err.log') -SimpleMatch 'schema required' -Quiet)
    if (-not $outdated) { throw }
    $current = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($configured)
    if ($current.InitialCatalog -notlike "$HotelOpsDatabase*") { throw }

    $fresh = '{0}_{1:yyyyMMddHHmmss}' -f $HotelOpsDatabase, (Get-Date)
    "Database mô phỏng '$($current.InitialCatalog)' có schema cũ. Tạo database mới '$fresh' (database cũ được giữ nguyên) ..."
    $secrets.Remove('ConnectionStrings:HotelOpsDb')
    Save-Secrets $secretsPath $secrets
    & (Join-Path $PSScriptRoot 'initialize-hotelops-database.ps1') -HotelOpsRoot $hotelOps -SqlServer $current.DataSource -Database $fresh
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

# --- Kiểm tra Booking đọc được phòng từ HotelOps ---
foreach ($attempt in 1..30) {
    $response = Invoke-WebRequest "$bookingApi/api/rooms" -TimeoutSec 30 -SkipHttpErrorCheck
    if ($response.StatusCode -eq 200) { break }
    Start-Sleep -Seconds 2
}
if ($response.StatusCode -ne 200) {
    $detail = try { ($response.Content | ConvertFrom-Json).message } catch { "HTTP $($response.StatusCode)" }
    throw "Hai web đã chạy nhưng chưa tích hợp: $detail Nếu vừa đổi code hoặc cấu hình, chạy lại với -Restart."
}
$rooms = @(($response.Content | ConvertFrom-Json).rooms)
$branches = @($rooms | ForEach-Object { $_.room.branchCode } | Sort-Object -Unique)
"Đã tích hợp, thấy $($rooms.Count) phòng ở $($branches.Count) chi nhánh. Booking: http://localhost:$BookingWebPort · HotelOps: http://localhost:$HotelOpsWebPort"
if ((Read-Secrets (Get-ProjectSecretsPath $hotelOpsCsproj))['Simulation:LoginPassword']) {
    'Đăng nhập web HotelOps: sim_manager hoặc sim_admin; lấy mật khẩu bằng pwsh -File scripts/start-integrated.ps1 -CopySimulationPassword'
}
if ($OpenBrowser) {
    Start-Process "http://localhost:$BookingWebPort"
    Start-Process "http://localhost:$HotelOpsWebPort"
}
