using Duel.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Octagon
{
    // Compiled only by the tournament project. Nothing writes to the Unity tree.
    record Entry(string Id, string Author, Role Role, Strategy Strategy)
    {
        public string Label => Author switch { "Dot"=>"小 Dot", "Cat"=>"猫猫", "Fish"=>"大肥鱼",
            "BossDot"=>"小 Dot · BOSS", "CatTrainer"=>"猫猫 · 高级陪练", "FishTrainer"=>"大肥鱼 · 高级陪练", _=>Author };
        public static Entry Benchmark(Strategy pilot,bool boss)
        {
            var role=pilot.FixedRole.Value;
            string author=boss?"Boss"+pilot.Portrait:pilot.Portrait+"Trainer";
            string id=author+role;
            return new Entry(id,author,role,new Strategy(id,role,pilot.Create,pilot.Portrait));
        }
        public string Fighter => Roster.Get(Role).Name;
        public static Entry Load(string id)
        {
            if(!Regex.IsMatch(id,@"^\p{L}[\p{L}\p{Nd}_]{0,23}(Val|Verg|Rien)\z"))
                throw new ArgumentException($"文件名 {id}.cs 不符合约定，示例为 FoxVal.cs、FoxVerg.cs 或 FoxRien.cs。");
            Role role=id.EndsWith("Val",StringComparison.Ordinal) ? Role.Val :
                id.EndsWith("Rien",StringComparison.Ordinal) ? Role.Rien : Role.Verg;
            string author=id.Substring(0,id.Length-role.ToString().Length);
            var type=typeof(Cup).Assembly.GetType("Duel.Core."+id);
            if(type==null || !type.IsPublic || !type.IsClass || type.IsAbstract ||
                !typeof(IDuelStrategy).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes)==null)
                throw new ArgumentException($"{id}.cs 需包含公开类 Duel.Core.{id}，实现 IDuelStrategy 并提供公开无参构造。");
            var strategy=new Strategy(id,role,()=>(IDuelStrategy)Activator.CreateInstance(type));
            return new Entry(id,author,role,strategy);
        }
    }

    static class Cup
    {
        const int DefaultGap=Fight.Width/2;
        static string Setting(string key)=>typeof(Cup).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a=>a.Key==key).Value;
        static readonly string Root=Setting("CupFolder"), Zone=Setting("Zone");
        static readonly string Folder=Path.Combine(Root,Zone);
        static readonly bool Sample=Zone=="样例区";
        static List<Entry> Entries()
        {
            if(!Directory.Exists(Folder)) throw new DirectoryNotFoundException("找不到"+Folder);
            if(!Sample && Directory.EnumerateFiles(Root,"*.cs").Any())
                Console.Error.WriteLine("Octagon 根目录的 .cs 不会参赛，请把参赛稿放入参赛区。");
            var guest=Directory.GetFiles(Folder,"*.cs").Select(p=>Entry.Load(Path.GetFileNameWithoutExtension(p)))
                .OrderBy(e=>e.Id,StringComparer.Ordinal).ToList();
            var entrants=guest.Select(e=>e.Author).ToHashSet();
            if(entrants.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=entrants.Count)
                throw new ArgumentException("同一位操作者的大小写需要一致。");
            if(entrants.Any(name=>new[]{"Dot","Cat","Fish"}.Any(h=>h!=name && h.Equals(name,StringComparison.OrdinalIgnoreCase))))
                throw new ArgumentException("请沿用 Dot、Cat、Fish 的大小写。");
            if(entrants.Overlaps(new[]{"猫猫","大肥鱼","白龙娘","普通电脑"}))
                throw new ArgumentException("请使用约定的作者前缀，勿占用显示名或样例名。");
            if(entrants.Any(x=>new[]{"BossDot","CatTrainer","FishTrainer"}.Contains(x,StringComparer.OrdinalIgnoreCase)))
                throw new ArgumentException("该代号为固定陪练或 Boss 保留，请换一个作者名。");
            if(Sample)
            {
                guest.Add(new Entry("白龙娘Val","白龙娘",Role.Val,Strategies.Dragon));
                guest.Add(new Entry("普通电脑Val","普通电脑",Role.Val,Strategies.Computer));
                guest.Add(new Entry("普通电脑Verg","普通电脑",Role.Verg,Strategies.Computer));
                guest.Add(new Entry("普通电脑Rien","普通电脑",Role.Rien,Strategies.Computer));
                guest.AddRange(Strategies.Advanced.Select(s=>Entry.Benchmark(s,false)));
            }
            return guest;
        }

        // One private draw after entries have closed. Reuse its order across
        // opponents and both seats. Only the published results reveal the list.
        static uint[] Draws(int count,string list)
        {
            const int limit=64;
            if(list!=null)
            {
                var parts=list.Split(',');
                if(parts.Length>limit) throw new ArgumentException("种子最多 64 枚。");
                var values=new uint[parts.Length];
                for(int i=0;i<parts.Length;i++)
                    if(!uint.TryParse(parts[i],out values[i]))
                        throw new ArgumentException("种子须为无符号 32 位整数，以英文逗号分隔。");
                if(values.Distinct().Count()!=values.Length)
                    throw new ArgumentException("种子不能重复。");
                return values;
            }
            if(count<1 || count>limit) throw new ArgumentException("抽签组数为 1 到 64。");
            var seeds=new List<uint>();
            while(seeds.Count<count)
            {
                uint seed=BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4));
                if(seed!=0 && !seeds.Contains(seed)) seeds.Add(seed);
            }
            return seeds.ToArray();
        }

        static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding=new UTF8Encoding(false);
                bool quick=false,blind=false,flat=false,custom=false;
                int gap=DefaultGap;
                int? draws=null;
                string list=null;
                bool recordBoth=false;
                string a=null,b=null;
                for(int i=0;i<args.Length;i++)
                {
                    switch(args[i])
                    {
                        case "--draws" when i+1<args.Length && draws==null && list==null && int.TryParse(args[i+1],out var n):
                            i++; draws=n; break;
                        case "--seeds" when i+1<args.Length && draws==null && list==null:
                            list=args[++i]; break;
                        case "--record-both": recordBoth=true; break;
                        case "--quick": quick=true; break;
                        case "--blind": blind=true; break;
                        case "--flat": flat=true; custom=true; break;
                        case "--gap" when i+1<args.Length && int.TryParse(args[i+1],out gap):
                            i++; custom=true; break;
                        case "--pair" when i+2<args.Length:
                            a=args[++i]; b=args[++i]; break;
                        default: throw new ArgumentException("可选 --quick --blind --flat --gap 1900 --pair DotVal CatVerg --record-both，--draws 8 与 --seeds 12,34 二选一。");
                    }
                }
                if(gap<Fight.Gap || gap>Fight.Right-Fight.Left || gap%2!=0)
                    throw new ArgumentException($"间距应为 {Fight.Gap} 到 {Fight.Right-Fight.Left} 的偶数。");
                if(a!=null && a==b) throw new ArgumentException("请选择两套不同的脚本。同一脚本自练可在游戏菜单中选择。");
                bool matrix=!quick && !custom;
                Console.WriteLine($"【{Zone}】所有脚本看到 {StrategyViews.DelayFrames} 帧前的对手（0.2 秒），自身状态与按键即时。");
                var players=Entries();
                using var lease=new FileStream(Path.Combine(Folder,".cup-running"),FileMode.CreateNew,
                    FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose);
                var pairs=new List<(Entry A,Entry B)>();
                if(a!=null)
                {
                    Entry Pick(string id) => players.SingleOrDefault(e=>e.Id==id) ??
                        throw new ArgumentException("未找到参赛策略 "+id);
                    pairs.Add((Pick(a),Pick(b)));
                }
                else
                {
                    for(int i=0;i<players.Count;i++)
                    for(int j=i+1;j<players.Count;j++)
                        if(players[i].Author!=players[j].Author) pairs.Add((players[i],players[j]));
                    // Cross-role games first. Each ordered fixture still gets both seats.
                    pairs=pairs.OrderBy(p=>p.A.Role==p.B.Role).ToList();
                }
                if(pairs.Count==0)
                    throw new ArgumentException(Zone+"需要至少两位操作者，请检查投稿和阵容。");
                var standard=new[]{(true,Fight.Right-Fight.Left),(true,DefaultGap),(false,Fight.Right-Fight.Left),(false,DefaultGap)};
                var scenes=matrix ? standard : new[]{(!flat,gap)};
                var seeds=Draws(draws??1,list);
                Console.WriteLine($"八角笼  ·  {seeds.Length} 组抽签  ·  {Zone}  ·  {pairs.Count} 组对阵  ·  {scenes.Length} 种场景，逐组换边");
                var report=new Report(gap,!flat,Sample,matrix,recordBoth);
                foreach(var seed in seeds)
                foreach(var pair in pairs)
                {
                    if(seed==seeds[0]) Console.WriteLine($"{pair.A.Id}  ×  {pair.B.Id}");
                    foreach(var (platforms,d) in scenes)
                    {
                        report.Add(pair.A,pair.B,d,false,platforms,seed);
                        report.Add(pair.A,pair.B,d,true,platforms,seed);
                    }
                }
                // One common draw for the entire side event, even in a multi-draw cup.
                // Targeted pairs and practice runs remain isolated.
                Report bosses=null;
                if(!Sample && a==null)
                {
                    var guards=Strategies.Bosses.Select(s=>Entry.Benchmark(s,true)).ToArray();
                    if(guards.Length==0)
                        Console.WriteLine("本机没有安装冻结的 Boss 阵容，仅运行正赛。");
                    else
                    {
                        if(guards.Length!=3 || guards.Select(g=>g.Role).Distinct().Count()!=3)
                            throw new InvalidOperationException("Boss 阵容需要三位不同角色。");
                        bosses=new Report(DefaultGap,true,false,true,true,boss:true);
                        foreach(var guest in players)
                        foreach(var guard in guards)
                        foreach(var (platforms,d) in standard)
                        {
                            bosses.Add(guest,guard,d,false,platforms,seeds[0]);
                            bosses.Add(guest,guard,d,true,platforms,seeds[0]);
                        }
                    }
                }
                report.Save(Path.Combine(Sample?Folder:Root,"Results"),blind,bosses);
                return 0;
            }
            catch(Exception ex)
            {
                Console.Error.WriteLine("本次比赛未完成。"+ex.Message);
                if(ex.InnerException!=null) Console.Error.WriteLine(ex.GetBaseException().Message);
                return 1;
            }
        }
    }
}
