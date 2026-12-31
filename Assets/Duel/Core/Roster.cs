using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Duel.Core
{
    // IDs are stable replay/content keys. Combat never indexes sprites by role.
    public sealed class Technique
    {
        public readonly Route Id;
        public readonly string Name;
        public readonly Key Button, Chord;
        public readonly int Direction, Cost, Intro, OpeningArmorFrames, LevelFourFinishers;
        public readonly ReadOnlyCollection<Skill> Beats;
        public readonly string Portrait;
        public readonly bool Super, Starter, Shift;
        public bool Dodge => !Super && !Starter && Chord == 0 && Direction == 0;
        public Technique(Route id, string name, Key button, Skill[] beats, int direction = 0,
            Key chord = 0, int cost = 10, bool super = false, int intro = 0, string portrait = "", bool starter = false, bool shift = false,
            int openingArmorFrames = 0, int levelFourFinishers = 0)
        {
            Id=id; Name=name; Button=button; Chord=chord; Direction=direction;
            Cost=cost; Super=super; OpeningArmorFrames=openingArmorFrames;
            LevelFourFinishers=levelFourFinishers;
            Intro=intro; Portrait=portrait; Starter=starter; Shift=shift;
            Beats=Array.AsReadOnly((Skill[])beats.Clone());
            bool furioso=id==Route.Furioso && super && button==Key.Finale && direction==0 && !shift && chord==0;
            if (id==0 || (furioso ? Beats.Count!=9 : Beats.Count>8) || (Shift ? !Super || Beats.Count!=1 : Beats.Count<2) ||
                (Starter && (direction!=0 || chord!=0 || Super)) || cost<0 || cost>100 ||
                (!furioso && button!=Key.J && button!=Key.K && button!=Key.L) || direction< -1 || direction>1 ||
                (chord!=0 && (direction!=0 || (chord!=button && chord!=(Key.J|Key.K) && chord!=(Key.K|Key.L) && chord!=(Key.J|Key.L)))) ||
                openingArmorFrames<0 || (openingArmorFrames>0 && (!Super || Shift)) ||
                levelFourFinishers<0 || levelFourFinishers>=Beats.Count || (levelFourFinishers>0 && (!Super || Shift)) ||
                (Super && (intro<=0 || (!furioso && direction==0) || portrait.Length==0)))
                throw new ArgumentException("Invalid technique "+name);
        }
    }

    public enum Weapon { None, Palermo, Gladius }

    public sealed class FighterKit
    {
        public readonly Role Id;
        public readonly string Name, Hint, VoiceBank;
        public readonly int Rig, IFrames;
        public readonly bool Future, Barrier, BloodShield, BloodTears, BloodBloom;
        public int ShiftEnergy => BloodBloom ? Fight.EnergyCapacity/2 : 0;
        public int EnergyGainMultiplier => BloodBloom ? 2 : 1;
        public readonly Weapon Weapon;
        public readonly Skill Light, Heavy, Special;
        public readonly Technique Ultimate, Evasion;
        // Forms share a roster slot and retain the same per-match resource snapshot.
        public readonly FighterKit NextForm;
        public readonly ReadOnlyCollection<Technique> Routes;
        public readonly FighterStats Stats;
        readonly Move[] moves;
        public FighterKit(Role id, string name, int rig, string voices, string hint,
            Skill light, Skill heavy, Skill special, Technique[] routes, int frames=10,
            bool future=false, bool barrier=false, FighterStats stats=null, SkillOverride[] skills=null,
            Weapon weapon=Weapon.None, bool bloodShield=false, bool bloodTears=false, FighterKit nextForm=null,
            bool bloodBloom=false)
        {
            Id=id; Name=name; Rig=rig; VoiceBank=voices; Hint=hint;
            Light=light; Heavy=heavy; Special=special; Routes=Array.AsReadOnly((Technique[])routes.Clone());
            if(bloodBloom && (id!=Role.Verg || rig!=1 || nextForm!=null))
                throw new ArgumentException("Blood baptism belongs to Vergilius's second form");
            BloodBloom=bloodBloom;
            NextForm=nextForm;
            if(nextForm!=null && (nextForm.Id!=id || nextForm.Rig!=rig || nextForm.NextForm!=null))
                throw new ArgumentException("Invalid form for "+name);
            IFrames=frames; Future=future; Barrier=barrier;
            if((weapon==Weapon.Palermo && rig!=0) || (weapon==Weapon.Gladius && rig!=1) || (barrier && bloodShield))
                throw new ArgumentException("Incompatible equipment "+name);
            Weapon=weapon; BloodShield=bloodShield; BloodTears=bloodTears;
            Stats=stats ?? (rig==0 ? FighterStats.Valencina : FighterStats.Vergilius);

            // Resolve once when the card is loaded. Shared Move instances are immutable.
            moves=new Move[MoveBook.Count];
            foreach(var change in skills ?? Array.Empty<SkillOverride>())
            {
                CheckRig(change.Skill);
                if(moves[(int)change.Skill]!=null) throw new ArgumentException("Duplicate skill "+change.Skill);
                moves[(int)change.Skill]=change.Move;
            }
            for(int i=1;i<moves.Length;i++) moves[i]=moves[i] ?? MoveBook.Get((Skill)i);
            var visiting=new HashSet<Skill>();
            var visited=new HashSet<Skill>();
            void Visit(Skill skill)
            {
                if(skill==Skill.None || visited.Contains(skill)) return;
                CheckRig(skill);
                if(!visiting.Add(skill)) throw new ArgumentException("Cyclic combo "+name+" / "+skill);
                var move=GetMove(skill);
                Visit(move.Light); Visit(move.Heavy); Visit(move.Special);
                visiting.Remove(skill);
                visited.Add(skill);
            }
            CheckRig(light); CheckRig(heavy); CheckRig(special);
            Visit(light); Visit(heavy); Visit(special);
            var commands=new HashSet<string>();
            foreach(var t in Routes)
            {
                if(t.Chord!=0 && !visited.Contains(t.Beats[0]))
                    throw new ArgumentException("Unreachable branch "+t.Name);
                for(int i=0;i<t.Beats.Count;i++)
                {
                    CheckRig(t.Beats[i]);
                    if(GetMove(t.Beats[i]).Ender != (i==t.Beats.Count-1))
                        throw new ArgumentException("Bad ender "+t.Name);
                }
                if(t.Super) { if(Ultimate!=null) throw new ArgumentException(name); Ultimate=t; }
                if(t.Dodge) { if(Evasion!=null) throw new ArgumentException(name); Evasion=t; }
                if(!commands.Add(t.Chord!=0?"c"+(int)t.Beats[0]:(t.Shift?"shift":t.Direction+"/"+t.Button)))
                    throw new ArgumentException("Duplicate command "+name);
            }
            if((Ultimate?.Shift ?? false)!=(NextForm!=null)) throw new ArgumentException("Missing form or change command "+name);
            // Also reject a bad edge or cycle in an equipped but currently unused skill.
            if(skills!=null) foreach(var change in skills) Visit(change.Skill);
        }

        void CheckRig(Skill skill)
        {
            bool valid=Id==Role.Ninja ? skill>=Skill.NJab && skill<=Skill.NCleave :
                Rig==0 ? skill>=Skill.Cut && skill<=Skill.Sever || skill>=Skill.Tusk && skill<=Skill.Execute :
                Rig==1 && (skill>=Skill.Scorch && skill<=Skill.Gouge || skill>=Skill.Road && skill<=Skill.Crush || (Id==Role.Verg && skill>=Skill.Baptism && skill<=Skill.FuneralEnd));
            if(!valid) throw new ArgumentException("Incompatible skill "+Name+" / "+skill);
        }

        public Move GetMove(Skill skill) => moves[(int)skill];
        public Skill First(Key k) => (k&Key.L)!=0 ? Special : (k&Key.K)!=0 ? Heavy : (k&Key.J)!=0 ? Light : 0;
        public Technique Branch(Skill first)
        {
            for(int i=0;i<Routes.Count;i++)
            {
                var t=Routes[i];
                if(t.Chord!=0 && t.Beats[0]==first) return t;
            }
            return null;
        }
        public Route Command(int dir, Key key, bool charged)
        {
            if(charged && Ultimate!=null && (dir==Ultimate.Direction || Ultimate.Id==Route.Furioso) && key==Ultimate.Button) return Ultimate.Id;
            Route route=Select(dir,key);
            if(route!=0 && !Roster.RouteOf(route).Super) return route;
            foreach(var t in Routes)
                if(t.Starter && t.Button==key) return t.Id;
            return Route.None;
        }
        public Route Select(int dir, Key key)
        {
            if(dir!=0 && key!=0)
                for(int i=0;i<Routes.Count;i++)
                    if(!Routes[i].Shift && Routes[i].Direction==dir && Routes[i].Button==key) return Routes[i].Id;
            return Route.None;
        }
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
            foreach(var t in Commands(kit))
                if(!local.Add(t.Id) || (routes.TryGetValue(t.Id,out var prior) && prior!=t))
                    throw new ArgumentException("Duplicate technique "+t.Id);
            foreach(var t in Commands(kit)) routes[t.Id]=t;
            kits.Add(kit.Id,kit); order.Add(kit.Id);
        }

        static IEnumerable<Technique> Commands(FighterKit baseForm)
        {
            for(var kit=baseForm;kit!=null;kit=kit.NextForm)
                foreach(var route in kit.Routes) yield return route;
        }

        // Scale only this card, once at registration. Shared B moves stay available to other packs.
        static SkillOverride[] VergiliusMoves()
        {
            var skills = new[] {
                Skill.Scorch, Skill.Reverse, Skill.Burn, Skill.Flow, Skill.Silence, Skill.Dive, Skill.Gouge,
                Skill.Road, Skill.Backcut, Skill.Barrage, Skill.Sear, Skill.Slice, Skill.Brand,
                Skill.Rush, Skill.Heel, Skill.Plunge, Skill.Rebuke, Skill.Reprise, Skill.Crush
            };
            return Array.ConvertAll(skills, skill =>
                new SkillOverride(skill, (MoveBook.Get(skill).Multiplier * 105 + 50) / 100));
        }

        static Roster()
        {
            Register(new FighterKit(Role.Val,"瓦伦希娜",0,"val",
                "L → L → L  解鹿     ·     L → K+L → L → L  解象     ·     K → J+K → K  子弹贯穿     ·     闪避成功后 J → J  解兔",
                Skill.Cut,Skill.Point,Skill.Sweep,new[] {
                    new Technique(Route.Elephant,"解象",Key.L,new[]{Skill.Sweep,Skill.Thrust,Skill.Volley,Skill.Elephant},chord:Key.K|Key.L),
                    new Technique(Route.Bullet,"子弹贯穿",Key.K,new[]{Skill.Point,Skill.Twin,Skill.Bullet},chord:Key.J|Key.K),
                    new Technique(Route.Rabbit,"解兔",Key.J,new[]{Skill.Hare,Skill.Rabbit},cost:5),
                    new Technique(Route.Execution,"处置",Key.J,new[]{Skill.Sentence,Skill.Turn,Skill.Pursuit,Skill.Impale,Skill.Execute},
                        direction:-1,cost:20,super:true,intro:42,portrait:"finish_back2",openingArmorFrames:12,levelFourFinishers:1)
                },13,true,false,stats:FighterStats.Valencina,weapon:Weapon.Palermo));
            var blood = new FighterKit(Role.Verg,"维吉里乌斯 · 血之洗礼",1,"ego",
                "J J J  内出血    ·    J K K  溺死于血中    ·    K  重斩    ·    L L L  望血斩（第 2 段可蓄力）",
                Skill.BloodThrust, Skill.BloodHeavy, Skill.BloodDash,new[] {
                    new Technique(Route.InternalBleed,"内出血",Key.J,
                        new[]{Skill.BloodThrust,Skill.BloodReturn,Skill.BloodMoon},cost:5,starter:true),
                    new Technique(Route.Drown,"溺死于血中",Key.K,
                        new[]{Skill.BloodThrust,Skill.BloodNeedles,Skill.BloodLift},chord:Key.K),
                    new Technique(Route.BloodSlash,"望血斩",Key.L,
                        new[]{Skill.BloodDash,Skill.BloodBurst,Skill.BloodCleave},cost:15,starter:true),
                    new Technique(Route.Funeral,"为死去的血魔举办的葬礼",Key.J,
                        new[]{Skill.FuneralOne,Skill.FuneralTwo,Skill.FuneralThree,Skill.FuneralRain,Skill.FuneralEnd},
                        direction:-1,cost:20,super:true,intro:48,portrait:"guard",levelFourFinishers:2)
                },stats:FighterStats.VergiliusBloom,weapon:Weapon.Gladius,bloodShield:true,bloodTears:true,bloodBloom:true);
            Register(new FighterKit(Role.Verg,"维吉里乌斯",1,"verg",
                "后 + J  我将开拓道路     ·     后 + K  烧灼穿刺     ·     前 + L  追随流向     ·     J → K+L → L → L  闭嘴",
                Skill.Scorch,Skill.Burn,Skill.Flow,new[] {
                    new Technique(Route.Silence,"闭嘴",Key.L,new[]{Skill.Scorch,Skill.Reprise,Skill.Crush,Skill.Silence},chord:Key.K|Key.L),
                    new Technique(Route.Road,"我将开拓道路",Key.J,new[]{Skill.Road,Skill.Backcut,Skill.Barrage},-1,cost:5),
                    new Technique(Route.Burn,"烧灼穿刺",Key.K,new[]{Skill.Sear,Skill.Slice,Skill.Brand},-1),
                    new Technique(Route.Flow,"追随流向",Key.L,new[]{Skill.Rush,Skill.Heel,Skill.Plunge},1,cost:15),
                    new Technique(Route.Baptism,"血之洗礼",Key.J,new[]{Skill.Baptism},direction:-1,cost:0,
                        super:true,intro:222,portrait:"guard",shift:true)
                },stats:FighterStats.Vergilius,skills:VergiliusMoves(),weapon:Weapon.Gladius,bloodShield:true,bloodTears:true,nextForm:blood));
            Register(Rien.Card());
            Register(new FighterKit(Role.Ninja,"刀忍",0,"",
                "轻点 K 鞘突 · 长按 K 同升 · 空中双刀接 L · 收刀按住 J 出次元斩，松开再按住续斩 · W 留影 · F 十亿响刀落",
                Skill.NJab,Skill.NPoke,Skill.NPass,Array.Empty<Technique>(),stats:new FighterStats(3000,80,81,3)));
        }
    }
}
