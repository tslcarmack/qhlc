# 先跑建角与存档基线，再用同一个隔离槽串行执行行囊流程与重启。
param([string]$Godot = $env:GODOT_MONO)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    & "$PSScriptRoot/rpg_p01.ps1" -Godot $Godot
    foreach ($suite in 'Core', 'Integration', 'Combat') {
        dotnet test "tests/Qhlc.$suite.Tests" -c Debug --filter TraceId=TEST-0016 -v:q
        if ($LASTEXITCODE -ne 0) { throw "TEST-0016 failed: $suite" }
    }
    $probe = [guid]::NewGuid().ToString('N').Substring(0,6)
    $options = @('--headless','--fixed-fps','30','--resolution','800x600','--quit-after','2600',
        '--script','res://tests/godot/campaign_inventory.gd','--','--rpg-smoke','--Wind',"--probe=$probe")
    foreach ($step in 'journey','restart') {
        if ($step -eq 'restart') { $options += '--resume' }
        $output = & $Godot @options 2>&1
        $passed = $output -match "^Inventory smoke: PASS $step .*$probe"
        if ($LASTEXITCODE -ne 0 -or !$passed -or ($output -match 'ERROR:|Exception:')) {
            $output | Write-Host
            throw "P02: $step failed"
        }
        Write-Output $passed
    }
    Write-Output 'P02 smoke: PASS'
}
finally { Pop-Location }
