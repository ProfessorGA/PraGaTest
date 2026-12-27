$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5186'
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
