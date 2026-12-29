# Run in PowerShell with Git available. No network or source checkout required.
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$manifest = Import-Csv -LiteralPath (Join-Path $project 'Docs/Sources.tsv') -Delimiter ([char]9) -Encoding UTF8
$names = @($manifest.target_relative_to_Duel_resources)
if (($names | Sort-Object -Unique).Count -ne $names.Count) { throw 'Duplicate destinations' }
Push-Location -LiteralPath $project
try {
    $actual = @($names | ForEach-Object {
        if ($_.StartsWith('Assets/StreamingAssets/')) { $_ } else { "Assets/Duel/Resources/Duel/$_" }
    } | git hash-object --no-filters --stdin-paths)
    if ($LASTEXITCODE -ne 0 -or $actual.Count -ne $names.Count) { throw 'Failed to read assets' }
    for ($i=0; $i -lt $actual.Count; $i++) {
        if ($actual[$i] -ne $manifest[$i].git_blob) { throw "Resource changed: $($names[$i])" }
    }
    # The source mod also contains a Rodion identity pose. Catch it even if renamed.
    $poses = @(Get-ChildItem -LiteralPath 'Assets/Duel/Resources/Duel/A','Assets/Duel/Resources/Duel/Motion/A' -Recurse -Filter '*.png' -File |
        ForEach-Object { $_.FullName } | git hash-object --no-filters --stdin-paths)
    if ($LASTEXITCODE -ne 0 -or !$poses.Count) { throw 'Could not check Valencina sprites' }
    if ($poses -contains '0aad4640fd25d22942e83b9316cdb46ee5f246bd') {
        throw 'Rodion skill1_7.png cannot be used for Valencina. See CONTRIBUTING.md.'
    }
    Write-Output "Verified $($actual.Count) resources against Docs/Sources.tsv"
} finally {
    Pop-Location
}
