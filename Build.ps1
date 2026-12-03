param([ValidateSet('Debug','Release')][string]$Configuration='Release', [string]$Generator='', [string]$Resources='', [switch]$Incremental, [switch]$AdOnly, [ValidateSet('app','app-managed')][string]$Output='app')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
foreach ($tool in @('dotnet','cmake')) { if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { throw "Missing $tool. See README.md." } }
function Invoke-Checked([string]$Command,[string[]]$Arguments) { & $Command @Arguments; if ($LASTEXITCODE -ne 0) { throw "$Command exited $LASTEXITCODE" } }
# Always recreate the publish directory to prevent files from a previous build surviving.
$appDir="build/$Output"
if ($Resources -and (Test-Path -LiteralPath 'build/np5-acceptance.json')) { Remove-Item -LiteralPath 'build/np5-acceptance.json' -Force }
if (Test-Path -LiteralPath $appDir) { Remove-Item -LiteralPath $appDir -Recurse -Force }
if (-not $Incremental) {
  foreach ($dir in @('build/native-managed','Core/obj','Core/bin','Editor/obj','Editor/bin','Tests/obj','Tests/bin')) { if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force } }
}
Invoke-Checked 'dotnet' @('run','--project','Tests/DSF.MenusMaster.Parity.csproj','-c',$Configuration,'--','--source-contract',$PSScriptRoot)
# Catch WPF compilation errors before spending time building the native renderer.
Invoke-Checked 'dotnet' @('build','Editor/DSF.MenusMaster.Editor.csproj','-c',$Configuration)
$cmakeArgs=@('-S','Native','-B','build/native-managed','-A','x64');if ($Generator) { $cmakeArgs+=@('-G',$Generator) }
Invoke-Checked 'cmake' $cmakeArgs
Invoke-Checked 'cmake' @('--build','build/native-managed','--config',$Configuration)
$dll=Join-Path $PSScriptRoot "build/native-managed/$Configuration/DSFMenusD3D9_v2.dll"
Invoke-Checked 'dotnet' @('run','--project','Tests/DSF.MenusMaster.Parity.csproj','-c',$Configuration,'--',$PSScriptRoot,$dll,'--managed-build-contract')
Invoke-Checked 'dotnet' @('publish','Editor/DSF.MenusMaster.Editor.csproj','-c',$Configuration,'--self-contained','false','-o',$appDir)
$published=Join-Path $PSScriptRoot "$appDir/DSFMenusD3D9_v2.dll"
Copy-Item -LiteralPath $dll -Destination $published -Force
if ((Get-FileHash -LiteralPath $dll).Hash -ne (Get-FileHash -LiteralPath $published).Hash) { throw 'Native DLL copy hash mismatch' }
Invoke-Checked 'dotnet' @('run','--project','Tests/DSF.MenusMaster.Parity.csproj','-c',$Configuration,'--no-build','--',$PSScriptRoot,$published,'--managed-build-contract')
Invoke-Checked 'dotnet' @('run','--project','Tests/DSF.MenusMaster.Parity.csproj','-c',$Configuration,'--no-build','--','--managed-publish-contract',(Join-Path $PSScriptRoot $appDir))
$debugDir=Join-Path $PSScriptRoot "Editor/bin/$Configuration/net10.0-windows"
New-Item -ItemType Directory -Path $debugDir -Force | Out-Null
$debugDll=Join-Path $debugDir 'DSFMenusD3D9_v2.dll'
Copy-Item -LiteralPath $dll -Destination $debugDll -Force
if ((Get-FileHash -LiteralPath $dll).Hash -ne (Get-FileHash -LiteralPath $debugDll).Hash) { throw 'Debug renderer DLL copy hash mismatch' }
if ($Resources) {
  . (Join-Path $PSScriptRoot 'Resolve-ValidationResources.ps1')
  $resourceStage=Join-Path $PSScriptRoot ('build/reference-resources-'+[Guid]::NewGuid().ToString('N'))
  try {
    $resolved=Resolve-ValidationResources -SourceRoot $Resources -ManifestPath (Join-Path $PSScriptRoot 'evidence/np5-required-resources.json') -StagePath $resourceStage -ReportPath (Join-Path $PSScriptRoot 'build/np5-resources-resolved.json') -AdOnly:$AdOnly
    $acceptanceArgs=@('run','--project','Tests/DSF.MenusMaster.Parity.csproj','-c',$Configuration,'--no-build','--',$resolved,$PSScriptRoot,'--acceptance-report',(Join-Path $PSScriptRoot 'build/np5-acceptance.json'))
    if ($AdOnly) { $acceptanceArgs+=@('--ad-only') }
    Invoke-Checked 'dotnet' $acceptanceArgs
  } finally { if (Test-Path -LiteralPath $resourceStage) { Remove-Item -LiteralPath $resourceStage -Recurse -Force -ErrorAction SilentlyContinue } }
}
Write-Host "Build output: $PSScriptRoot/$appDir/DSF.MenusMaster.Editor.exe"
