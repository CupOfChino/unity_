using System;
using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    // A content pack composes existing action templates. Only the loader knows
    // about Unity assets. Fighter and Match snapshots retain stable IDs only.
    [Serializable]
    public sealed class FighterPack
    {
        public int id, invulnerableFrames;
        public string name, rig, voices, hint, light, heavy, special;
        public bool future, barrier, bloodShield, bloodTears;
        public string weapon;
        public Card stats;
        public ActionSpec[] skills;
        public Path[] routes;
        public Frame[] poses, walk, run;
        [Serializable] public sealed class Card
        {
            public int maxHp, attackLevel, defenseLevel, speed;
            public int attackPower=FighterStats.DefaultAttackPower;
        }
        [Serializable] public sealed class ActionSpec
        {
            public string skill, light, heavy, special;
            public double multiplier;
        }
        [Serializable] public sealed class Frame
        {
            public string key, image;
            public int x, y;
        }
        [Serializable] public sealed class Path
        {
            public int id, direction, cost, intro;
            public bool super;
            // Read the v9 pack format without retaining per-character gauges.
            public int marks;
            public string name, button, chord, portrait;
            public string[] beats;
        }

        static readonly List<FighterPack> installed=new List<FighterPack>();
        public static IEnumerable<FighterPack> Installed => installed;
        static bool loaded;
        static Key Button(string key)
        {
            switch(key)
            {
                case "J": return Key.J;
                case "K": return Key.K;
                case "L": return Key.L;
                default: throw new ArgumentException("Invalid key "+key);
            }
        }
        public FighterKit Compile()
        {
            if(id<100 || string.IsNullOrWhiteSpace(name) || invulnerableFrames<1 || invulnerableFrames>19)
                throw new ArgumentException("Invalid fighter "+id);
            int style=rig=="A"?0:rig=="B"?1:throw new ArgumentException("Unknown rig "+rig);
            Skill Parse(string key)
            {
                if(!Enum.TryParse(key,out Skill skill) || skill==Skill.None || skill.ToString()!=key)
                    throw new ArgumentException("Unknown "+rig+" beat "+key);
                return skill;
            }
            Skill? Link(string key)
            {
                if(string.IsNullOrEmpty(key)) return null;
                return key=="None" ? Skill.None : Parse(key);
            }

            // Convert content once. No floating point arithmetic enters the fight loop.
            var values=stats==null?null:new FighterStats(stats.maxHp,stats.attackLevel,stats.defenseLevel,
                stats.speed,stats.attackPower);
            var equipment=string.IsNullOrEmpty(weapon) || weapon=="None" ? Weapon.None :
                weapon=="Palermo" ? Weapon.Palermo : weapon=="Gladius" ? Weapon.Gladius :
                throw new ArgumentException("Unknown weapon "+weapon);
            var overrides=new List<SkillOverride>();
            foreach(var spec in skills ?? Array.Empty<ActionSpec>())
            {
                if(spec==null || !(spec.multiplier>=1d/Move.MultiplierScale && spec.multiplier<=100))
                    throw new ArgumentException("Invalid multiplier for "+name+" / "+spec?.skill);
                int factor=(int)Math.Round(spec.multiplier*Move.MultiplierScale,MidpointRounding.AwayFromZero);
                overrides.Add(new SkillOverride(Parse(spec.skill),factor,Link(spec.light),Link(spec.heavy),Link(spec.special)));
            }

            var commands=new List<Technique>();
            foreach(var route in routes ?? Array.Empty<Path>())
            {
                if(route==null || route.id<100 || string.IsNullOrWhiteSpace(route.name) || route.beats==null)
                    throw new ArgumentException("Invalid route "+name+" / "+route?.id);
                Key chord=0;
                if(!string.IsNullOrEmpty(route.chord))
                {
                    var keys=route.chord.Split('+');
                    if(keys.Length!=2)throw new ArgumentException(route.chord);
                    chord=Button(keys[0])|Button(keys[1]);
                }
                var steps=Array.ConvertAll(route.beats,Parse);
                commands.Add(new Technique((Route)route.id,route.name,Button(route.button),steps,
                    route.direction,chord,route.cost,
                    route.super || route.marks>0,route.intro,route.portrait??""));
            }
            return new FighterKit((Role)id,name,style,voices,hint,Parse(light),Parse(heavy),Parse(special),
                commands.ToArray(),invulnerableFrames,future,barrier,values,overrides.ToArray(),equipment,bloodShield,bloodTears);
        }

        public static void LoadAll()
        {
            if(loaded)return;
            var packs=Resources.LoadAll<TextAsset>("Duel/Fighters");
            Array.Sort(packs,(a,b)=>StringComparer.Ordinal.Compare(a.name,b.name));
            foreach(var asset in packs)
            {
                Install(asset.text);
            }
            loaded=true;
        }
        public static FighterPack Parse(string json)
        {
            // Unity creates an empty inline Card even if a legacy file omitted the field.
            // Match the field token only, so explicit zero HP still fails validation.
            var pack=JsonUtility.FromJson<FighterPack>(json);
            if(pack==null) throw new ArgumentException("Empty fighter pack");
            if(!System.Text.RegularExpressions.Regex.IsMatch(json, @"""stats""\s*:")) pack.stats=null;
            else if(pack.stats!=null && !System.Text.RegularExpressions.Regex.IsMatch(json, @"""attackPower""\s*:"))
                pack.stats.attackPower=FighterStats.DefaultAttackPower;
            return pack;
        }
        public static void Install(string json)
        {
            var pack=Parse(json);
            Roster.Register(pack.Compile());
            installed.Add(pack);
        }
    }

    public sealed partial class Stage
    {
        sealed class Costume
        {
            public readonly Dictionary<string,Sprite> poses=new Dictionary<string,Sprite>();
            public Sprite[] walk,run;
        }
        readonly Dictionary<Role,Costume> costumes=new Dictionary<Role,Costume>();
        static Sprite FrameOf(FighterPack.Frame f) => Load(f.image,f.x,f.y);
        static Sprite[] Cycle(FighterPack.Frame[] frames) =>
            frames==null || frames.Length==0?null:Array.ConvertAll(frames,FrameOf);
        void SetupCostumes()
        {
            foreach(var pack in FighterPack.Installed)
            {
                var kit=Roster.Get((Role)pack.id);
                var skin=new Costume {walk=Cycle(pack.walk),run=Cycle(pack.run)};
                foreach(var frame in pack.poses ?? Array.Empty<FighterPack.Frame>())
                    skin.poses.Add(frame.key,FrameOf(frame));
                if(kit.Ultimate!=null && !skin.poses.ContainsKey(kit.Ultimate.Portrait) &&
                    !poses[kit.Rig].ContainsKey(kit.Ultimate.Portrait))
                    throw new ArgumentException("Unknown cut-in pose "+kit.Name);
                costumes.Add(kit.Id,skin);
            }
        }
        // Sample a neutral fighter once per seat. Rig, costume and facing must match DrawActor.
        readonly Dictionary<(Role,int),PoseSample> selectionIdle=new Dictionary<(Role,int),PoseSample>();
        internal Sprite SelectionPose(Role role,int seat,out bool flip)
        {
            if(!selectionIdle.TryGetValue((role,seat),out var pose))
            {
                var fighter=Fighter.New(role,Fight.Width/2,seat==0?1:-1);
                pose=Appearance(seat,fighter,false,false);
                selectionIdle.Add((role,seat),pose);
            }
            flip=pose.flip;
            return pose.sprite;
        }

        Sprite ResolvePose(Fighter f,string key) =>
            costumes.TryGetValue(f.Role,out var skin) && skin.poses.TryGetValue(key,out var pose)
                ? pose : poses[f.Kit.Rig][key];
    }
}
