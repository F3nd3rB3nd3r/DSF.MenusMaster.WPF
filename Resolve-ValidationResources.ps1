# Validation only: resolve exact reference bytes from a flat resource directory
# or a game installation. Never select a language variant by filename alone.
function Resolve-ValidationResources([string]$SourceRoot, [string]$ManifestPath, [string]$StagePath, [string]$ReportPath, [switch]$AdOnly) {
    $source = Get-Item -LiteralPath $SourceRoot -ErrorAction Stop
    if (-not $source.PSIsContainer) { throw 'Resources must be a directory.' }
    $required = @( (Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json).files )
    if ($required.Count -ne 13) { throw 'Unexpected resource manifest coverage.' }
    if ($AdOnly) { $required=@($required | Where-Object { $_.file -ne 'GUI_SplitScreen(4).fchunk' }); if ($required.Count -ne 12) { throw 'Unexpected AD resource manifest coverage.' } }
    $names = @{}
    foreach ($row in $required) {
        $canonical = $row.file -replace '\s*\(\d+\)(?=\.[^.]+$)', ''
        $names[$canonical] = [System.Collections.Generic.List[object]]::new()
    }
    $dirs = [System.Collections.Generic.Stack[string]]::new()
    $dirs.Push($source.FullName)
    while ($dirs.Count -gt 0) {
        $dir = $dirs.Pop()
        foreach ($entry in Get-ChildItem -LiteralPath $dir -Force -ErrorAction Stop) {
            if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
            if ($entry.PSIsContainer) { $dirs.Push($entry.FullName); continue }
            $canonical = $entry.Name -replace '\s*\(\d+\)(?=\.[^.]+$)', ''
            if ($names.ContainsKey($canonical)) { $names[$canonical].Add($entry) }
        }
    }
    $results = @()
    foreach ($row in $required) {
        $canonical = $row.file -replace '\s*\(\d+\)(?=\.[^.]+$)', ''
        $candidates = @()
        foreach ($entry in ($names[$canonical] | Sort-Object -Property FullName)) {
            $hash = $null
            if ($entry.Length -eq [long]$row.bytes) { $hash = (Get-FileHash -LiteralPath $entry.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
            $candidates += [ordered]@{path=$entry.FullName;bytes=$entry.Length;sha=$hash;matches=($hash -eq $row.sha)}
        }
        $matching = @($candidates | Where-Object { $_.matches })
        $chosen = $null
        if ($matching.Count -gt 0) { $chosen = $matching[0].path }
        $results += [ordered]@{file=$row.file;expectedBytes=$row.bytes;expectedSha=$row.sha;selected=$chosen;candidates=$candidates}
        if ($chosen) { Write-Host "MATCH $($row.file): $chosen" }
        else { Write-Warning "No authenticated match for $($row.file) (SHA256 $($row.sha)); candidates: $($candidates.Count)" }
    }
    $missing = @($results | Where-Object { -not $_.selected })
    [ordered]@{schema=1;source=$source.FullName;matched=($results.Count-$missing.Count);required=$results.Count;files=$results} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $ReportPath -Encoding UTF8
    if ($missing.Count -gt 0) { throw "Resource preflight blocked: $($missing.Count) of $($results.Count) exact reference files missing or wrong version. See $ReportPath" }
    if (Test-Path -LiteralPath $StagePath) { throw 'Validation staging directory already exists.' }
    New-Item -ItemType Directory -Path $StagePath | Out-Null
    foreach ($row in $results) {
        $target = Join-Path $StagePath $row.file
        Copy-Item -LiteralPath $row.selected -Destination $target -ErrorAction Stop
        if ((Get-Item -LiteralPath $target).Length -ne $row.expectedBytes -or (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $row.expectedSha) { throw "Staged resource changed: $($row.file)" }
    }
    return $StagePath
}
