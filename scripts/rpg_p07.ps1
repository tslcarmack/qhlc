# 沿用隔离槽。每条路线重建角色，逐进程核对探针，避免旧结果误判为本次成功。
param([string]$Godot = $env:GODOT_MONO)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    & "$PSScriptRoot/rpg_p06.ps1" -Godot $Godot
    dotnet test tests/Qhlc.Integration.Tests -c Debug --filter TraceId=TEST-0021 -v:q
    if ($LASTEXITCODE -ne 0) { throw "TEST-0021 failed: Integration" }
    foreach ($route in 'guard','signal') {
        $probe = [guid]::NewGuid().ToString('N').Substring(0,6)
        $branch = if ($route -eq 'guard') { 'lamp' } else { 'rope' }
        foreach ($step in 'start','resume','search','report','after') {
            $options = @('--headless','--fixed-fps','30','--resolution','800x600','--quit-after','18000')
            $beacon = $step -in 'start','resume'
            $scenario = if ($beacon) { 'quests' } else { 'chapter' }
            $expected = if ($beacon) { "Quests smoke: PASS $step $route" } else { "Chapter smoke: PASS $step $branch" }
            $options += @('--script',"res://tests/godot/campaign_$scenario.gd",'--','--rpg-smoke','--Water',
                "--probe=$probe","--$route","--$branch",'--chapter')
            if ($step -ne 'start') { $options += '--resume' }
            if ($step -in 'report','after') { $options += "--$step" }
            $output = & $Godot @options 2>&1
            $passed = $output -match "^$expected .*$probe"
            if ($LASTEXITCODE -ne 0 -or !$passed -or ($output -match 'ERROR:|Exception:|missing map jpeg|jpeg decode failed')) {
                $output | Write-Host
                throw "P07: $route $step failed"
            }
            Write-Output $passed
        }
    }
    Write-Output 'P07A smoke: PASS'
}
finally { Pop-Location }
