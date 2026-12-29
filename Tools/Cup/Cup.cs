using Duel.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Octagon
{
    // Compiled only by the tournament project. Nothing writes to the Unity tree.
    record Entry(string Id, string Author, Role Role, Strategy Strategy)
    {
        public string Label => Author switch { "Dot"=>"小 Dot", "Cat"=>"猫猫", _=>Author };
        public string Fighter => Role==Role.Val ? "瓦伦希娜" : "维吉里乌斯";
        public static Entry Load(string id)
        {
            if(!Regex.IsMatch(id,@"^\p{L}[\p{L}\p{Nd}_]{0,23}(Val|Verg)\z"))
                throw new ArgumentException($"文件名 {id}.cs 不符合约定，示例为 FoxVal.cs 或 FoxVerg.cs。");
            Role role=id.EndsWith("Val",StringComparison.Ordinal) ? Role.Val : Role.Verg;
            string author=id.Substring(0,id.Length-role.ToString().Length);
            var type=typeof(Cup).Assembly.GetType("Duel.Core."+id);
            if(type==null || !type.IsPublic || !type.IsClass || type.IsAbstract ||
                !typeof(IDuelStrategy).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes)==null)
                throw new ArgumentException($"{id}.cs 需包含公开类 Duel.Core.{id}，实现 IDuelStrategy 并提供公开无参构造。");
            Strategy strategy=id switch {
                "DotVal"=>Strategies.DotVal, "DotVerg"=>Strategies.DotVerg,
                "CatVal"=>Strategies.CatVal, "CatVerg"=>Strategies.CatVerg,
                _=>new Strategy(id,role,()=>(IDuelStrategy)Activator.CreateInstance(type))
            };
            return new Entry(id,author,role,strategy);
        }
    }

    static class Cup
    {
        const int DefaultGap=1280;
        static readonly string[] House={"DotVal","DotVerg","CatVal","CatVerg"};
        static readonly string Folder=typeof(Cup).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a=>a.Key=="CupFolder").Value;
        static List<Entry> Entries(bool all)
        {
            // Two or more entrants form a private bracket. A single entrant challenges
            // the house. Never silently use a bundled bot for a missing submitted role.
            var guest=Directory.GetFiles(Folder,"*.cs").Select(p=>Entry.Load(Path.GetFileNameWithoutExtension(p)))
                .OrderBy(e=>e.Id,StringComparer.Ordinal).ToList();
            var entrants=guest.Select(e=>e.Author).ToHashSet();
            if(entrants.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=entrants.Count)
                throw new ArgumentException("同一位操作者的大小写需要一致。");
            if(entrants.Any(name=>new[]{"Dot","Cat"}.Any(h=>h!=name && h.Equals(name,StringComparison.OrdinalIgnoreCase))))
                throw new ArgumentException("内置作者请沿用 Dot 和 Cat 的大小写。");
            if(entrants.Contains("猫猫"))
                throw new ArgumentException("显示名「猫猫」已经由 Cat 使用，请沿用 CatVal 和 CatVerg 或另取名称。");
            if(entrants.Count<2 || all)
                foreach(var id in House)
                {
                    var e=Entry.Load(id);
                    if(!entrants.Contains(e.Author)) guest.Add(e);
                }
            return guest;
        }

        static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding=new UTF8Encoding(false);
                bool quick=false,blind=false,flat=false,all=false;
                int gap=DefaultGap;
                string a=null,b=null;
                for(int i=0;i<args.Length;i++)
                {
                    switch(args[i])
                    {
                        case "--quick": quick=true; break;
                        case "--blind": blind=true; break;
                        case "--all": all=true; break;
                        case "--flat": flat=true; break;
                        case "--gap" when i+1<args.Length && int.TryParse(args[i+1],out gap):
                            i++; break;
                        case "--pair" when i+2<args.Length:
                            a=args[++i]; b=args[++i]; break;
                        default: throw new ArgumentException("用法为 --quick --blind --all --flat --gap 1280 --pair DotVal CatVerg，可单独使用。");
                    }
                }
                if(gap<Fight.Gap || gap>Fight.Right-Fight.Left || gap%2!=0)
                    throw new ArgumentException($"间距应为 {Fight.Gap} 到 {Fight.Right-Fight.Left} 的偶数。");
                if(a!=null && a==b) throw new ArgumentException("请选择两套不同的脚本。同一脚本自练可在游戏菜单中选择。");
                var players=Entries(all || a!=null);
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
                var extra=quick ? Array.Empty<int>() :
                    Enumerable.Range(0,100).Select(i=>240+28*i).Where(d=>d!=gap).ToArray();
                Console.WriteLine($"八角笼  ·  {pairs.Count} 组对阵  ·  每组 {1+extra.Length} 个间距，逐组换边");
                var report=new Report(gap,!flat);
                foreach(var pair in pairs)
                {
                    Console.WriteLine($"{pair.A.Id}  ×  {pair.B.Id}");
                    foreach(int d in new[]{gap}.Concat(extra))
                    {
                        report.Add(pair.A,pair.B,d,false);
                        report.Add(pair.A,pair.B,d,true);
                    }
                }
                report.Save(Path.Combine(Folder,"Results"),blind);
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
