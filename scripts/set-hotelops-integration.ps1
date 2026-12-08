<#
.SYNOPSIS
Cấu hình một lần kết nối hệ thống giữa Booking Simulator và HotelOps trên máy phát triển.

.DESCRIPTION
Sinh một API Key ngẫu nhiên và ghi cùng giá trị vào User Secrets của hai API (nằm ngoài repository):
Integration:HotelOps:ApiKey của Booking và PmsIntegration:ApiKey của HotelOps. Khóa không được in ra,
không đi qua tham số dòng lệnh, log hay Git. Không dùng tài khoản hay ca làm việc của nhân viên nào.

Chạy lại script giữ nguyên khóa và địa chỉ đang có; chỉ một bên có khóa thì chép sang bên còn lại. Hai khóa khác
nhau hoặc khóa ngắn hơn 32 ký tự thì dừng, không ghi gì. -Rotate đổi khóa cho cả hai; -BaseUrl truyền tường minh
mới thay địa chỉ đã cấu hình. Sau khi khóa thay đổi, khởi động lại cả hai API.
User Secrets là file văn bản trong hồ sơ Windows và chỉ được đọc ở môi trường Development; môi trường khác
đặt hai giá trị trên bằng biến môi trường hoặc kho bí mật, và phải dùng HTTPS.
#>
param(
    [string]$BaseUrl = 'http://127.0.0.1:5081',
    [string]$HotelOpsRoot = (Join-Path $PSScriptRoot '..\..\HotelOps'),
    [string]$SecretsRoot = (Join-Path $env:APPDATA 'Microsoft\UserSecrets'),
    [switch]$Rotate
)

$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'user-secrets.ps1')

$bookingPath = Get-ProjectSecretsPath (Join-Path $PSScriptRoot '..\src\BookingSimulator.Api\BookingSimulator.Api.csproj') $SecretsRoot
$hotelOpsPath = Get-ProjectSecretsPath (Join-Path $HotelOpsRoot 'src\HotelOps.Api\HotelOps.Api.csproj') $SecretsRoot
$booking = Read-Secrets $bookingPath
$hotelOps = Read-Secrets $hotelOpsPath

$bookingKey = [string]$booking['Integration:HotelOps:ApiKey']
$hotelOpsKey = [string]$hotelOps['PmsIntegration:ApiKey']
if (-not $Rotate) {
    if ($bookingKey -and $hotelOpsKey -and $bookingKey -cne $hotelOpsKey) {
        throw "API Key của hai hệ thống không khớp. Chưa ghi gì. Kiểm tra Integration:HotelOps:ApiKey trong '$bookingPath' và PmsIntegration:ApiKey trong '$hotelOpsPath'; nếu chắc chắn muốn đổi khóa cả hai bên, chạy: pwsh -File scripts/set-hotelops-integration.ps1 -Rotate"
    }
    $existing = if ($hotelOpsKey) { $hotelOpsKey } else { $bookingKey }
    if ($existing -and $existing.Length -lt 32) {
        throw 'API Key đang cấu hình ngắn hơn 32 ký tự nên HotelOps sẽ từ chối. Chưa ghi gì. Chạy set-hotelops-integration.ps1 -Rotate để thay khóa.'
    }
}
$key = if ($Rotate) { '' } elseif ($hotelOpsKey) { $hotelOpsKey } else { $bookingKey }
$generated = -not $key
if ($generated) { $key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48)) }

$bookingBefore = $booking | ConvertTo-Json -Depth 20
$hotelOpsBefore = $hotelOps | ConvertTo-Json -Depth 20
$hotelOps['PmsIntegration:ApiKey'] = $key
$booking['Integration:HotelOps:ApiKey'] = $key
if ($PSBoundParameters.ContainsKey('BaseUrl') -or -not $booking['Integration:HotelOps:BaseUrl']) {
    $booking['Integration:HotelOps:BaseUrl'] = $BaseUrl
}
# Cấu hình tài khoản nhân viên của bản cũ không còn được dùng: xóa khỏi máy.
@($booking.Keys | Where-Object { $_ -like 'Integration:HotelOps:Accounts:*' }) | ForEach-Object { $booking.Remove($_) }

if (($hotelOps | ConvertTo-Json -Depth 20) -cne $hotelOpsBefore) { Save-Secrets $hotelOpsPath $hotelOps }
if (($booking | ConvertTo-Json -Depth 20) -cne $bookingBefore) { Save-Secrets $bookingPath $booking }

# Web HotelOps chạy dev ẩn các nút đặt/nhận/trả/chuyển phòng. File này không chứa bí mật và bị Git bỏ qua.
$frontend = Join-Path $HotelOpsRoot 'frontend'
if (Test-Path $frontend) {
    $flagFile = Join-Path $frontend '.env.development.local'
    $lines = @(if (Test-Path $flagFile) { Get-Content $flagFile -Encoding utf8 | Where-Object { $_ -notmatch '^\s*VITE_PMS_INTEGRATED\s*=' } })
    $enabled = (Test-Path $flagFile) -and (Get-Content $flagFile -Encoding utf8) -contains 'VITE_PMS_INTEGRATED=true'
    if (-not $enabled) { Set-Content -Path $flagFile -Value ($lines + 'VITE_PMS_INTEGRATED=true') -Encoding utf8 }
}

$state = if ($generated) { 'Đã sinh khóa tích hợp mới' } else { 'Dùng lại khóa tích hợp đang có' }
Write-Host "$state cho hai API (địa chỉ HotelOps: $($booking['Integration:HotelOps:BaseUrl'])); PMS Integrated của web HotelOps đã bật."
