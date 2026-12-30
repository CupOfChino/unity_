using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Duel.Core;

namespace Octagon
{
    sealed class Report
    {
        const int Edge=Fight.Right-Fight.Left;
        readonly int gap;
        readonly bool platforms,sample,matrix,recordBoth;
        readonly List<Round> rounds=new();
        readonly MemoryStream tape=new();
        readonly StringBuilder seats=new();
        readonly BinaryWriter film;
        public Report(int gap,bool platforms,bool sample,bool matrix,bool recordBoth)
        {
            this.gap=gap;
            this.platforms=platforms;
            this.sample=sample;
            this.matrix=matrix;this.recordBoth=recordBoth;
            if(matrix && gap>=Edge) throw new ArgumentException("两种开局的间距必须不同。");
            film=new BinaryWriter(tape);
            film.Write(0x414C5544); // DULA adds Start.RienSeed to each scene header.
        }

        public void Add(Entry a,Entry b,int d,bool swap,bool arena,uint seed)
        {
            bool raised=arena;
            if(d!=gap && !(matrix && d==Edge)) throw new ArgumentException("未知的开局间距。");
            try
            {
                var r=new Round(a,b,d,swap,raised,swap && !recordBoth ? null : film,seed);
                rounds.Add(r);
                if(!swap || recordBoth) seats.Append(r.Left.Strategy.Name).Append('\t').AppendLine(r.Right.Strategy.Name);
            }
            catch(Exception ex)
            {
                throw new InvalidDataException($"{a.Id} × {b.Id}，{(raised?"高台":"平地")}，间距 {d}，换边 {swap}，种子 {seed}。{ex.Message}",ex);
            }
        }

        string Opening(int d) => matrix ? (d==Edge?"两端":"四分位") : "主赛";
        string Table()
        {
            string[] stats={"命中含破防","完美格挡","普通格挡","完美闪避","主动解控","最高连击","耗弹","补给","绽放完成帧","绽放时生命","绽放时对方生命","大招启动","大招终击命中","闭嘴命中","高温扣血","拼刀占优","首次命中帧","解兔末段命中","陷入混乱","摘面启动帧","大招直伤","大招削盾","安魂弥撒启动"};
            static string Values(Stats s) => string.Join(",",new[]{s.Hits,s.Parry,s.Block,s.Dodge,s.Escape,s.Combo,s.Ammo,s.Supply,s.Shift,s.HpAtShift,s.EnemyHpAtShift,s.Super,s.Finish,s.Kick,s.Heat,s.Clash,s.First,s.Rabbit,s.Stagger,s.Unmask,s.SuperHp,s.SuperShield,s.Requiem});
            var csv=new StringBuilder("序号,赛程,间距,场地,P1,P2,胜方,结果,P1生命,P2生命,P1护盾,P2护盾,帧数,拼刀,");
            csv.Append(string.Join(",",new[]{"P1","P2"}.SelectMany(p=>stats.Select(s=>p+s))));
            csv.AppendLine(",赛区,对手信息延迟帧,抽签种子,回放号");
            int i=0;
            foreach(var r in rounds)
            {
                var m=r.End;
                string winner=r.Winner==0?"平局":r.Winner>0?"P1":"P2";
                csv.AppendLine(string.Join(",",++i,Opening(r.Gap),r.Gap,m.Platforms?"双平台":"平地",
                    r.Left.Id,r.Right.Id,winner,m.Knockout?"KO":"超时",m.P1.Hp,m.P2.Hp,m.P1.Shield,m.P2.Shield,
                    m.Frame,r.Clashes,Values(r.One),Values(r.Two),sample?"样例区":"参赛区",StrategyViews.DelayFrames,r.Start.RienSeed,
                    recordBoth ? i : r.Swapped ? 0 : (i+1)/2));
            }
            return csv.ToString();
        }

        static object Side(Entry who,Stats s,int hp,int shield)
            => new {id=who.Id,author=who.Label,role=who.Fighter,hp,shield,stats=s};
        string Page()
        {
            using var stream=typeof(Report).Assembly.GetManifestResourceStream("Report");
            using var html=new StreamReader(stream);
            var data=new { gap,matrix,recordBoth,edge=Edge,delay=StrategyViews.DelayFrames,rounds=rounds.Select(r=>new {
                seed=r.Start.RienSeed,d=r.Gap,p=r.End.Platforms,t=r.End.Frame,k=r.End.Knockout,w=r.Winner,s=r.Swapped,c=r.Clashes,
                a=Side(r.Left,r.One,r.End.P1.Hp,r.End.P1.Shield),
                b=Side(r.Right,r.Two,r.End.P2.Hp,r.End.P2.Shield)
            })};
            return html.ReadToEnd().Replace("八角笼 · 赛后战报",sample?"样例试跑 · 不计成绩":"八角笼 · 正式战报")
                .Replace("/*RESULTS*/",JsonSerializer.Serialize(data,
                new JsonSerializerOptions{IncludeFields=true}));
        }

        // The four files are one result. Keep the prior bytes in memory only
        // during publication so a locked CSV cannot leave a new tape with old scores.
        static void Publish(string dir,Dictionary<string,byte[]> files)
        {
            Directory.CreateDirectory(dir);
            var originals=new Dictionary<string,byte[]>();
            var changed=new Stack<string>();
            try
            {
                foreach(var item in files)
                {
                    string dest=Path.Combine(dir,item.Key);
                    if(File.Exists(dest)) originals[dest]=File.ReadAllBytes(dest);
                    File.WriteAllBytes(dest+".pending",item.Value);
                }
                foreach(string name in files.Keys)
                {
                    string dest=Path.Combine(dir,name);
                    File.Move(dest+".pending",dest,true);
                    changed.Push(dest);
                }
            }
            catch
            {
                while(changed.TryPop(out string dest))
                {
                    if(originals.TryGetValue(dest,out var old))
                    {
                        File.WriteAllBytes(dest+".pending",old);
                        File.Move(dest+".pending",dest,true);
                    }
                    else File.Delete(dest);
                }
                throw;
            }
            finally
            {
                foreach(string name in files.Keys) File.Delete(Path.Combine(dir,name)+".pending");
            }
        }

        public void Save(string dir,bool blind)
        {
            film.Flush();
            string page=Page();
            var csv=Encoding.UTF8.GetBytes("\ufeff"+Table());
            Publish(dir,new Dictionary<string,byte[]> {
                ["rounds.csv"]=csv, ["index.html"]=Encoding.UTF8.GetBytes(page),
                ["inputs.bin"]=tape.ToArray(), ["lineups.tsv"]=Encoding.UTF8.GetBytes(seats.ToString())
            });
            Console.WriteLine($"{rounds.Count} 场按键回放终态已核对。战报在 {dir}");
            if(blind) return;
            void Scores(string title,IEnumerable<Round> group)
            {
                Console.WriteLine(title);
                foreach(var pair in group.GroupBy(r=>r.Swapped?(r.Right.Id,r.Left.Id):(r.Left.Id,r.Right.Id)))
                {
                    int w=pair.Count(r=>(r.Swapped?-r.Winner:r.Winner)>0);
                    int d=pair.Count(r=>r.Winner==0);
                    Console.WriteLine($"{pair.Key.Item1} {w} ∶ {pair.Count()-d-w} {pair.Key.Item2}，平 {d}");
                }
            }
            Scores(sample?"样例试跑 · 不计成绩":"总成绩",rounds);
            if(matrix)
                foreach(var group in rounds.GroupBy(r=>(r.End.Platforms,r.Gap)))
                    Scores($"{(group.Key.Platforms?"高台":"平地")} · {Opening(group.Key.Gap)}",group);
        }
    }
}
