# Only the existing entrant exporter may decide what a contestant sees.
param([Parameter(Mandatory)][string]$Names,[Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
& (Join-Path $root 'New-EntrantKit.ps1') -Authors ($Names -split ',') -Output (Join-Path $Destination 'packages') -Workspace (Join-Path $Destination 'players')
