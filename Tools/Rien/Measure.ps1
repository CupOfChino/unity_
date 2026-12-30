# 在工程根目录用独立的 PowerShell 7 进程运行，不需要打开 Unity。
param(
    [ValidateRange(1,10000)][int]$Rounds=120,
    [ValidateRange(0,200000)][int]$Offset=0,
    [ValidateSet('Both','Val','Verg')][string]$Opponent='Both',
    [switch]$Platforms,
    [switch]$Mirror,
    [switch]$NoSupply
)
$ErrorActionPreference='Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass='BelowNormal'
$root=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$files=(Get-ChildItem -LiteralPath "$root/Assets/Duel/Core" -Filter '*.cs' -File).FullName
$files+=Join-Path $PSScriptRoot 'RienProbe.cs'
Add-Type -Path $files -CompilerOptions '/optimize+'
[Duel.Core.Probe]::Run($Rounds,$Offset,$Opponent,$Platforms.IsPresent,$Mirror.IsPresent,$NoSupply.IsPresent)
