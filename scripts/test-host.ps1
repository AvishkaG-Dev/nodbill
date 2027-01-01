# Runs the real API on http://localhost:5081 with test people and fresh sample data in its own database.
# Then run "pnpm dev:test" in frontend and open http://localhost:5174. For tests and design checks only.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if (-not $env:NODBILL_TEST_SERVER) { & "$PSScriptRoot\db.ps1" start }
$server = if ($env:NODBILL_TEST_SERVER) { $env:NODBILL_TEST_SERVER } else { 'Host=127.0.0.1;Port=5433' }
$password = if ($env:NODBILL_TEST_PASSWORD) { $env:NODBILL_TEST_PASSWORD } else { 'nodbill_local_only' }
$env:ConnectionStrings__App = "$server;Database=nodbill_test_e2e;Username=nodbill_app;Password=$password"
$env:ConnectionStrings__Owner = "$server;Database=nodbill_test_e2e;Username=nodbill_owner;Password=$password"
$env:ASPNETCORE_ENVIRONMENT = 'Testing'
$env:RateLimits__InvitationsPerMinute = '1000'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$dotnet = "$root\.tools\dotnet\dotnet.exe"
if (Test-Path $dotnet) { $env:DOTNET_ROOT = Split-Path $dotnet } else { $dotnet = 'dotnet' }
& $dotnet run --project "$root\backend\tests\Nodbill.TestHost" --no-launch-profile -- --fresh true
