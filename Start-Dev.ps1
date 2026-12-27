$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5190'
if (!$env:ConnectionStrings__Forge -and (Test-Path '.runtime/pgpass.local')) {
    $pgCtl = Join-Path $PSScriptRoot '.runtime/node_modules/@embedded-postgres/windows-x64/native/bin/pg_ctl.exe'
    if ((Test-Path $pgCtl) -and (Test-Path '.runtime/pgdata/PG_VERSION')) {
        & $pgCtl -D "$PSScriptRoot/.runtime/pgdata" status *> $null
        if ($LASTEXITCODE) {
            & $pgCtl -D "$PSScriptRoot/.runtime/pgdata" -o '-p 55439 -h 127.0.0.1' -l "$PSScriptRoot/.runtime/pgserver.log" start
            if ($LASTEXITCODE) { throw 'Local PostgreSQL failed to start' }
        }
    }
    $env:ConnectionStrings__Forge = "Host=127.0.0.1;Port=55439;Username=praga;Password=$((Get-Content .runtime/pgpass.local -Raw).Trim());Database=praga_v2"
}
if (!$env:ConnectionStrings__Forge) { throw 'Set ConnectionStrings__Forge for a private development PostgreSQL database.' }
. "$PSScriptRoot\DevAdmin.ps1"
if (Test-Path '.runtime/node_modules/node/bin/node.exe') {
    $env:Path = "$PSScriptRoot\.runtime\node_modules\node\bin;$env:Path"
}
Push-Location Client
try {
    if (!(Test-Path 'node_modules/@angular/cli/bin/ng.js')) {
        npm.cmd ci
        if ($LASTEXITCODE) { throw 'npm install failed' }
    }
    node node_modules/@angular/cli/bin/ng.js build
    if ($LASTEXITCODE) { throw 'Angular build failed' }
} finally { Pop-Location }
dotnet run --project Server --no-launch-profile
