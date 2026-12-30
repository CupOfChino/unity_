# Rebuild the private, frozen lineup from the audited tournament archive.
# Source files stay outside the public training set and the contestant exporter.
param([string]$Archive)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (!$Archive) { $Archive = Join-Path $root 'Octagon/归档/第三届Boss挑战赛' }
$dest = Join-Path $root 'Assets/Duel/Core/LocalOperators/Boss'
$hashes = @{
    DotBossVal  = 'BD8774C3EC897A4B279EE7A2A25BF9B68238800A757832D31131BE119081ACEC'
    DotBossVerg = 'B053F4CB3C7A6B8C477090CA6488A1EE49F2057D6CA48F56CC2445CDBB73B012'
    DotBossRien = '620207A1D4E58DBC4F9422A2FB70F2362E486B9F694E0ABB1DAF2BCD259DABBA'
}
$files = @{}
foreach ($id in $hashes.Keys) {
    $src = Join-Path $Archive "封稿/$id.cs"
    if ((Get-FileHash -LiteralPath $src).Hash -ne $hashes[$id]) { throw "封稿校验失败 $id" }
    $content = [IO.File]::ReadAllText($src).Replace('namespace Duel.Core','namespace Duel.Core.Defenders')
    $files[$id] = "#define DUL9`n$content"
}
$files['Lineup'] = @'
namespace Duel.Core
{
    public static partial class Strategies
    {
        static partial void AddBosses(System.Collections.Generic.List<Strategy> bosses)
        {
            bosses.Add(new Strategy("小 Dot",Role.Val,()=>new Defenders.DotBossVal(),"Dot"));
            bosses.Add(new Strategy("小 Dot",Role.Verg,()=>new Defenders.DotBossVerg(),"Dot"));
            bosses.Add(new Strategy("小 Dot",Role.Rien,()=>new Defenders.DotBossRien(),"Dot"));
        }
    }
}
'@
foreach ($id in $files.Keys) {
    $path = Join-Path $dest "$id.cs"
    if ((Test-Path -LiteralPath $path) -and [IO.File]::ReadAllText($path) -cne $files[$id]) {
        throw "本机已有其他版本，请先核对 $path"
    }
}
[IO.Directory]::CreateDirectory($dest) | Out-Null
foreach ($id in $files.Keys) {
    [IO.File]::WriteAllText((Join-Path $dest "$id.cs"),$files[$id],[Text.UTF8Encoding]::new($false))
}
Write-Output "已核对并安装三位本机 Boss  $dest"
