# Run from repo root only on a disposable local V3 clone with the dedicated name below.
$ErrorActionPreference='Stop'
if ($env:ConnectionStrings__Forge -cnotmatch '^Host=127\.0\.0\.1;Port=[0-9]+;Username=\w+;Password=[^;]+;Database=praga_v4_rehearsal$') {throw 'Use the isolated rehearsal database only'}
foreach ($target in 'EvidenceV4','WorkspaceV3','EvidenceV4'){
    dotnet ef database update $target --project Server --no-build
    if($LASTEXITCODE){throw "Failed migration $target"}
    if(Test-Path '.artifacts/count4.cjs'){node .artifacts/count4.cjs}
}
