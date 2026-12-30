using System;
using Duel.Core;

// Exercise actual logical inputs: no Unity, wall clock or random service needed.
public static class RienChecks
{
    static void Check(bool ok,string scenario)
    {
        if(!ok) throw new InvalidOperationException("Rien: "+scenario);
    }

    static Match Close(uint seed=3)
    {
        var m=Match.New(Role.Rien,Role.Val,seed:seed);
        m.P1.X=1000;
        m.P2.X=1220;
        return m;
    }

    static void Scythe(bool aerial)
    {
        var m=Close();
        for(int i=0;i<130;i++)
        {
            Fight.Step(ref m,Key.L,0);
            Check(m.P1.Y==0 && !m.P1.Airborne,"ordinary L chain forced takeoff");
            if(m.P1.Attacking && m.P1.R.Pos==2) break;
        }
        Check(m.P1.R.Index==8 && m.P1.R.Pos==2,"deterministic sickle finish");
        Fight.Step(ref m,aerial?Key.Jump:0,0);
        int peak=0;
        while(m.P1.Attacking && m.Frame<210)
        {
            peak=Math.Max(peak,m.P1.Y);
            Check(m.P1.Y==peak,"scythe dropped during the swing");
            Fight.Step(ref m,0,0);
        }
        Check(!m.P1.Attacking && (aerial ? peak==Fight.JumpHeight : peak==0),"ground or aerial scythe");
        for(int i=0;i<65;i++) Fight.Step(ref m,0,0);
        Check(!m.P1.Airborne && m.P1.Y==0,"did not land");
    }

    static void Supplement()
    {
        var m=Close();
        m.P1.EnergyUnits=Fight.EnergyUnit*2;
        m.P1.R.Mask=511^32;
        for(int i=0;i<Rien.SupplyFrames-1;i++) Fight.Step(ref m,Key.Special,0);
        Check(!m.P1.Charged && m.P1.ResupplyTicks==29 && m.P1.EnergyCount==2,"early W");
        Fight.Step(ref m,0,0);
        Check(m.P1.ResupplyTicks==0 && m.P1.EnergyCount==2,"release W");
        for(int i=0;i<Rien.SupplyFrames;i++) Fight.Step(ref m,Key.Special,0);
        Check(m.P1.Charged && m.P1.R.W==1 && m.P1.EnergyCount==1 && m.P1.R.Mask==511,"one missing hand");
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(m.P1.Attacking && !m.P1.IsSuper && m.P1.R.Ready,"back J consumed ultimate");
    }

    static void ScytheExit(bool mirror,bool wall,bool aerial,bool legacy=false)
    {
        var m=Match.New(mirror?Role.Val:Role.Rien,mirror?Role.Rien:Role.Val,legacyScythe:legacy);
        int x=wall?Fight.Right-220:770;
        ref Fighter actor=ref (mirror?ref m.P2:ref m.P1);
        ref Fighter target=ref (mirror?ref m.P1:ref m.P2);
        actor.X=mirror?Fight.Width-x:x;
        target.X=actor.X+actor.Face*220;
        actor.Power=100;
        int dir=actor.Face,hits=0,passes=0;
        for(int i=1;i<=235;i++)
        {
            Key press=i<=62?(i%31==0?0:Key.Special):
                aerial?(i==63?Key.Jump:i>=70 && i<=111?Key.L:0):i<=103?Key.L:0;
            Key dummy=aerial && i==69?Key.Jump:0;
            bool crossed=actor.Crossed;
            var e=Fight.Step(ref m,mirror?dummy:press,mirror?press:dummy);
            if(e.Kind==Contact.Hit)hits++;
            if(actor.ScytheEnd && actor.Crossed)
            {
                if(!crossed)
                {
                    passes++;
                    Check(actor.Age==Rien.ScytheCutFrame && actor.Airborne==aerial,"scythe timing or altitude");
                }
                Check(actor.Face==dir && (actor.X-target.X)*dir>=Fight.Gap,"back-facing recovery");
                Check(Math.Min(actor.X,target.X)>=Fight.Left && Math.Max(actor.X,target.X)<=Fight.Right,"scythe exit bounds");
            }
        }
        Check(hits==3 && passes==(legacy?0:1),"scythe duplicated contact or crossing");
        Check(actor.Free && !actor.Airborne && actor.Face==(legacy?dir:-dir),"scythe recovery turn");
    }

    static void Unmask()
    {
        var m=Close();
        m.P1.Hp=1651;
        Fight.Step(ref m,0,0);
        Check(!m.P1.R.Open,"premature unmask");
        m.P1.Hp=1650;
        Fight.Step(ref m,0,Key.J);
        Check(m.P1.R.Open && m.Unmask==Rien.UnmaskFrames && m.UnmaskSide==1,"threshold");
        int left=m.Remaining, age=m.P2.Age, dir=m.P1.R.Window;
        for(int i=0;i<Rien.UnmaskFrames;i++) Fight.Step(ref m,Key.J,Key.K);
        Check(m.Remaining==left && m.P2.Age==age && m.P1.R.Window==dir &&
            m.Unmask==0 && m.UnmaskSide==0 && !m.P1.Attacking,"cut-in did not freeze both sides");
        var right=Match.New(Role.Val,Role.Rien);
        right.P2.Hp=1650;
        Fight.Step(ref right,0,0);
        Check(right.P2.R.Open && right.UnmaskSide==-1,"right seat unmask");
    }

    static void Finale(int hp,int tier)
    {
        var m=Close();
        m.P1.Hp=hp;
        m.P1.R.Mask=511;
        m.P1.R.Open=hp<=1650;
        m.P1.EnergyUnits=Fight.EnergyUnit;
        m.P1.R.Breath=10;
        Fight.Step(ref m,Key.Finale,0);
        Check(m.P1.IsSuper && m.P1.ManualStep==1 && m.P1.R.Tier==tier &&
            !m.P1.Charged && m.P1.EnergyCount==1,"ultimate paid from wrong meter or wrong tier");
        int wound=tier==0 ? 0 : 1;
        int expected=Math.Max(1,hp-wound);
        int steps=0,crossings=0;
        for(int i=0;i<1400 && m.P1.IsSuper;i++)
        {
            var f=m.P1;
            if(f.Age==0 && f.ManualStep>steps)
            {
                steps=f.ManualStep;
                Check(f.Hp==expected && !f.Airborne,"repeat wound or forced takeoff in Furioso");
                Check(f.Move.Multiplier>=4100+500*(tier+1),"missing Mang");
                Check(Fight.Damage(f,m.P2,f.Move,60,110)==Fight.Damage(f,m.P2,f.Move),
                    "combo scaling or unintended terminal boost");
            }
            var e=Fight.Step(ref m,Key.J|Key.L|Key.Guard,0);
            if(e.Kind==Contact.Hit && m.P1.ScytheEnd)
            {
                crossings++;
                Check(m.P1.Crossed && m.P1.Face==f.Face && (m.P1.X-m.P2.X)*f.Face>=Fight.Gap,
                    "Furioso final scythe failed to cross or turned early");
            }
        }
        Check(steps==9 && crossings==1 && !m.P1.IsSuper && m.P1.R.Mask==0 && m.P1.Hp==expected,"full nine beats");
    }

    static void Replay()
    {
        var m=Match.New(Role.Rien,Role.Rien,seed:452);
        m.Platforms=true;
        var again=Match.New(Role.Rien,Role.Rien);
        again.SeedRien(m.RienSeed);
        again.Platforms=true;
        var a=new Sparring(123);
        var b=new Sparring(456);
        var views=new StrategyViews();
        bool hidden=false;
        for(int i=0;i<600 && !m.Over;i++)
        {
            views.Read(m,out var left,out var right);
            var one=a.Next(left);
            var two=b.Next(right);
            Fight.Step(ref m,one,two);
            Fight.Step(ref again,one,two);
            if(m.P1.Attacking && m.P1.Age<m.P1.Move.Wind)
            {
                var self=new StrategyFrame(m,true).Self;
                var seen=new StrategyFrame(m,false).Opponent;
                Check(self.R.Index>=0 && seen.R.Index==-1 && seen.AdjustedMove==null,"preview leaked");
                hidden=true;
            }
        }
        Check(hidden && m.Equals(again),"seeded mirror replay");
    }

    static void Statuses()
    {
        var m=Close();
        var slots=new StatusView[PlatformEffects.Capacity];
        StatusView ReadStatus(Fighter f,StatusKind kind)
        {
            int n=PlatformEffects.Read(f,slots);
            for(int i=0;i<n;i++) if(slots[i].Kind==kind) return slots[i];
            return default;
        }
        Check(ReadStatus(m.P1,StatusKind.Mask).Amount==1 && ReadStatus(m.P1,StatusKind.Wound).Amount==0,"mask status");
        ref var r=ref m.P1.R;
        r.Open=true;
        r.Mask=511;
        r.Done=9;
        r.Breath=7;
        r.Decay=123;
        Check(ReadStatus(m.P1,StatusKind.Wound).Amount==1 && ReadStatus(m.P1,StatusKind.Mask).Amount==0 &&
              ReadStatus(m.P1,StatusKind.RienHeart).Amount==1 && ReadStatus(m.P1,StatusKind.Hermes).Amount==9 &&
              ReadStatus(m.P1,StatusKind.Addiction).Amount==1 && ReadStatus(m.P1,StatusKind.Release).Amount==3 &&
              ReadStatus(m.P1,StatusKind.Blessing).Amount==3 && ReadStatus(m.P1,StatusKind.Breath).Remaining==123,"open statuses");
        m.P2.R.Down=60;
        m.P2.R.Weak=2;
        m.P2.R.WeakTime=33;
        m.P2.R.Fragile=4;
        m.P2.R.FragileTime=120;
        Check(ReadStatus(m.P2,StatusKind.DefenseLevelDown).Amount==3 && ReadStatus(m.P2,StatusKind.Weak).Remaining==33 &&
              ReadStatus(m.P2,StatusKind.Fragile).Amount==4 && ReadStatus(m.P2,StatusKind.Hermes).Amount==0,"weapon debuffs");
    }

    public static string Run()
    {
        Scythe(false);
        Scythe(true);
        ScytheExit(false,false,false,true);
        foreach(bool mirror in new[]{false,true})
        {
            ScytheExit(mirror,false,false);
            ScytheExit(mirror,true,false);
            ScytheExit(mirror,false,true);
        }
        Supplement();
        Statuses();
        Unmask();
        Finale(3000,0);
        Finale(1650,1);
        Finale(601,2);
        Finale(1,2);
        Replay();
        return "ground and aerial scythe, W, statuses, 55% close-up, nine beats, all tiers, mirror replay and strategy visibility";
    }
}
