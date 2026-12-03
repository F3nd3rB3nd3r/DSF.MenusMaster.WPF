# Portable managed validation: no WPF, CMake or Direct3D required.
[CmdletBinding()]
param([string]$Resources='', [ValidateSet('Debug','Release')][string]$Configuration='Release', [string[]]$Group=@(), [switch]$List, [switch]$AdOnly)
$ErrorActionPreference='Stop'
if ($List -and $Group.Count -gt 0) { throw 'Use -List or -Group, not both.' }
if (-not $List -and -not $Resources) { throw 'Specify -Resources or -List.' }
$root=$PSScriptRoot
. (Join-Path $root 'Resolve-ValidationResources.ps1')
if ($Resources) { $Resources=[IO.Path]::GetFullPath($Resources) }
$runDir=Join-Path $root ('build/validation/'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $runDir -Force | Out-Null
$project=Join-Path $root 'Tests/DSF.MenusMaster.Parity.csproj'
$report=Join-Path $runDir 'acceptance.json'
$stage=Join-Path $runDir 'reference-resources'
$resourceReport=Join-Path $runDir 'resources-resolved.json'
$manifest=[ordered]@{schema=1;scope='managed build and acceptance only; not WPF/GPU or in-game';startedUtc=[DateTime]::UtcNow.ToString('o');configuration=$Configuration;resources=$Resources;groups=$Group;adOnly=[bool]$AdOnly;listOnly=[bool]$List;status='starting';buildExit=$null;acceptanceExit=$null;error=$null}
function Save-Manifest { $manifest | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $runDir 'run.json') -Encoding UTF8 }
function Invoke-Logged([string[]]$CommandArgs,[string]$Log) {
    $previous=$ErrorActionPreference
    try {
        $ErrorActionPreference='Continue'
        & dotnet @CommandArgs 2>&1 | ForEach-Object { "$_" } | Tee-Object -FilePath $Log | Out-Host
        return $LASTEXITCODE
    } finally { $ErrorActionPreference=$previous }
}
$exitCode=1
Push-Location $root
try {
    Save-Manifest
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Missing .NET 10 SDK.' }
    $manifest.status='building';Save-Manifest
    $manifest.buildExit=Invoke-Logged -CommandArgs @('build',$project,'-c',$Configuration) -Log (Join-Path $runDir 'build.log')
    if ($manifest.buildExit -ne 0) { $manifest.status='buildFailed';$exitCode=$manifest.buildExit }
    else {
        $manifest.status='running';Save-Manifest
        $runArgs=@('run','--project',$project,'-c',$Configuration,'--no-build','--')
        if ($List) { $runArgs+=@('--acceptance-list') }
        else {
            $manifest.status='resolvingResources';$manifest['resourceReport']=$resourceReport;Save-Manifest
            $resolved=Resolve-ValidationResources -SourceRoot $Resources -ManifestPath (Join-Path $root 'evidence/np5-required-resources.json') -StagePath $stage -ReportPath $resourceReport -AdOnly:$AdOnly
            $manifest.status='running';Save-Manifest
            $runArgs+=@($resolved,$root,'--acceptance-report',$report)
            foreach ($name in $Group) { $runArgs+=@('--acceptance-group',$name) }
        }
        if ($AdOnly) { $runArgs+=@("--ad-only") }
        $manifest.acceptanceExit=Invoke-Logged -CommandArgs $runArgs -Log (Join-Path $runDir 'acceptance.log')
        $exitCode=$manifest.acceptanceExit
        if ($exitCode -eq 0 -and -not $List) {
            if (-not (Test-Path -LiteralPath $report)) { throw 'Acceptance report missing despite successful exit.' }
            $result=Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
            $scopeValid=if ($AdOnly) { $result.catalog -eq 'ad' -and $result.scopeVersion -eq 173 -and $result.scopeRegistered -eq ($result.registered-2) -and -not $result.fullPass } else { $result.catalog -eq 'aggregate' }
            $allPassed=if ($AdOnly) { $result.scopePass } else { $result.fullPass }
            if ($result.schema -ne 2 -or -not $scopeValid -or -not $result.complete -or $result.failed -ne 0 -or $result.passed -ne $result.selected -or $result.selected -lt 1 -or ($Group.Count -eq 0 -and -not $allPassed) -or ($Group.Count -gt 0 -and $result.selected -ne $Group.Count)) { throw 'Acceptance report is incomplete or inconsistent.' }
        }
        $manifest.status=if ($exitCode -ne 0) {'acceptanceFailed'} elseif ($List) {'listed'} elseif ($Group.Count -gt 0) {'selectedGroupsPassed'} elseif ($AdOnly) {'managedAdScopePassed'} else {'managedAggregatePassed'}
    }
} catch { $manifest.status='blocked';$manifest.error=$_.Exception.Message;$exitCode=1;Write-Warning $manifest.error }
finally { if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue };$manifest['finishedUtc']=[DateTime]::UtcNow.ToString('o');Save-Manifest;Pop-Location;Write-Host "Validation artifacts: $runDir" }
exit $exitCode
