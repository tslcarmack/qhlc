# 同一隔离槽：先完成 P05，再由三个进程验证委托、投效、军需与客栈。
param([string]$Godot = $env:GODOT_MONO)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    & "$PSScriptRoot/rpg_p05.ps1" -Godot $Godot
    dotnet test tests/Qhlc.Combat.Tests -c Debug --filter TraceId=TEST-0020 -v:q
    if ($LASTEXITCODE -ne 0) { throw "TEST-0020 failed: Combat" }
    dotnet test tests/Qhlc.Core.Tests -c Debug --filter TraceId=TEST-0020 -v:q
    if ($LASTEXITCODE -ne 0) { throw "TEST-0020 failed: Core" }
    dotnet test tests/Qhlc.Integration.Tests -c Debug --filter TraceId=TEST-0020 -v:q
    if ($LASTEXITCODE -ne 0) { throw "TEST-0020 failed: Integration" }
    $probe = [guid]::NewGuid().ToString('N').Substring(0,6)
    $options = @('--headless','--fixed-fps','30','--resolution','800x600','--quit-after','18000',
        '--script','res://tests/godot/campaign_factions.gd','--','--rpg-smoke','--Water',"--probe=$probe")
    foreach ($step in 'start','resume','finish') {
        if ($step -ne 'start') { $options += "--$step" }
        $output = & $Godot @options 2>&1
        $passed = $output -match "^Factions smoke: PASS $step .*$probe"
        if ($LASTEXITCODE -ne 0 -or !$passed -or ($output -match 'ERROR:|Exception:')) {
            $output | Write-Host
            throw "P06: $step failed"
        }
        Write-Output $passed
    }
    Write-Output 'P06 smoke: PASS'
}
finally { Pop-Location }
