# 局部验收，不改台账。每一系使用独立角色标记，在另一个进程核对刚写入的进度。
param([string]$Godot = $env:GODOT_MONO)
$ErrorActionPreference = 'Stop'
if (!$Godot) { throw 'Specify the Godot .NET console executable with -Godot or GODOT_MONO.' }
$engine = (Get-Command $Godot -CommandType Application -ErrorAction Stop).Source
$root = Split-Path -Parent $PSScriptRoot

function Test-Journey([string]$choice, [string]$probe, [switch]$Resume) {
    $options = @('--headless','--fixed-fps','30','--resolution','800x600','--quit-after','2600',
        '--script','res://tests/godot/campaign_smoke.gd','--','--rpg-smoke',"--$choice","--probe=$probe")
    if ($Resume) { $options += '--resume' }
    $output = & $engine @options 2>&1
    $passed = $output -match "^Campaign smoke: PASS .*$probe"
    if ($LASTEXITCODE -ne 0 -or !$passed -or ($output -match 'ERROR:|Exception:')) {
        $output | Write-Host
        throw "P01: $choice resume=$Resume failed"
    }
    Write-Output "$choice resume=$Resume $passed"
}

Push-Location $root
try {
    & "$PSScriptRoot/rpg_status.ps1"
    & "$PSScriptRoot/check_assets.ps1"
    dotnet build Qhlc.Game.csproj -c Debug -v:q
    if ($LASTEXITCODE -ne 0) { throw 'Debug build failed' }
    dotnet test tests/Qhlc.Integration.Tests -c Debug --filter TraceId=TEST-0014 -v:q
    if ($LASTEXITCODE -ne 0) { throw 'TEST-0014 failed' }
    # 测试槽共享，必须串行；确认新建及续玩两次都返回本轮标记。
    foreach ($choice in 'Earth','Water','Fire','Wind') {
        $probe = [guid]::NewGuid().ToString('N').Substring(0,6)
        Test-Journey $choice $probe
        Test-Journey $choice $probe -Resume
    }
    Write-Output 'P01 smoke: PASS (4 journeys + 4 restarts)'
}
finally { Pop-Location }
