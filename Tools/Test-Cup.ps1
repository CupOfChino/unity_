# Run with pwsh -File Tools/Test-Cup.ps1. No user submissions are compiled.
param([switch]$Player)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).ProviderPath
$project=Join-Path $root 'Tools\Cup\Cup.csproj'
$work=Join-Path $root 'Logs\CupChecks'
if (Test-Path -LiteralPath $work) {throw "Prior test output already exists at $work. Archive or clean it first."}
$env:DOTNET_CLI_TELEMETRY_OPTOUT=1
$env:DOTNET_NOLOGO=1
function New-CupFixture([string]$name,[string[]]$ids) {
    $path=Join-Path $work $name
    [IO.Directory]::CreateDirectory($path) | Out-Null
    foreach ($id in $ids) {
        $src="namespace Duel.Core { public sealed class $id : IDuelStrategy { public Key Next(StrategyFrame m) => Key.None; } }"
        [IO.File]::WriteAllText((Join-Path $path "$id.cs"),$src)
    }
    return $path
}
function Invoke-CupFixture([string]$path,[int]$count,[string[]]$options=@()) {
    $output= & dotnet run --project $project -c Release "-p:CupFolder=$path" -- --quick @options 2>&1
    $code=$LASTEXITCODE
    $result=Join-Path $path 'Results'
    if($count -eq 0) {
        if(!$code -or (Test-Path -LiteralPath $result) -or "$output" -notmatch "文件名") {throw "Bad rejection at $path $output"}
        return
    }
    if($code) {throw "$output"}
    $rows=@(Import-Csv -Encoding utf8 -LiteralPath (Join-Path $result 'rounds.csv'))
    $names=@(Get-Content -LiteralPath (Join-Path $result 'lineups.tsv') -Encoding utf8)
    $page=Get-Content -LiteralPath (Join-Path $result 'index.html') -Raw -Encoding utf8
    if($rows.Count -ne $count -or $names.Count*2 -ne $count -or $page.Contains('/*RESULTS*/')) {throw "Wrong output $path"}
    for($i=0;$i -lt $count;$i+=2) {
        if($rows[$i].P1 -ne $rows[$i+1].P2 -or $rows[$i].P2 -ne $rows[$i+1].P1) {throw "Missing seat swap $path"}
    }
    if($Player) {
        $log=Join-Path $path 'verify.log'
        $exe=Join-Path $root 'Builds\Windows\ProjectDuel.exe'
        $proc=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList @('-batchmode','-nographics','-duelWatchCheck',('"{0}"' -f $result),'-logFile',('"{0}"' -f $log)) -PassThru
        if(!$proc.WaitForExit(60000) -or $proc.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch "[Cup] verified $($names.Count)")) {throw "Player verification failed $log"}
        for($i=0;$i -lt $count;$i+=2) {
            $r=$rows[$i]
            $expected="[Cup] $($i/2+1) P1=$($r.P1生命) P2=$($r.P2生命) frames=$($r.帧数)"
            if(!(Select-String -LiteralPath $log -SimpleMatch $expected)){throw "Final state mismatch $log"}
        }
    }
    return $rows
}
$two=New-CupFixture 'new' @('FoxVal','FoxVerg','星星Val')
$rows=Invoke-CupFixture $two 4 @('--flat','--gap','760')
if($rows | Where-Object { $_.胜方 -ne '平局' -or $_.结果 -ne '超时' -or $_.间距 -ne 760 -or $_.场地 -ne '平地' }){throw 'Guests or timeout rules'}
$replace=New-CupFixture 'replace' @('DotVal','CatVerg')
$rows=Invoke-CupFixture $replace 2
if($rows | Where-Object { $_.胜方 -ne '平局' -or $_.帧数 -ne 5940 }){throw 'Bundled strategy used instead of submission'}
$solo=New-CupFixture 'one' @('DotVal')
$rows=Invoke-CupFixture $solo 4
if($rows | Where-Object { $_.P1 -eq 'DotVerg' -or $_.P2 -eq 'DotVerg' }){throw 'Duplicate team'}
$bad=New-CupFixture 'bad' @('Fox')
Invoke-CupFixture $bad 0
$stock=New-CupFixture 'house' @()
$rows=Invoke-CupFixture $stock 8
if(($rows|Where-Object {$_.P1 -eq 'DotVerg' -and $_.P2 -eq 'CatVerg'}).P1生命 -ne 913){throw 'Expected opening fixture changed, check rules and scripts'}
Write-Output "OK: dedicated entries, replacements, roster selection, rejection, side swaps, arena, timeout, rematch. Test data in $work"
