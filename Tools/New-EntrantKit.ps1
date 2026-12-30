# Create clean, self-contained handouts. Never copy the working tree, history, logs, or submissions.
param([string[]]$Authors=@('Dot','Cat','Fish'),[string]$Output,[string]$Workspace,[switch]$Practice)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).ProviderPath
if(!$Output){$Output=Join-Path $root 'Octagon\发题'}
$outDir=[IO.Directory]::CreateDirectory($Output).FullName
$source=Join-Path $root 'Assets\Duel\Core'
function Read-KitFile([string]$Path){ [IO.File]::ReadAllText($Path) }
$base=[ordered]@{}
foreach($name in 'AirCombat','BladeGeometry','CombatRules','Fight','FighterStats','MoveBook','Passives','PlatformEffects','Rien','RienData','Roster','WeaponEffects'){
    $base["Core/$name.cs"]=Read-KitFile "$source\$name.cs"
}
# Include only the projection and input API up through AirTactics, not the game catalogue.
$api=Read-KitFile "$source\Strategies.cs"
$end=$api.IndexOf('    // The catalogue stores factories',[StringComparison]::Ordinal)
if($end -lt 0){throw 'Check the strategy API boundary before exporting'}
$base['Core/Strategies.cs']=$api.Substring(0,$end).TrimEnd()+"`n}`n"
foreach($name in 'Sparring','WhiteDragon'){$base["样例区/$name.cs"]=Read-KitFile "$source\$name.cs"}
foreach($name in 'CatTrainerVal','FishTrainerVerg','CatTrainerRien'){
    $base["样例区/$name.cs"]=Read-KitFile "$source\Training\$name.cs"
}
foreach($name in 'Trial.cs','Trial.csproj'){$base[$name]=Read-KitFile "$PSScriptRoot\Entrant\$name"}
$base['Test.cmd']=('@echo off','cd /d "%~dp0"','dotnet run -c Release','pause','') -join "`r`n"
$rules=Read-KitFile "$root\Octagon\参赛区\赛前须知.md"
$guide=Read-KitFile "$root\Docs\StrategyDuel.md"
$base['操作说明.md']=($guide.Substring($guide.IndexOf('## 每帧怎么出招')) -replace '\[([^\]]+)\]\((?!InterruptLevels\.md\))[^)]+\)','$1')
$base['InterruptLevels.md']=(Read-KitFile "$root\Docs\InterruptLevels.md").Replace('../Assets/Duel/Core/','Core/')
if($Workspace){
    if(Test-Path -LiteralPath $Workspace){throw "Use a new workspace: $Workspace"}
    $Workspace=[IO.Directory]::CreateDirectory($Workspace).FullName
}
if($Practice){$Authors=@('公开训练包')}
foreach($author in $Authors) {
    if($author -cnotmatch '^\p{L}[\p{L}\p{Nd}_]{0,23}$'){throw 'Invalid author prefix'}
    if($Practice){
        $base['训练说明.md']=@'
# 八角笼公开训练包

自由练习，不计时，不提交成绩。安装 .NET SDK 6 或更新版本，解压后双击 Test.cmd，或在包根目录执行 dotnet run -c Release。

样例区可以直接阅读猫猫的 CatTrainerVal.cs、CatTrainerRien.cs 和大肥鱼的 FishTrainerVerg.cs。三位陪练各自固定一个角色。包内没有守擂 Boss 源码。

参赛区最初为空，先演示白龙娘的两组对局。放入自己的一至三份策略后，每份都会测七席，四场景左右各一次，共 56 局。三份稿共 168 局，双方观察对手均延迟 12 帧。使用固定种子 0 方便前后对照。

参赛文件用同一作者前缀，后接 Val、Verg 或 Rien，例如 DemoVal.cs。文件名与公开类名相同。策略在命名空间 Duel.Core 内，实现 IDuelStrategy，提供公开无参构造和 public Key Next(StrategyFrame m)。参见操作说明.md。
'@
        $base['参赛区/练习.md']='只放自己的策略。示例文件名为 DemoVal.cs、DemoVerg.cs 和 DemoRien.cs。'
    }else{
        $base['赛前须知.md']=$rules.Replace('作者Val.cs',"$($author)Val.cs").Replace('作者Verg.cs',"$($author)Verg.cs").Replace('作者Rien.cs',"$($author)Rien.cs")
        $base['参赛区/交稿.md']="请在此编写 $($author)Val.cs、$($author)Verg.cs 和 $($author)Rien.cs。三份合计 20 分钟。详见根目录的赛前须知.md。"
    }
    $dest=Join-Path $outDir "$author.zip"
    if(Test-Path -LiteralPath $dest){throw "Already exists: $dest"}
    $zip=[IO.Compression.ZipFile]::Open($dest,[IO.Compression.ZipArchiveMode]::Create)
    try{
        foreach($item in $base.GetEnumerator()){
            $w=[IO.StreamWriter]::new($zip.CreateEntry($item.Key).Open(),[Text.UTF8Encoding]::new($false))
            try{$w.Write($item.Value)}finally{$w.Dispose()}
        }
    }finally{$zip.Dispose()}
    Write-Output $dest
    if($Workspace){
        $folder=Join-Path $Workspace $author
        [IO.Compression.ZipFile]::ExtractToDirectory($dest,$folder)
        Write-Output $folder
    }
}
