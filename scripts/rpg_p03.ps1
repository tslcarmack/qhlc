# 共用隔离槽，先验证 P01 和 P02，再执行研习与施放回归。
param([string]$Godot = $env:GODOT_MONO)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    & "$PSScriptRoot/rpg_p02.ps1" -Godot $Godot
    dotnet test tests/Qhlc.Integration.Tests -c Debug --filter TraceId=TEST-0017 -v:q
    if ($LASTEXITCODE -ne 0) { throw "TEST-0017 failed: Integration" }
    $probe = [guid]::NewGuid().ToString('N').Substring(0,6)
    $options = @('--headless','--fixed-fps','30','--resolution','800x600','--quit-after','5000',
        '--script','res://tests/godot/campaign_skills.gd','--','--rpg-smoke','--Fire',"--probe=$probe")
    foreach ($step in 'journey','restart') {
        if ($step -eq 'restart') { $options += '--resume' }
        $output = & $Godot @options 2>&1
        $passed = $output -match "^Skills smoke: PASS $step .*$probe"
        if ($LASTEXITCODE -ne 0 -or !$passed -or ($output -match 'ERROR:|Exception:')) {
            $output | Write-Host
            throw "P03: $step failed"
        }
        Write-Output $passed
    }
    Write-Output 'P03 smoke: PASS'
}
finally { Pop-Location }
