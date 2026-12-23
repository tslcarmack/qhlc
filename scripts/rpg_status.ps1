# 只读断点检查，不切换分支、不写入进度、不执行台账中的字符串。
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$board = Get-Content -LiteralPath (Join-Path $root 'docs/rpg/progress.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$branch = git -C $root branch --show-current
$head = git -C $root rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Cannot read HEAD' }
$known = @{}
$open = @()
if (!$board.tasks -or !$board.branch -or !$board.base -or !$board.record) { throw 'Incomplete checkpoint' }
foreach ($t in $board.tasks) {
    if (!$t.id -or $known.ContainsKey($t.id)) { throw "Missing/duplicate task: $($t.id)" }
    if ($t.state -notin @('todo','active','verified','blocked')) { throw "Invalid state: $($t.id)" }
    if ($t.after -and !$known.ContainsKey($t.after)) { throw "Unknown or forward dependency: $($t.id)" }
    if ($t.state -ne 'todo' -and $t.after -and $known[$t.after] -ne 'verified') { throw "Dependency not verified: $($t.id)" }
    if ($t.state -in @('blocked','verified') -and [string]::IsNullOrWhiteSpace($t.evidence)) { throw "Missing evidence: $($t.id)" }
    if ($t.state -eq 'verified') {
        $files = $board.artifacts.($t.id)
        if (!$files) { throw "Missing deliverables list: $($t.id)" }
        foreach ($file in $files) {
            if (!(Test-Path -LiteralPath (Join-Path $root $file) -PathType Leaf)) {
                throw "Incomplete worktree: $($t.id) needs $file"
            }
        }
    }
    if ($t.state -in @('active','blocked')) { $open += $t }
    $known[$t.id] = $t.state
}
if ($open.Count -gt 1 -or !$board.next) { throw 'Ambiguous handoff' }
if (!(Test-Path -LiteralPath (Join-Path $root $board.record))) { throw 'Missing checkpoint record' }
if (!(Test-Path -LiteralPath (Join-Path $root "governance/trace/changes/$($board.change).yaml"))) { throw 'Missing change' }
git -C $root merge-base --is-ancestor $board.base HEAD
if ($LASTEXITCODE -ne 0) { throw 'Baseline not in current history; reconcile before resuming' }
$dirty = @(git -C $root status --porcelain --untracked-files=all)
if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect worktree' }
$last = $board.tasks | Where-Object state -eq verified | Select-Object -Last 1
$next = $board.tasks | Where-Object state -ne verified | Select-Object -First 1
if ($open.Count -eq 1 -and $open[0].id -ne $next.id) { throw 'Handoff skips unfinished work' }
Write-Output "$branch @ $head | $($board.change) | $($board.record)"
Write-Output "Worktree entries: $($dirty.Count) (inspect git status --short before editing)"
Write-Output "Verified: $($last.id) $($last.evidence)"
if ($next) { Write-Output "Resume: $($next.id) $($next.state) $($next.name) $($next.evidence)" }
else { Write-Output 'All tasks verified. Check release approval.' }
Write-Output "Next: $($board.next)"
if ($branch -ne $board.branch) { throw "Expected branch: $($board.branch). Verify scope before editing." }
