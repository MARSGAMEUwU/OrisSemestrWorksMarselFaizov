param([int]$Port = 5432)

$ErrorActionPreference = 'Stop'
$psql = (Get-Command psql.exe -ErrorAction SilentlyContinue).Source
if (!$psql) {
    $psql = Get-ChildItem "$env:ProgramFiles\PostgreSQL\*\bin\psql.exe" -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (!$psql) { throw 'PostgreSQL client (psql.exe) not found.' }

$schema = Join-Path $PSScriptRoot 'init.sql'
$settings = Join-Path $PSScriptRoot '..\MiniHttpServer\settings.json'
$database = 'orisdb_bang_local'
$options = @('-X', '-w', '-h', 'localhost', '-p', $Port, '-U', 'postgres', '-v', 'ON_ERROR_STOP=1')
$password = Read-Host 'PostgreSQL password for postgres' -AsSecureString
$previousPassword = $env:PGPASSWORD
$previousEncoding = $env:PGCLIENTENCODING
try {
    $env:PGPASSWORD = [System.Net.NetworkCredential]::new('', $password).Password
    $env:PGCLIENTENCODING = 'UTF8'
    $exists = & $psql @options -d postgres -At -c "SELECT 1 FROM pg_database WHERE datname = '$database'"
    if ($LASTEXITCODE) { throw 'Cannot connect to PostgreSQL.' }
    if ($exists -ne '1') {
        & $psql @options -d postgres -c "CREATE DATABASE $database ENCODING 'UTF8' TEMPLATE template0"
        if ($LASTEXITCODE) { throw 'Database creation failed.' }
    }

    & $psql @options -d $database -f $schema
    if ($LASTEXITCODE) { throw 'Database initialization failed.' }

    if (!(Test-Path -LiteralPath $settings)) {
        $db = [System.Data.Common.DbConnectionStringBuilder]::new()
        $db.set_ConnectionString("Host=localhost;Port=$Port;Database=$database;Username=postgres")
        $db['Password'] = $env:PGPASSWORD
        @{
            Host = '127.0.0.1'
            Port = 8888
            Path = 'bang'
            StaticPath = 'static/bang'
            ConnectionString = $db.get_ConnectionString()
        } | ConvertTo-Json | Out-File -FilePath $settings -Encoding utf8 -NoClobber
    }
}
finally {
    $env:PGPASSWORD = $previousPassword
    $env:PGCLIENTENCODING = $previousEncoding
    $password.Dispose()
}
