# Compatibility entry point; both scripts build the identical native/managed project.
param([ValidateSet('Debug','Release')][string]$Configuration='Release', [string]$Generator='', [string]$Resources='', [switch]$Incremental, [switch]$AdOnly)
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'Build.ps1') -Configuration $Configuration -Generator $Generator -Resources $Resources -Incremental:$Incremental -AdOnly:$AdOnly -Output app-managed
