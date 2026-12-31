using System;
using System.Collections.Generic;
using System.IO;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    // Both the real-time player and the video exporter consume the same tape.
    // The index contains only headers. One reusable list holds the selected fight.
    sealed class DuelTape : IDisposable
    {
        readonly BinaryReader reader;
        readonly bool wide;
        readonly List<(long offset,int count,Match initial,StrategyPlan plan)> index
            =new List<(long,int,Match,StrategyPlan)>();
        public int Count => index.Count;

        static bool BuiltIn(Role role) => role==Role.Val || role==Role.Verg || role==Role.Rien || role==Role.Ninja;

        internal static Strategy Seat(string name,Role role)
        {
            foreach(var s in Strategies.All)
            {
                if(s.Name!=name) continue;
                if(s.FixedRole.HasValue && s.FixedRole!=role)
                    throw new InvalidDataException("Wrong fighter for "+name);
                return s;
            }
            // Legacy tapes store display names. Keep their portraits without shipping old AI code.
            switch(name)
            {
                case "Dot·瓦伦希娜": name="DotVal"; break;
                case "Dot·维吉里乌斯": name="DotVerg"; break;
                case "猫猫瓦": name="CatVal"; break;
                case "猫猫维": name="CatVerg"; break;
            }
            // A new contestant is just a label. Never load a type, script or resource
            // by a name read from disk. Only built-in competitors have portraits.
            string suffix=role.ToString();
            int length=name.Length-suffix.Length;
            if(!BuiltIn(role) || !name.EndsWith(suffix,StringComparison.Ordinal) ||
                length<1 || length>24 || !char.IsLetter(name[0]))
                throw new InvalidDataException("Invalid replay name or fighter");
            for(int i=1;i<length;i++)
                if(!char.IsLetterOrDigit(name[i]) && name[i]!='_')
                    throw new InvalidDataException("Invalid replay name");
            var author=name.Substring(0,length);
            string portrait=author=="BossDot"?"Dot":author=="CatTrainer"?"Cat":author=="FishTrainer"?"Fish":
                author=="Dot" || author=="Cat" || author=="Fish" ? author : null;
            return new Strategy(name,role,()=>throw new InvalidOperationException("Replay-only seat"),portrait);
        }

        public DuelTape(string directory,bool cup)
        {
            string lineup=Path.Combine(directory,"lineups.tsv");
            using var names=File.Exists(lineup)?File.OpenText(lineup):null;
            // A second tournament can atomically replace the published files while
            // this spectator finishes reading the original recording.
            reader=new BinaryReader(File.Open(Path.Combine(directory,"inputs.bin"),
                FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete));
            try
            {
                wide=DuelInput.ReadWideHeader(reader,out bool legacyRules,out bool legacyBlood,out bool legacyScythe,
                    out bool legacyWeapons,out bool legacyFurioso,out bool legacyWound,out bool legacyFinales,out bool seeded,
                    out bool legacyRabbit,out bool legacyScythePose,out bool legacyMobility,out bool legacyBladeFlow,
                    out bool legacySever,out bool legacyGroundSpin,out bool legacyPushbox,out bool legacyBladeReach,
                    out bool legacyGuardRegen,out bool legacyFacing,out bool legacyDimension,out bool legacySheath);
                if(cup && (!wide || names==null))
                    throw new InvalidDataException("Cup requires a DUL2 through DULM tape and lineups.tsv");
                var file=reader.BaseStream;
                while(file.Position<file.Length)
                {
                    var a=(Role)reader.ReadByte();
                    var b=(Role)reader.ReadByte();
                    int x=reader.ReadUInt16(),y=reader.ReadUInt16();
                    int p=reader.ReadByte(),q=reader.ReadByte(),count=reader.ReadUInt16();
                    byte arena=wide?reader.ReadByte():(byte)0;
                    uint seed=seeded?reader.ReadUInt32():0;
                    long end=file.Position+count*(wide?4:2);
                    if(count==0 || end>file.Length || arena>(legacyMobility?1:3) || p>100 || q>100)
                        throw new InvalidDataException("Invalid tape header at round "+(Count+1));
                    if(cup && (x<Fight.Left || y>Fight.Right || y-x<Fight.Gap || p!=0 || q!=0 ||
                        !BuiltIn(a) || !BuiltIn(b)))
                        throw new InvalidDataException("Invalid cup start at round "+(Count+1));
                    StrategyPlan plan=null;
                    if(names!=null)
                    {
                        var pair=names.ReadLine()?.Split('\t');
                        if(pair==null || pair.Length!=2)
                            throw new InvalidDataException("Expected two names at round "+(Count+1));
                        plan=new StrategyPlan(Seat(pair[0],a),a,Seat(pair[1],b),b);
                    }
                    var m=Match.New(a,b,seed:seed,legacyRules:legacyRules,legacyBlood:legacyBlood,legacyScythe:legacyScythe,
                        legacyWeapons:legacyWeapons,legacyFurioso:legacyFurioso,legacyWound:legacyWound,legacyFinales:legacyFinales,
                        legacyRabbit:legacyRabbit,legacyScythePose:legacyScythePose,legacyMobility:legacyMobility,
                        legacyBladeFlow:legacyBladeFlow,legacySever:legacySever,legacyGroundSpin:legacyGroundSpin,
                        legacyPushbox:legacyPushbox,legacyBladeReach:legacyBladeReach,
                        legacyGuardRegen:legacyGuardRegen,legacyFacing:legacyFacing,legacyDimension:legacyDimension,
                        legacySheath:legacySheath);
                    m.P1.X=x; m.P2.X=y;
                    m.P1.Power=p; m.P2.Power=q;
                    m.Arena=arena;
                    index.Add((file.Position,count,m,plan));
                    file.Position=end;
                }
                if(Count==0 || names?.ReadLine()!=null)
                    throw new InvalidDataException("Empty tape or extra lineups");
            }
            catch { Dispose(); throw; }
        }

        public void Dispose() => reader.Dispose();

        public Match Read(int number,List<DuelInput> keys,out StrategyPlan plan)
        {
            if(number<1 || number>Count) throw new InvalidDataException("No round "+number);
            var entry=index[number-1];
            reader.BaseStream.Position=entry.offset;
            plan=entry.plan;
            keys.Clear();
            const Key valid=Key.Left|Key.Right|Key.Attacks|Key.Guard|Key.Dodge|Key.Special|Key.Jump|Key.Down|Key.Finale|Key.ManualMove;
            for(int i=0;i<entry.count;i++)
            {
                var pair=DuelInput.Read(reader,wide);
                if(((pair.One|pair.Two)&~valid)!=0)
                    throw new InvalidDataException("Unknown key at round "+number);
                keys.Add(pair);
            }
            return entry.initial;
        }

        // A cup always contains full rounds and exactly 1.5 seconds for each
        // result. Ordinary showcase clips can still start charged or end mid-fight.
        public static Match Verify(Match m,List<DuelInput> keys,int number)
        {
            int tail=keys.Count-Fight.Rate*3/2;
            for(int i=0;i<keys.Count;i++)
            {
                var pair=keys[i];
                if(i<tail && !m.Over) Fight.Step(ref m,pair.One,pair.Two);
                else if(i<tail || !m.Over || (pair.One|pair.Two)!=Key.None)
                    throw new InvalidDataException("Wrong finish or padding at round "+number);
            }
            return m;
        }
    }

    public sealed partial class DuelRunner
    {
        DuelTape cup;

        void CupError(Exception e)
        {
            enabled=false;
            Debug.LogError("[Cup] "+e.Message);
            Application.Quit(64);
        }

        // No stage, audio, strategy instances or rendered frames are needed.
        bool CheckCup(string[] args)
        {
            int check=Array.IndexOf(args,"-duelWatchCheck");
            if(check<0) return false;
            enabled=false;
            try
            {
                using var book=new DuelTape(args[check+1],true);
                for(int n=1;n<=book.Count;n++)
                {
                    var start=book.Read(n,tape,out _);
                    var end=DuelTape.Verify(start,tape,n);
                    Debug.Log($"[Cup] {n} P1={end.P1.Hp} P2={end.P2.Hp} frames={end.Frame}");
                }
                Debug.Log("[Cup] verified "+book.Count);
                Application.Quit();
            }
            catch(Exception e) { CupError(e); }
            return true;
        }

        bool BeginCup(string[] args)
        {
            int watch=Array.IndexOf(args,"-duelWatch");
            if(watch<0) return false;
            try
            {
                cup=new DuelTape(args[watch+1],true);
                hud.CupCount=cup.Count;
                int from=Array.IndexOf(args,"-duelRound");
                PlayCupRound(from<0?1:int.Parse(args[from+1]));
            }
            catch(Exception e) { CupError(e); }
            return true;
        }

        void PlayCupRound(int number)
        {
            try
            {
                var start=cup.Read(number,tape,out var plan);
                DuelTape.Verify(start,tape,number);
                strategies.SetLineup(plan);
                hud.CupRound=number;
                clock=0;
                Begin(true,start);
                Debug.Log($"[Cup] watching {number}/{cup.Count} {plan.Left.Name} vs {plan.Right.Name}");
            }
            catch(Exception e) { CupError(e); }
        }

        void CupControls()
        {
            if(WasPressed(KeyCode.Escape))
            {
                cup.Dispose();
                cup=null;
                hud.CupRound=hud.CupCount=0;
                strategies.Leave();
                Begin(false);
                OpenPicker(true);
                SuppressMenuKeys();
            }
            else if(WasPressed(KeyCode.LeftArrow) && hud.CupRound>1) PlayCupRound(hud.CupRound-1);
            else if(WasPressed(KeyCode.RightArrow) && hud.CupRound<cup.Count) PlayCupRound(hud.CupRound+1);
            else if(WasPressed(KeyCode.R)) PlayCupRound(hud.CupRound);
            else if(WasPressed(KeyCode.Space)) pause=!pause;
        }
    }
}
