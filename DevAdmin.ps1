# Development only. Never load this file on a public host.
$adminFile = Join-Path $PSScriptRoot '.runtime\dev-admin.txt'
if (!$env:Admin__Email -and !$env:Admin__Password) {
    if (!(Test-Path -LiteralPath $adminFile)) {
        New-Item -ItemType Directory -Force -Path (Split-Path $adminFile) | Out-Null
        $bytes = New-Object byte[] 24
        $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
        $password = 'Cf!8' + [Convert]::ToBase64String($bytes)
        Set-Content -LiteralPath $adminFile -Value $password -Encoding ascii
    }
    $env:Admin__Email = 'admin@careerforge.test'
    $env:Admin__Password = (Get-Content -LiteralPath $adminFile -Raw).Trim()
}
