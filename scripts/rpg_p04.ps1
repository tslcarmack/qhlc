# 共用隔离槽，先验证前三阶段，再执行招募、编队、跨系研习和独立重启。
param([string]$Godot = $env:GODOT_MONO)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    & "$PSScriptRoot/rpg_p03.ps1" -Godot $Godot
    dotnet test tests/Qhlc.Integration.Tests -c Debug --filter TraceId=TEST-0018 -v:q
    if ($LASTEXITCODE -ne 0) { throw "TEST-0018 failed: Integration" }
    $probe = [guid]::NewGuid().ToString('N').Substring(0,6)
    $options = @('--headless','--fixed-fps','30','--resolution','800x600','--quit-after','9500',
        '--script','res://tests/godot/campaign_companions.gd','--','--rpg-smoke','--Water',"--probe=$probe")
    foreach ($step in 'journey','restart') {
        if ($step -eq 'restart') { $options += '--resume' }
        $output = & $Godot @options 2>&1
        $passed = $output -match "^Companions smoke: PASS $step .*$probe"
        if ($LASTEXITCODE -ne 0 -or !$passed -or ($output -match 'ERROR:|Exception:')) {
            $output | Write-Host
            throw "P04: $step failed"
        }
        Write-Output $passed
    }
    Write-Output 'P04 smoke: PASS'
}
finally { Pop-Location }
