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
        public bool future, barrier;
        public Path[] routes;
        public Frame[] poses, walk, run;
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
            var template=Roster.Get(style==0?Role.Val:Role.Verg);
            var valid=new HashSet<Skill>();
            void Include(Skill skill)
            {
                if(skill==0 || !valid.Add(skill))return;
                var move=MoveBook.Get(skill);
                Include(move.Light); Include(move.Heavy); Include(move.Special);
            }
            Include(template.Light); Include(template.Heavy); Include(template.Special);
            foreach(var technique in template.Routes) foreach(var skill in technique.Beats) Include(skill);
            Skill Parse(string key)
            {
                if(!Enum.TryParse(key,out Skill skill) || !valid.Contains(skill))
                    throw new ArgumentException("Unknown "+rig+" beat "+key);
                return skill;
            }

            var commands=new List<Technique>();
            foreach(var route in routes ?? Array.Empty<Path>())
            {
                if(route.id<100 || string.IsNullOrWhiteSpace(route.name))
                    throw new ArgumentException("Invalid route "+route.id);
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
                commands.ToArray(),invulnerableFrames,future,barrier);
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
        public static void Install(string json)
        {
            var pack=JsonUtility.FromJson<FighterPack>(json);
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
        Sprite ResolvePose(Fighter f,string key) =>
            costumes.TryGetValue(f.Role,out var skin) && skin.poses.TryGetValue(key,out var pose)
                ? pose : poses[f.Kit.Rig][key];
    }
}
