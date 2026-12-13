# Tìm database HotelOps trên SQL Server của máy. Chỉ đọc: không tạo, không sửa gì trên SQL Server hay cấu hình
# HotelOps. Được dot-source bởi start-integrated.ps1.

function Get-LocalSqlServers {
    $instances = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL' -ErrorAction SilentlyContinue
    @('localhost', '.\SQLEXPRESS') + @($instances.PSObject.Properties.Name |
        Where-Object { $_ -and $_ -notlike 'PS*' -and $_ -notin 'MSSQLSERVER', 'SQLEXPRESS' } | ForEach-Object { ".\$_" }) +
        'localhost,1433'
}

function Read-SqlRows([string]$server, [string]$catalog, [string]$query) {
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new()
    $builder['Data Source'] = $server
    $builder['Initial Catalog'] = $catalog
    $builder['Integrated Security'] = $true
    $builder['TrustServerCertificate'] = $true
    $builder['Connect Timeout'] = 5
    $builder['Pooling'] = $false
    $connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $query
        $table = [System.Data.DataTable]::new()
        $reader = $command.ExecuteReader()
        $table.Load($reader)
        $reader.Dispose()
        $table.Rows
    }
    finally { $connection.Dispose() }
}

# Database HotelOps = tên bắt đầu bằng HotelOpsCompact (HotelOps từ chối tên khác), có dấu schema và có tài khoản.
# $excludePrefix bỏ qua database mô phỏng do script tạo.
function Find-HotelOpsDatabases([string[]]$servers, [string]$excludePrefix) {
    $seen = @{}
    foreach ($server in $servers) {
        try {
            # Luôn bọc @() trước [0]: một dòng duy nhất bị PowerShell trả thẳng ra, [0] sẽ thành lấy cột.
            $instance = [string]@(Read-SqlRows $server 'master' 'SELECT @@SERVERNAME AS name')[0].name
            # "localhost" và ".\TÊN" có thể cùng trỏ một instance.
            if ($seen.ContainsKey($instance)) { continue }
            $seen[$instance] = $true
            $names = @(Read-SqlRows $server 'master' ("SELECT name FROM sys.databases WHERE name LIKE 'HotelOpsCompact%' " +
                'AND state=0 AND HAS_DBACCESS(name)=1 ORDER BY name') | ForEach-Object { [string]$_.name })
        }
        catch { continue }

        foreach ($name in $names) {
            if ($excludePrefix -and $name -like "$excludePrefix*") { continue }
            try {
                $marks = @(Read-SqlRows $server $name "SELECT name FROM sys.extended_properties WHERE class=0" |
                    ForEach-Object { [string]$_.name })
                if ($marks -notcontains 'HotelOpsCompactSchema') { continue }
                $users = [int]@(Read-SqlRows $server $name 'SELECT COUNT(*) AS total FROM dbo.users')[0].total
            }
            catch { continue }
            if ($users -eq 0) { continue }

            [pscustomobject]@{
                Server   = $server
                Database = $name
                Users    = $users
                Complete = $marks -contains 'HotelOpsHousekeepingDispatch' -and $marks -contains 'HotelOpsHousekeepingCycle'
            }
        }
    }
}

# Một ứng viên thì dùng luôn. Nhiều ứng viên thì dùng lựa chọn đã nhớ, không có thì hỏi; không bao giờ tự đoán.
function Select-HotelOpsDatabase([object[]]$found, [string]$rememberedServer, [string]$rememberedDatabase) {
    if ($found.Count -le 1) { return $found | Select-Object -First 1 }

    $remembered = $found | Where-Object { $_.Server -eq $rememberedServer -and $_.Database -eq $rememberedDatabase } |
        Select-Object -First 1
    if ($remembered) { return $remembered }

    Write-Host 'Máy này có nhiều database HotelOps:'
    for ($i = 0; $i -lt $found.Count; $i++) {
        $note = if ($found[$i].Complete) { '' } else { ' (schema cũ, HotelOps hiện tại có thể từ chối)' }
        Write-Host ('  {0}. {1} trên {2}, {3} tài khoản{4}' -f ($i + 1), $found[$i].Database, $found[$i].Server, $found[$i].Users, $note)
    }
    $hint = 'Chạy lại với -ExistingDatabase <tên> (thêm -SqlServer <tên> nếu trùng tên ở nhiều instance).'
    if ([Console]::IsInputRedirected) { throw "Chưa chọn được database HotelOps. $hint" }
    foreach ($attempt in 1..3) {
        $answer = 0
        if ([int]::TryParse((Read-Host 'Nhập số của database HotelOps đang dùng'), [ref]$answer) -and
            $answer -ge 1 -and $answer -le $found.Count) {
            return $found[$answer - 1]
        }
    }
    throw "Chưa chọn được database HotelOps. $hint"
}
