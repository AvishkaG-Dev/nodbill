# Downloads .NET and PostgreSQL into .tools. Nothing is installed in Windows. Delete .tools to remove them.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$pgVersion = '17.12'
$tools = Join-Path (Split-Path $PSScriptRoot) '.tools'
$dl = Join-Path $tools 'dl'
New-Item -ItemType Directory -Force $dl | Out-Null
if (-not (Test-Path "$tools\dotnet\dotnet.exe")) {
    Invoke-WebRequest 'https://dot.net/v1/dotnet-install.ps1' -OutFile "$dl\dotnet-install.ps1" -UseBasicParsing
    & powershell -NoProfile -ExecutionPolicy Bypass -File "$dl\dotnet-install.ps1" -Channel 10.0 -InstallDir "$tools\dotnet" -NoPath
}
if (-not (Test-Path "$tools\pg\ready")) {
    & curl.exe -fsSL -o "$dl\pg.zip" "https://get.enterprisedb.com/postgresql/postgresql-$pgVersion-1-windows-x64-binaries.zip"
    if ($LASTEXITCODE -ne 0) { throw 'Downloading PostgreSQL failed.' }
    New-Item -ItemType Directory -Force "$tools\pg" | Out-Null
    & "$env:SystemRoot\System32\tar.exe" -xf "$dl\pg.zip" -C "$tools\pg" pgsql/bin pgsql/lib pgsql/share
    if ($LASTEXITCODE -ne 0) { throw 'Unpacking PostgreSQL failed.' }
    Remove-Item "$dl\pg.zip"
    New-Item -ItemType File "$tools\pg\ready" | Out-Null
}
Write-Host 'Tools are ready.'
