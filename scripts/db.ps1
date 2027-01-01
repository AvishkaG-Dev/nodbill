# Starts or stops the local PostgreSQL. Usage: scripts\db.ps1 [start|stop]
param([ValidateSet('start','stop')][string]$Action = 'start')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$bin = Join-Path $root '.tools\pg\pgsql\bin'
$local = Join-Path $root '.local'
$data = Join-Path $local 'pgdata'
if (-not (Test-Path "$bin\pg_ctl.exe")) { throw 'PostgreSQL is missing. Run scripts\setup.ps1 first.' }

if ($Action -eq 'stop') {
    if (Test-Path "$data\postmaster.pid") { & "$bin\pg_ctl.exe" -D $data stop -m fast }
    return
}
New-Item -ItemType Directory -Force $local | Out-Null
$isNew = -not (Test-Path "$data\PG_VERSION")
if ($isNew) {
    $pw = Join-Path $local 'pw.tmp'
    [IO.File]::WriteAllText($pw, 'nodbill_local_only')
    & "$bin\initdb.exe" -D $data -U postgres -E UTF8 --locale=C --auth=scram-sha-256 "--pwfile=$pw" | Out-Null
    $code = $LASTEXITCODE
    Remove-Item $pw
    if ($code -ne 0) { throw 'initdb failed.' }
    Add-Content "$data\postgresql.conf" "listen_addresses = '127.0.0.1'`nport = 5433" -Encoding ascii
}
& "$bin\pg_isready.exe" -h 127.0.0.1 -p 5433 -q
if ($LASTEXITCODE -ne 0) {
    # A separate window-less process, so PostgreSQL keeps running when this script ends.
    Start-Process "$bin\pg_ctl.exe" -ArgumentList '-D',"`"$data`"",'-l',"`"$local\postgres.log`"",'-w','start' -WindowStyle Hidden
    foreach ($i in 1..30) {
        Start-Sleep -Milliseconds 500
        & "$bin\pg_isready.exe" -h 127.0.0.1 -p 5433 -q
        if ($LASTEXITCODE -eq 0) { break }
    }
    if ($LASTEXITCODE -ne 0) { throw "PostgreSQL did not start. See $local\postgres.log" }
}
if ($isNew) {
    $env:PGPASSWORD = 'nodbill_local_only'
    & "$bin\psql.exe" -h 127.0.0.1 -p 5433 -U postgres -v ON_ERROR_STOP=1 -q -f "$PSScriptRoot\db-init.sql"
    if ($LASTEXITCODE -ne 0) { throw 'Creating the database failed.' }
}
Write-Host 'PostgreSQL is running on 127.0.0.1:5433.'
