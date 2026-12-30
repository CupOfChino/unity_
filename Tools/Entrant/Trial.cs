using Duel.Core;
using Duel.Core.Training;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Regex = System.Text.RegularExpressions.Regex;

namespace Entrant
{
    static class Trial
    {
        record Player(string Name, Role Role, Func<IDuelStrategy> Create);
        static readonly Player Dragon = new("白龙娘·瓦", Role.Val, () => new WhiteDragon());
        static readonly Player CpuVal = new("普通电脑·瓦", Role.Val, () => new Sparring(731));
        static readonly Player CpuRien = new("普通电脑·里恩", Role.Rien, () => new Sparring(731));
        static readonly Player CpuVerg = new("普通电脑·维", Role.Verg, () => new Sparring(731));
        static readonly Player[] Advanced = {
            new("猫猫·瓦", Role.Val, () => new CatTrainerVal()),
            new("大肥鱼·维", Role.Verg, () => new FishTrainerVerg()),
            new("猫猫·里恩", Role.Rien, () => new CatTrainerRien())
        };

        static List<Player> Entries()
        {
            var entries = new List<Player>();
            if (!Directory.Exists("参赛区")) return entries;
            string author = null;
            foreach (var path in Directory.GetFiles("参赛区", "*.cs").OrderBy(p => p, StringComparer.Ordinal))
            {
                string id = Path.GetFileNameWithoutExtension(path);
                var name = Regex.Match(id, @"^(\p{L}[\p{L}\p{Nd}_]{0,23})(Val|Verg|Rien)\z");
                if (!name.Success)
                    throw new ArgumentException($"{id}.cs 的文件名应为作者名加 Val、Verg 或 Rien。");
                author ??= name.Groups[1].Value;
                if (author != name.Groups[1].Value)
                    throw new ArgumentException("参赛区只能放同一作者的角色，作者名大小写须一致。");
                var role = Enum.Parse<Role>(name.Groups[2].Value);
                var type = typeof(Trial).Assembly.GetType("Duel.Core." + id);
                if (type == null || !type.IsPublic || !type.IsClass || type.IsAbstract ||
                    !typeof(IDuelStrategy).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) == null)
                    throw new ArgumentException($"{id}.cs 需提供公开类 Duel.Core.{id}，实现 IDuelStrategy 并有公开无参构造。");
                entries.Add(new Player(id, role, () => (IDuelStrategy)Activator.CreateInstance(type)));
            }
            return entries;
        }

        static Key ReadKey(IDuelStrategy strategy, StrategyFrame view, string name)
        {
            const Key valid = Key.Left | Key.Right | Key.Attacks | Key.Guard | Key.Dodge | Key.Special | Key.Jump | Key.Down | Key.Finale;
            var key = strategy.Next(view);
            if ((key & ~valid) != 0) throw new ArgumentException($"{name} 在第 {view.Frame + 1} 帧返回了未定义按键。");
            return key;
        }

        static int Play(Player left, Player right, bool platforms, bool edge)
        {
            var m = Match.New(left.Role, right.Role);
            m.Platforms = platforms;
            m.P1.X = edge ? Fight.Left : Fight.Width / 4;
            m.P2.X = edge ? Fight.Right : Fight.Width - m.P1.X;
            var p = left.Create();
            var q = right.Create();
            var views = new StrategyViews();
            while (!m.Over)
            {
                views.Read(m, out var a, out var b);
                var x = ReadKey(p, a, left.Name);
                var y = ReadKey(q, b, right.Name);
                Fight.Step(ref m, x, y);
            }
            return m.P1.Hp.CompareTo(m.P2.Hp);
        }

        static void Test(Player me, Player rival)
        {
            var results = new List<int>();
            foreach (bool platforms in new[] { true, false })
            foreach (bool edge in new[] { true, false })
            {
                results.Add(Play(me, rival, platforms, edge));
                results.Add(-Play(rival, me, platforms, edge));
            }
            string Pair(int i) => string.Concat(results.Skip(i).Take(2).Select(r => r > 0 ? "胜" : r < 0 ? "负" : "平"));
            string label = rival == Dragon ? rival.Name + "  " : rival.Name;
            Console.WriteLine($"{label} |   {Pair(0)}   |   {Pair(2)}   |   {Pair(4)}   |   {Pair(6)}   | " +
                $"{results.Count(r => r > 0)}胜 {results.Count(r => r < 0)}负 {results.Count(r => r == 0)}平");
        }

        static int Main()
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            try
            {
                var entries = Entries();
                bool demo = entries.Count == 0;
                if (demo) entries.Add(Dragon);
                Console.WriteLine($"双方观察对手延迟 {StrategyViews.DelayFrames} 帧。每格依次为我方在左、在右的战果。");
                Console.WriteLine($"边缘从 {Fight.Left} 和 {Fight.Right} 开始，四分位从 {Fight.Width / 4} 和 {Fight.Width - Fight.Width / 4} 开始。");
                foreach (var me in entries)
                {
                    Console.WriteLine($"\n{(demo ? "空稿示范" : "自测")}　{me.Name}");
                    Console.WriteLine("对手        | 平台边缘 | 平台四分 | 平地边缘 | 平地四分 | 总计");
                    if (!demo) Test(me, CpuVal);
                    Test(me, CpuVerg);
                    Test(me, CpuRien);
                    if (!demo)
                    {
                        Test(me, Dragon);
                        Console.WriteLine("高级陪练    | 平台边缘 | 平台四分 | 平地边缘 | 平地四分 | 总计");
                        foreach(var trainer in Advanced) Test(me,trainer);
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("自测未完成。" + ex.GetBaseException().Message);
                return 1;
            }
        }
    }
}
