# 只检查项目自有资源，不扫描外部原始归档、tsdocs 链接和运行时存档。
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $paths = git -c core.quotepath=false ls-files --cached --others --exclude-standard
    if ($LASTEXITCODE -ne 0) { throw 'Cannot read repository paths' }
    $outside = $paths | Where-Object {
        $_ -notmatch '^(assets|analysis|tests|docs|tools|governance|scripts|\.[^/]+)/' -and
        $_ -ne 'global.json' -and
        $_ -match '\.(png|jpe?g|webp|bmp|gif|svg|tga|json|csv|tsv|dat|tres|res)(\.import)?$' -and
        (Test-Path -LiteralPath $_ -PathType Leaf)
    }
    if ($outside) { throw "Game assets outside assets/: $($outside -join ', ')" }

    $data = @('assets/data/combat', 'assets/data/progression', 'assets/data/encounters', 'assets/data/inventory', 'assets/data/quests')
    $images = @('assets/images/ui/ink')
    $files = @(Get-ChildItem -LiteralPath ($data + $images) -Recurse -File -Force)
    $visible = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($path in $paths) { [void]$visible.Add($path) }
    $pictures = 0
    $tables = 0
    foreach ($file in $files) {
        $path = $file.FullName.Substring($root.Length + 1).Replace('\','/')
        if (!$visible.Contains($path)) { throw "Asset ignored by Git or case mismatch: $path" }
        if ($path.StartsWith('assets/data/')) {
            if ($file.Extension -ne '.json') { throw "Unexpected game data: $path" }
            $null = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
            $tables++
        } elseif ($path.EndsWith('.import')) {
            if (!(Test-Path -LiteralPath ($path -replace '\.import$', '') -PathType Leaf)) {
                throw "Orphan import: $path"
            }
        } else {
            if ($file.Extension -ne '.png') { throw "Unexpected UI image: $path" }
            $source = 'source_file="res://' + $path + '"'
            if (!(Test-Path -LiteralPath "$path.import") -or
                $source -cnotin (Get-Content -LiteralPath "$path.import" -Encoding UTF8)) {
                throw "Missing or stale Godot import: $path"
            }
            $pictures++
        }
    }
    [xml]$project = Get-Content -LiteralPath 'src/Qhlc.Gameplay/Qhlc.Gameplay.csproj' -Raw -Encoding UTF8
    foreach ($asset in $project.Project.ItemGroup.EmbeddedResource) {
        $file = Join-Path 'src/Qhlc.Gameplay' $asset.Include
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing embedded data: $file" }
    }
    Write-Output "Asset layout: PASS ($pictures images, $tables tables)"
}
finally { Pop-Location }
