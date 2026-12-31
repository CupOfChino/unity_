# Run with pwsh -File Tools/Test-Cup.ps1. No user submissions are compiled.
param([switch]$Player)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).ProviderPath
$project=Join-Path $root 'Tools\Cup\Cup.csproj'
$work=Join-Path $root ('Logs\CupChecks\'+[guid]::NewGuid().ToString('N'))
$env:DOTNET_CLI_TELEMETRY_OPTOUT=1
$env:DOTNET_NOLOGO=1
function New-CupFixture([string]$name,[string[]]$ids,[switch]$Play) {
    $path=Join-Path $work $name
    [IO.Directory]::CreateDirectory("$path\参赛区") | Out-Null
    [IO.Directory]::CreateDirectory("$path\样例区") | Out-Null
    foreach ($id in $ids) {
        $src="namespace Duel.Core { public sealed class $id : IDuelStrategy { public Key Next(StrategyFrame m) => Key.None; } }"
        if($Play){
            # Sparring is a mutable struct. A readonly field would discard its state after every input.
            $src="namespace Duel.Core { public sealed class $id : IDuelStrategy { Sparring bot=new Sparring(731); public Key Next(StrategyFrame m) => bot.Next(m); } }"
        }
        [IO.File]::WriteAllText((Join-Path $path "参赛区\$id.cs"),$src)
    }
    return $path
}
function Invoke-CupFixture([string]$path,[int]$count,[string[]]$options=@(),[switch]$Sample,[switch]$Matrix) {
    $config=if ($Sample) {'Sample'} else {'Release'}
    $zone=if ($Sample) {'样例区'} else {'参赛区'}
    if(!$Matrix){$options=@('--quick')+$options}
    $output= & dotnet run --project $project -c $config "-p:CupFolder=$path" -- @options 2>&1
    $code=$LASTEXITCODE
    $result=if ($Sample) {"$path\样例区\Results"} else {"$path\Results"}
    if($count -eq 0) {
        if(!$code -or (Test-Path -LiteralPath $result) -or "$output" -notmatch "文件名") {throw "Bad rejection at $path $output"}
        return
    }
    if($code) {throw "$output"}
    $header=Get-Content -LiteralPath (Join-Path $result 'inputs.bin') -AsByteStream -TotalCount 4
    if([Text.Encoding]::ASCII.GetString([byte[]]$header) -cne 'DULM'){throw "Expected a DULM tape at $path"}
    $rows=@(Import-Csv -Encoding utf8 -LiteralPath (Join-Path $result 'rounds.csv'))
    $names=@(Get-Content -LiteralPath (Join-Path $result 'lineups.tsv') -Encoding utf8)
    $page=Get-Content -LiteralPath (Join-Path $result 'index.html') -Raw -Encoding utf8
    $boss=Join-Path $result 'Boss'
    if (!$Sample -and (Test-Path -LiteralPath "$root\Assets\Duel\Core\LocalOperators\Boss\Lineup.cs")) {
        $guests=@(Get-ChildItem -LiteralPath "$path\参赛区" -Filter '*.cs')
        $extra=@(Import-Csv -LiteralPath "$boss\rounds.csv")
        $lineups=@(Get-Content -LiteralPath "$boss\lineups.tsv")
        if($extra.Count -ne $guests.Count*24 -or $lineups.Count -ne $extra.Count -or !$page.Contains('Boss/index.html')){throw 'Missing Boss report'}
        foreach ($guest in $guests.BaseName) {
            foreach ($guard in 'BossDotVal','BossDotVerg','BossDotRien') {
                $series=@($extra|Where-Object {($_.P1 -eq $guest -and $_.P2 -eq $guard) -or ($_.P2 -eq $guest -and $_.P1 -eq $guard)})
                if($series.Count -ne 8 -or @($series|Group-Object 场地,间距,P1).Count -ne 8){throw "Wrong Boss fixture $guest / $guard"}
            }
        }
        if($extra|Where-Object {$_.赛区 -ne 'Boss挑战' -or $_.抽签种子 -ne $rows[0].抽签种子 -or $_.对手信息延迟帧 -ne 12}){throw 'Boss rules or draw mismatch'}
    } elseif(Test-Path -LiteralPath "$boss\rounds.csv"){throw 'Unexpected Boss report'}
    $step=if($options -contains '--record-both'){1}else{2}
    if($rows.Count -ne $count -or $names.Count*$step -ne $count -or $page.Contains('/*RESULTS*/')) {throw "Wrong output $path"}
    if($rows | Where-Object { $_.赛区 -ne $zone -or $_.对手信息延迟帧 -ne '12' }){throw "Wrong rules $path"}
    if($page.Contains('样例试跑') -ne $Sample.IsPresent -or !$page.Contains('"delay":12')){throw "Wrong report $path"}
    for($i=0;$i -lt $count;$i+=2) {
        if($rows[$i].抽签种子 -ne $rows[$i+1].抽签种子){throw "Seed changes on swap $path"}
        if($rows[$i].P1 -ne $rows[$i+1].P2 -or $rows[$i].P2 -ne $rows[$i+1].P1) {throw "Missing seat swap $path"}
    }
    $reader=[IO.BinaryReader]::new([IO.File]::OpenRead((Join-Path $result 'inputs.bin')))
    try {
        $reader.BaseStream.Position=4
        for($j=0;$j -lt $names.Count;$j++){
            $row=$rows[$j*$step]
            $reader.BaseStream.Position+=8
            $frames=$reader.ReadUInt16()
            $arena=$reader.ReadByte()
            $seed=$reader.ReadUInt32()
            $lineup=$row.P1+"`t"+$row.P2
            if($Sample){
                $lineup=$lineup -creplace '白龙娘Val','白龙娘' -creplace '普通电脑(Val|Verg|Rien)','原版电脑'
            }
            if($frames -ne ([int]$row.帧数+90) -or ($arena -eq 1) -ne ($row.场地 -eq '双平台') -or
               $seed -ne [uint32]$row.抽签种子 -or [int]$row.回放号 -ne ($j+1) -or
               $names[$j] -cne $lineup){throw "Wrong seeded header $path #$j"}
            $reader.BaseStream.Position+=4*$frames
        }
        if($reader.BaseStream.Position -ne $reader.BaseStream.Length){throw "Tape alignment $path"}
    } finally { $reader.Dispose() }
    if($Matrix){
        $groups=@($rows|Group-Object -Property 场地,间距)
        if($groups.Count -ne 4 -or ($groups|Where-Object Count -ne ($count / 4))){throw "Scene count $path"}
        if($rows|Where-Object { $_.间距 -notin '3350','1900' -or $_.场地 -notin '双平台','平地' -or
            ($_.间距 -eq '3350' -and $_.赛程 -ne '两端') -or ($_.间距 -eq '1900' -and $_.赛程 -ne '四分位') }){throw "Opening coordinates $path"}
    }
    if($Player) {
        $log=Join-Path $path 'verify.log'
        $exe=Join-Path $root 'Builds\Windows\ProjectDuel.exe'
        $proc=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList @('-batchmode','-nographics','-duelWatchCheck',('"{0}"' -f $result),'-logFile',('"{0}"' -f $log)) -PassThru
        if(!$proc.WaitForExit(60000) -or $proc.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch "[Cup] verified $($names.Count)")) {throw "Player verification failed $log"}
        for($i=0;$i -lt $count;$i+=$step) {
            $r=$rows[$i]
            $expected="[Cup] $($i/$step+1) P1=$($r.P1生命) P2=$($r.P2生命) frames=$($r.帧数)"
            if(!(Select-String -LiteralPath $log -SimpleMatch $expected)){throw "Final state mismatch $log"}
        }
    }
    return $rows
}
$two=New-CupFixture 'new' @('FoxVal','FoxVerg','星星Val')
[IO.File]::WriteAllText("$two\样例区\Broken.cs",'#error A sample must never compile in a tournament')
[IO.File]::WriteAllText("$two\Legacy.cs",'#error Old root submissions are not enrolled')
$rows=Invoke-CupFixture $two 4 @('--flat','--gap','760')
if($rows | Where-Object { $_.胜方 -ne '平局' -or $_.结果 -ne '超时' -or $_.间距 -ne 760 -or $_.场地 -ne '平地' }){throw 'Guests or timeout rules'}
$bad=New-CupFixture 'bad' @('Fox')
Invoke-CupFixture $bad 0
$three=New-CupFixture 'three' @('FishVal','FishVerg','DotVal','DotVerg','CatVal','CatVerg')
$rows=Invoke-CupFixture $three 96 -Matrix
if(@($rows|Where-Object {$_.P1 -like 'Fish*'}).Count -ne 32 -or ($rows|Where-Object { $_.胜方 -ne '平局' -or $_.帧数 -ne 5940 })){throw 'Three-author pairings'}
$roles='Val','Verg','Rien'
$ids=foreach($author in 'Dot','Cat','Fish'){foreach($role in $roles){"$author$role"}}
$trios=New-CupFixture 'trios' $ids -Play
$rows=Invoke-CupFixture $trios 216 -Matrix
foreach($id in $ids){
    $opponents=@($rows|Where-Object P1 -eq $id|Group-Object P2)
    $author=$id -replace '(Val|Verg|Rien)$',''
    if($opponents.Count -ne 6 -or ($opponents|Where-Object {$_.Count -ne 4 -or $_.Name.StartsWith($author)})){
        throw "Incomplete third cup pairings for $id"
    }
}
foreach($a in $roles){foreach($b in $roles){
    $group=@($rows|Where-Object {$_.P1.EndsWith($a) -and $_.P2.EndsWith($b)})
    if($group.Count -ne 24 -or ($group|Group-Object -Property 场地,间距|Where-Object Count -ne 6)){throw "Wrong scene coverage for $a vs $b"}
    if($a -ne $b -and !($group|Where-Object 胜方 -ne '平局')){throw "No decisive fixture for $a vs $b"}
}}
if(!($rows|Where-Object {[int]$_.P1摘面启动帧 -gt 0}) -or ($rows|Where-Object {
    ($_.P1.EndsWith('Rien') -and [int]$_.P1绽放完成帧 -gt 0) -or
    (!$_.P1.EndsWith('Rien') -and [int]$_.P1摘面启动帧 -gt 0)
})){throw 'Unmask events must be distinct from transformations'}
$seeded=New-CupFixture 'seeded' @('FoxRien','StarVerg','MoonRien') -Play
$rows=Invoke-CupFixture $seeded 72 @('--draws','3','--record-both') -Matrix
$seeds=@($rows.抽签种子|Select-Object -Unique)
if($seeds.Count -ne 3 -or '0' -in $seeds){throw 'Expected distinct nonzero draws'}
for($n=0;$n -lt 3;$n++){
    if($rows[($n*24)..($n*24+23)]|Where-Object 抽签种子 -ne $seeds[$n]){throw 'Different seed lists between contestants'}
}
$hash=(Get-FileHash -LiteralPath "$seeded/Results/inputs.bin").Hash
$rows=Invoke-CupFixture $seeded 72 @('--seeds',($seeds -join ','),'--record-both') -Matrix
if((Get-FileHash -LiteralPath "$seeded/Results/inputs.bin").Hash -ne $hash){throw 'Seeded rematch changed inputs'}
$rows=Invoke-CupFixture $seeded 12 @('--seeds','0,4294967295')
if($rows[0].抽签种子 -ne '0' -or $rows[-1].抽签种子 -ne '4294967295'){throw 'Seed boundary'}
$practice=New-CupFixture 'sample' @()
[IO.File]::WriteAllText("$practice\参赛区\Broken.cs",'#error No contestant code in sample runs')
$rows=Invoke-CupFixture $practice 136 -Sample -Matrix
if((Test-Path -LiteralPath "$practice\Results") -or ($rows|Where-Object { $_.P1 -notin '白龙娘Val','普通电脑Val','普通电脑Verg','普通电脑Rien','CatTrainerVal','FishTrainerVerg','CatTrainerRien' })){throw 'Sample isolation or matchup changed'}
Write-Output "OK: separate zones, seeded repeat, 12-frame sight, rejection, 96 + 216 fixtures, four arenas, swaps, timeout and rematch. Test data in $work"
