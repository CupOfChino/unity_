# Run from a fresh PowerShell process. Only the input generator and the pure C# simulation are used.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$files = (Get-ChildItem -LiteralPath (Join-Path $root 'Assets/Duel/Core') -Filter '*.cs' -File).FullName
$files += (Join-Path $PSScriptRoot 'MeasurePace.cs')
Add-Type -Path $files -CompilerOptions '/optimize+'
[PaceReport]::Run(200)
