using System;
using System.Collections.Generic;

namespace Duel.Core
{
    // IDs are stable replay/content keys. Combat never indexes sprites by role.
    public sealed class Technique
    {
        public readonly Route Id;
        public readonly string Name;
        public readonly Key Button, Chord;
        public readonly int Direction, Cost, Gain, Marks, Intro;
        public readonly Skill[] Beats;
        public readonly string Portrait;
        public bool Super => Marks > 0;
        public bool Dodge => Chord == 0 && Direction == 0;
        public Technique(Route id, string name, Key button, Skill[] beats, int direction = 0,
            Key chord = 0, int cost = 10, int gain = 0, int marks = 0, int intro = 0, string portrait = "")
        {
            Id=id; Name=name; Button=button; Chord=chord; Direction=direction;
            Cost=cost; Gain=gain; Marks=marks; Intro=intro; Portrait=portrait;
            Beats=(Skill[])beats.Clone();
            if (id==0 || Beats.Length<2 || Beats.Length>8 || cost<0 || cost>100 ||
                (button!=Key.J && button!=Key.K && button!=Key.L) || Math.Abs(direction)>1 ||
                (chord!=0 && (direction!=0 || (chord!=(Key.J|Key.K) && chord!=(Key.K|Key.L) && chord!=(Key.J|Key.L)))) ||
                marks<0 || marks>6 || (Super && (intro<=0 || direction==0 || portrait.Length==0)))
                throw new ArgumentException("Invalid technique "+name);
            for(int i=0;i<Beats.Length;i++)
                if(MoveBook.Get(Beats[i]).Ender != (i==Beats.Length-1))
                    throw new ArgumentException("Bad ender "+name);
        }
    }

    public sealed class FighterKit
    {
        public readonly Role Id;
        public readonly string Name, Hint, VoiceBank;
        public readonly int Rig, IFrames;
        public readonly bool Future, Barrier;
        public readonly Skill Light, Heavy, Special;
        public readonly Technique Ultimate, Evasion;
        public readonly Technique[] Routes;
        readonly Skill markFrom, markEnd;
        public FighterKit(Role id, string name, int rig, string voices, string hint,
            Skill light, Skill heavy, Skill special, Technique[] routes, int frames=10,
            bool future=false, bool barrier=false, Skill markFrom=0, Skill markEnd=0)
        {
            Id=id; Name=name; Rig=rig; VoiceBank=voices; Hint=hint;
            Light=light; Heavy=heavy; Special=special; Routes=(Technique[])routes.Clone();
            IFrames=frames; Future=future; Barrier=barrier;
            this.markFrom=markFrom; this.markEnd=markEnd;
            var commands=new HashSet<string>();
            foreach(var t in Routes)
            {
                if(t.Super) { if(Ultimate!=null) throw new ArgumentException(name); Ultimate=t; }
                if(t.Dodge) { if(Evasion!=null) throw new ArgumentException(name); Evasion=t; }
                if(!commands.Add(t.Chord!=0?"c"+(int)t.Beats[0]:t.Direction+"/"+t.Button))
                    throw new ArgumentException("Duplicate command "+name);
            }
        }
        public Skill First(Key k) => (k&Key.L)!=0 ? Special : (k&Key.K)!=0 ? Heavy : (k&Key.J)!=0 ? Light : 0;
        public Technique Branch(Skill first)
        {
            foreach(var t in Routes) if(t.Chord!=0 && t.Beats[0]==first) return t;
            return null;
        }
        public Route Select(int dir, Key key)
        {
            if(dir!=0 && key!=0)
                foreach(var t in Routes) if(t.Direction==dir && t.Button==key) return t.Id;
            return Route.None;
        }
        public int Reward(Fighter f) => f.FullRoute ? Roster.RouteOf(f.Manual).Gain :
            markFrom!=0 && f.Prior==markFrom && f.Skill==markEnd ? 1 : 0;
    }

    public static class Roster
    {
        static readonly Dictionary<Role,FighterKit> kits=new Dictionary<Role,FighterKit>();
        static readonly Dictionary<Route,Technique> routes=new Dictionary<Route,Technique>();
        static readonly List<Role> order=new List<Role>();
        public static FighterKit Get(Role id) => kits[id];
        public static Technique RouteOf(Route id) => id==0 ? null : routes[id];
        public static Role Next(Role id) => order[(order.IndexOf(id)+1)%order.Count];
        public static void Register(FighterKit kit)
        {
            if(kits.ContainsKey(kit.Id)) throw new ArgumentException("Duplicate fighter "+kit.Name);
            var local=new HashSet<Route>();
            foreach(var t in kit.Routes)
                if(!local.Add(t.Id) || (routes.TryGetValue(t.Id,out var prior) && prior!=t))
                    throw new ArgumentException("Duplicate technique "+t.Id);
            foreach(var t in kit.Routes) routes[t.Id]=t;
            kits.Add(kit.Id,kit); order.Add(kit.Id);
        }

        static Roster()
        {
            Register(new FighterKit(Role.Val,"瓦伦希娜",0,"val",
                "L → L → L  解鹿     ·     L → K+L → L → L  解象     ·     K → J+K → K  子弹贯穿     ·     碎影后 J → J  解兔",
                Skill.Cut,Skill.Point,Skill.Sweep,new[] {
                    new Technique(Route.Elephant,"解象",Key.L,new[]{Skill.Sweep,Skill.Thrust,Skill.Volley,Skill.Elephant},chord:Key.K|Key.L,gain:2),
                    new Technique(Route.Bullet,"子弹贯穿",Key.K,new[]{Skill.Point,Skill.Twin,Skill.Bullet},chord:Key.J|Key.K,gain:2),
                    new Technique(Route.Rabbit,"解兔",Key.J,new[]{Skill.Hare,Skill.Rabbit},cost:5,gain:1),
                    new Technique(Route.Execution,"处置",Key.J,new[]{Skill.Sentence,Skill.Turn,Skill.Pursuit,Skill.Impale,Skill.Execute},
                        direction:-1,cost:20,marks:3,intro:42,portrait:"finish_back2")
                },13,true,false,Skill.Return,Skill.Sever));
            Register(new FighterKit(Role.Verg,"维吉里乌斯",1,"verg",
                "后 + J  我将开拓道路     ·     后 + K  烧灼穿刺     ·     前 + L  追随流向     ·     J → K+L → L → L  闭嘴",
                Skill.Scorch,Skill.Burn,Skill.Flow,new[] {
                    new Technique(Route.Silence,"闭嘴",Key.L,new[]{Skill.Scorch,Skill.Reprise,Skill.Crush,Skill.Silence},chord:Key.K|Key.L),
                    new Technique(Route.Road,"我将开拓道路",Key.J,new[]{Skill.Road,Skill.Backcut,Skill.Barrage},-1,cost:5),
                    new Technique(Route.Burn,"烧灼穿刺",Key.K,new[]{Skill.Sear,Skill.Slice,Skill.Brand},-1),
                    new Technique(Route.Flow,"追随流向",Key.L,new[]{Skill.Rush,Skill.Heel,Skill.Plunge},1,cost:15)
                },barrier:true));
        }
    }
}
