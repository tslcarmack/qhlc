# 同一测试槽串行执行，每条路线用独立探针核对两次跨进程恢复。
param([string]$Godot = $env:GODOT_MONO)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    & "$PSScriptRoot/rpg_p04.ps1" -Godot $Godot
    dotnet test tests/Qhlc.Integration.Tests -c Debug --filter TraceId=TEST-0019 -v:q
    if ($LASTEXITCODE -ne 0) { throw "TEST-0019 failed: Integration" }
    foreach ($route in 'guard','signal') {
        $probe = [guid]::NewGuid().ToString('N').Substring(0,6)
        $options = @('--headless','--fixed-fps','30','--resolution','800x600','--quit-after','18000',
            '--script','res://tests/godot/campaign_quests.gd','--','--rpg-smoke','--Water',"--probe=$probe","--$route")
        foreach ($step in 'start','resume','finish') {
            if ($step -ne 'start') { $options += "--$step" }
            $output = & $Godot @options 2>&1
            $passed = $output -match "^Quests smoke: PASS $step $route .*$probe"
            if ($LASTEXITCODE -ne 0 -or !$passed -or ($output -match 'ERROR:|Exception:|missing map jpeg|jpeg decode failed')) {
                $output | Write-Host
                throw "P05: $route $step failed"
            }
            Write-Output $passed
        }
    }
    Write-Output 'P05 smoke: PASS'
}
finally { Pop-Location }
