# Đọc/ghi User Secrets của .NET (nằm ngoài repository). Được dot-source bởi các script cài đặt.

function Get-ProjectSecretsPath([string]$project, [string]$root = (Join-Path $env:APPDATA 'Microsoft\UserSecrets')) {
    if (-not (Test-Path $project)) { throw "Không thấy project $project. Chưa ghi gì." }
    $id = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.UserSecretsId | Where-Object { $_ } | Select-Object -First 1
    if (-not $id) { throw "Project $project chưa có UserSecretsId. Chưa ghi gì." }
    Join-Path (Join-Path $root $id) 'secrets.json'
}

# File secrets có thể viết lồng nhau (Visual Studio); .NET coi nó tương đương khóa dạng "A:B:C".
function Add-FlatSecret($values, [string]$prefix, $node) {
    foreach ($property in $node.PSObject.Properties) {
        if ($property.Value -is [pscustomobject]) { Add-FlatSecret $values "$prefix$($property.Name):" $property.Value }
        else { $values["$prefix$($property.Name)"] = $property.Value }
    }
}

function Read-Secrets([string]$path) {
    $values = [ordered]@{}
    if (Test-Path $path) {
        $json = Get-Content $path -Raw -Encoding utf8 | ConvertFrom-Json
        if ($json) { Add-FlatSecret $values '' $json }
    }
    $values
}

function Save-Secrets([string]$path, $values) {
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    $values | ConvertTo-Json -Depth 20 | Set-Content -Path $path -Encoding utf8
}
