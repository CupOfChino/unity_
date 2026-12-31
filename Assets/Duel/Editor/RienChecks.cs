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
        Check(m.P1.Move.Wind==16 && m.P1.Length==66,"ordinary scythe keeps its 50-frame recovery");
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
                aerial?(i==63?Key.Jump:i>=70 && i<=114?Key.L:0):i<=(legacy?103:106)?Key.L:0;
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

    static void WoundReduction()
    {
        // Use a neutral 1x strike at full HP to isolate Wound from Heart and weapon bonuses.
        var move=new Move("Test",8,3,20,280,0,Move.MultiplierScale,2,120,0,12);
        foreach(bool legacy in new[]{false,true})
        foreach(bool swap in new[]{false,true})
        {
            var m=Match.New(swap?Role.Val:Role.Rien,swap?Role.Rien:Role.Val,legacyWound:legacy);
            ref var r=ref (swap?ref m.P2:ref m.P1);
            ref var v=ref (swap?ref m.P1:ref m.P2);
            // Val's attack against Rien's defense gives 95 damage before reduction.
            Check(r.R.DirectReductionPercent==15 && Fight.Damage(v,r,move)==80 &&
                Fight.Damage(r,v,move)==100,"mask retains 15% reduction");
            r.R.Open=true;
            Check(r.R.DirectReductionPercent==(legacy?10:5) &&
                Fight.Damage(v,r,move)==(legacy?85:90) && Fight.Damage(r,v,move)==110,
                "DUL7/8 wound reduction and unchanged attack bonus");
        }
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

    static void Finale(int hp,int tier,uint seed=3,bool legacyPose=false)
    {
        var m=Match.New(Role.Rien,Role.Val,seed:seed,legacyScythePose:legacyPose);
        m.P1.X=1000;
        m.P2.X=1220;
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
            int resistance=tier==2 || f.ScytheGuard?3:2;
            Check(Fight.ResistanceLevel(f,m.P2)==resistance,"Furioso floor or scythe window "+tier+"/"+f.ManualStep);
            if(f.Age==0 && f.ManualStep>steps)
            {
                steps=f.ManualStep;
                Check(Fight.InterruptLevel(f)==(steps==9?4:3),"Furioso attack level "+steps);
                Check(f.Hp==expected && !f.Airborne,"repeat wound or forced takeoff in Furioso");
                Check(f.Move.Multiplier>=4100+500*(tier+1),"missing Mang");
                Check(Fight.Damage(f,m.P2,f.Move,60,110)==Fight.Damage(f,m.P2,f.Move),
                    "combo scaling or unintended terminal boost");
            }
            if(!m.LegacyFacing && m.Intro==0 && m.Stop==0 && f.Age+1==f.Move.Wind) EdgeChecks(m);
            var e=Fight.Step(ref m,Key.J|Key.L|Key.Guard,0);
            if(e.Kind==Contact.Hit && m.P1.ScytheEnd)
            {
                crossings++;
                int pose=legacyPose ? (tier==0?101:86) : (tier==0?67:57);
                Check(m.P1.Length-m.P1.Move.Wind==pose && m.Stop==18,"scythe recovery and hit-stop");
                Check(m.P1.Length-m.P1.Age==m.P2.Length-m.P2.Age && m.P2.Stunned,
                    "last hit locks for remaining pose only");
                Check(m.P1.Crossed && m.P1.Face==f.Face && (m.P1.X-m.P2.X)*f.Face>=Fight.Gap,
                    "Furioso final scythe failed to cross or turned early");
            }
            if(crossings>0) Check(m.P1.IsSuper==m.P2.Stunned,"both recover on the same live tick");
        }
        Check(steps==9 && crossings==1 && !m.P1.IsSuper && m.P1.R.Mask==0 && m.P1.Hp==expected,"full nine beats");
    }

    // Fork one frame before the final swing so that the earlier eight beats do not
    // decide whether the defender can block, break or move out of the way.
    static void ScytheRecovery(bool open)
    {
        var start=Close(0);
        start.P1.R.Mask=511;
        start.P1.R.Open=open;
        start.P1.Hp=open?1200:3000;
        Fight.Step(ref start,Key.Finale,0);
        for(int i=0;i<1400 && !(start.P1.ScytheEnd && start.P1.Age+1==start.P1.Move.Wind && start.Stop==0);i++)
            Fight.Step(ref start,0,0);
        Check(start.P1.ScytheEnd && start.P1.Age+1==start.P1.Move.Wind,"last scythe fixture");
        int pose=open?57:67;
        int face=start.P1.Face;
        start.P1.X=Fight.Width/2;
        int near=start.P1.X+face*220;
        start.P2=Fighter.New(Role.Val,near,-face);

        var miss=start;
        miss.P2.X=start.P1.X+face*1200;
        for(int i=0;i<pose;i++)Fight.Step(ref miss,0,0);
        Check(miss.P1.ScytheEnd && !miss.P1.Confirm && !miss.P1.Crossed && miss.P2.Free,"miss never locks the defender");
        Fight.Step(ref miss,0,0);
        Check(miss.P1.Free,"short recovery after a whiff");

        var late=start;
        late.P2.X=miss.P2.X;
        for(int i=0;i<3;i++)Fight.Step(ref late,0,0);
        late.P2.X=near;
        late.P2.Load=late.P2.LoadLimit;
        Check(Fight.Step(ref late,0,0).Kind==Contact.Hit && late.P2.Staggered &&
            late.P2.Length==pose-3 && late.P1.Length-late.P1.Age==pose-3,"late hit only locks the remaining pose");

        foreach(Contact kind in new[]{Contact.Block,Contact.Parry,Contact.Break})
        {
            var m=start;
            if(kind!=Contact.Parry)m.P2.ParryLock=10;
            if(kind==Contact.Break)m.P2.Stamina=0;
            Check(Fight.Step(ref m,0,Key.Guard).Kind==kind,"final scythe "+kind);
            int duration=kind==Contact.Break?pose:kind==Contact.Block?10:3;
            Check(m.P1.Length-m.P1.Age==pose && m.P2.Length==duration,"defense recovery "+kind);
            Check(m.P1.Crossed==(kind==Contact.Break),"only break crosses on guard");
        }
    }

    static void FuriosoContact()
    {
        foreach(bool legacy in new[]{false,true})
        for(int tier=0;tier<3;tier++)
        for(int level=2;level<=4;level++)
        {
            var m=Match.New(Role.Rien,Role.Val,legacyFurioso:legacy);
            m.P1.R.Mask=511;
            m.P1.R.Open=tier>0;
            m.P1.Hp=tier==0?3000:tier==1?602:601;
            Fight.Step(ref m,Key.Finale,0);
            while(m.Intro>0) Fight.Step(ref m,0,0);
            // Keep the execution finisher nonlethal after the low-HP tier has locked.
            if(level==4)m.P1.Hp=m.P1.MaxHp;
            int floor=legacy?Fight.SuperArmorLevel:tier==2?3:2;
            bool survives=level<=floor;
            // Two early rear contacts avoid a clash and exercise persistent protection.
            for(int hit=0;hit<2;hit++)
            {
                var f=Fighter.New(Role.Val,m.P1.X-220,1);
                f.Mode=Motion.Attack;
                f.Skill=level==2?Skill.Point:level==3?Skill.Pierce:Skill.Execute;
                if(level==4){f.Manual=Route.Execution; f.ManualStep=5;}
                f.Length=f.Move.Total;
                f.Age=f.Move.Wind-1;
                m.P2=f;
                int hp=m.P1.Hp;
                Check(m.P1.R.Tier==tier && Fight.ResistanceLevel(m.P1,f)==floor &&
                    Fight.InterruptLevel(f)==level,"locked Furioso tier");
                var e=Fight.Step(ref m,0,0);
                Check(e.Kind==Contact.Hit && e.HpDamage==hp-m.P1.Hp && e.HpDamage>0 &&
                    e.Armored==survives && m.P1.IsSuper==survives && !m.P1.ArmorSpent,
                    "Furioso contact "+tier+"/"+level+"/"+hit+" legacy="+legacy);
                if(!survives)break;
                while(m.Stop>0) Fight.Step(ref m,0,0);
            }
        }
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

    // Fork the real seeded attack on its last wind-up tick. Measure X after
    // the lunge instead of counting the opener's movement as part of its blade.
    static void EdgeChecks(Match start)
    {
        ref var a=ref start.P1;
        var profile=Rien.Edge(a);
        int tip=profile.Reach;
        Check(tip==a.Move.Reach && tip>0,"profile on "+a.R.Hand);
        foreach(int face in new[]{1,-1})
        {
            a.X=Fight.Width/2;
            a.Face=face;
            start.P2=Fighter.New(Role.Val,a.X+face*1200,-face);
            var pilot=start;
            Fight.Step(ref pilot,0,0);
            int end=pilot.P1.X+face*(tip+start.P2.HurtHalfWidth);
            var at=start;
            at.P2.X=end;
            Check(Fight.Step(ref at,0,0).Kind==Contact.Hit,"tip hit "+a.R.Hand+"/"+a.R.Pos);
            var miss=start;
            miss.P2.X=end+face;
            Check(Fight.Step(ref miss,0,0).Kind==Contact.None,"tip + 1 "+a.R.Hand);
            var high=start;
            high.P2.X=end;
            high.P2.Y=profile.TipHigh-4;
            Check(Fight.Step(ref high,0,0).Kind==Contact.Hit,"tip high "+a.R.Hand);
            high=start;
            high.P2.X=end;
            high.P2.Y=profile.TipHigh-3;
            Check(Fight.Step(ref high,0,0).Kind==Contact.None,"above tip "+a.R.Hand);
        }
    }

    static void Windups()
    {
        // Sample actual draws, including every position of a repeated hand.
        var wind=new[]{7,8,10,13,12,15,11,11,14,8,8,11,10,9,13,13,12,16,9,9,13,16,13,18,13,12,16};
        int seen=0;
        foreach(var key in new[]{Key.J,Key.K,Key.L})
        for(uint seed=0;seed<48;seed++)
        {
            var m=Close(seed);
            for(int i=0;i<110;i++)
            {
                if(m.Stop==0 && m.P1.Attacking && m.P1.Age+1==m.P1.Move.Wind &&
                    (seen&(1<<(m.P1.R.Index*3+m.P1.R.Pos)))==0) EdgeChecks(m);
                var e=Fight.Step(ref m,key,0);
                if(e.Kind!=Contact.Hit)continue;
                int slot=m.P1.R.Index*3+m.P1.R.Pos;
                Check(m.P1.Move.Wind==wind[slot],"windup "+slot);
                seen|=1<<slot;
                if(m.P1.R.Pos==2)break;
            }
        }
        Check(seen==(1<<27)-1,"missing weapon segment "+seen);
        foreach(bool legacy in new[]{false,true})
        foreach(int delay in new[]{-8,-7,0})
        foreach(bool rear in new[]{false,true})
        {
            var m=Match.New(Role.Rien,Role.Val,legacyWeapons:legacy);
            m.P1.X=1000; m.P2.X=1220; m.P1.Power=100;
            for(int i=1;i<=74+delay;i++)
            {
                if(i==66 && rear){m.P2.X=m.P1.X-220;m.P2.Face=1;}
                Key key=i<=62?(i%31==0?0:Key.Special):i==63?Key.L:0;
                if(!legacy && !rear && delay==0 && i==74)
                {
                    Check(Fight.InterruptLevel(m.P2)==2 && Fight.ResistanceLevel(m.P1,m.P2)==2,"level 2 tie");
                    var end=m;
                    end.P2.Skill=Skill.Pierce;
                    end.P2.AdjustedMove=null;
                    end.P2.Age=end.P2.Move.Wind-1;
                    Check(Fight.InterruptLevel(end.P2)==3 && !Fight.Step(ref end,0,0).Armored &&
                        end.P1.Stunned,"level 3 breaks level 2");
                }
                var e=Fight.Step(ref m,key,i==63+delay?Key.K:0);
                if(i==63)Check(m.P1.R.Index==7 && m.P1.Move.Wind==(legacy?13:16),"DUL5/6 windup");
                if(legacy || i!=74+delay)continue;
                bool resist=!rear && delay>=-7;
                Check(e.Kind==Contact.Hit && m.P1.Hp<m.P1.MaxHp && e.Armored==resist &&
                    m.P1.Attacking==resist,"windup brace timing, facing and damage");
                if(resist)Check(m.P1.ArmorSpent && Fight.ResistanceLevel(m.P1,m.P2)==0,"one brace per segment");
            }
        }
    }

    static void LevelFour()
    {
        var m=Close();
        for(int i=0;i<135 && !m.P1.ScytheGuard;i++)Fight.Step(ref m,Key.L,0);
        Check(m.P1.ScytheGuard && Fight.InterruptLevel(m.P1)==3,"ordinary scythe");
        // Isolate each beat against an unbroken scythe guard. In a normal combo
        // the earlier beat may already have stunned the defender.
        foreach(var route in new[]{Route.Execution,Route.Funeral})
        for(int step=1;step<=5;step++)
        {
            var trial=m;
            var f=Fighter.New(route==Route.Execution?Role.Val:Role.Verg,m.P1.X+220,-1);
            f.Transformed=route==Route.Funeral;
            f.Mode=Motion.Attack;
            f.Manual=route;
            f.ManualStep=step;
            f.Skill=Roster.RouteOf(route).Beats[step-1];
            f.Length=f.Move.Total;
            f.Age=f.Move.Wind-1;
            trial.P2=f;
            bool breaks=step==5 || route==Route.Funeral && step==4;
            Check(Fight.InterruptLevel(f)==(breaks?4:3) && Fight.ResistanceLevel(trial.P1,f)==3,"super tail levels");
            var e=Fight.Step(ref trial,0,0);
            Check(e.Kind==Contact.Hit && e.Armored!=breaks && trial.P1.Stunned==breaks,"3 vs 3 or 4 vs 3");
            if(!breaks)continue;
            trial=m;
            trial.P2=f;
            trial.P1.OpeningArmor=8;
            Check(Fight.Step(ref trial,0,0).Armored && trial.P1.Attacking,"4 cannot bypass 100");
        }
    }

    public static string Run()
    {
        Windups();
        LevelFour();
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
        WoundReduction();
        Unmask();
        // Different 8th weapons select all three ways into the final scythe.
        foreach(uint seed in new uint[]{0,1,6})
        foreach(bool legacyPose in new[]{false,true})
        {
            Finale(3000,0,seed,legacyPose);
            Finale(1650,1,seed,legacyPose);
            Finale(601,2,seed,legacyPose);
        }
        ScytheRecovery(false);
        ScytheRecovery(true);
        Finale(1,2);
        FuriosoContact();
        Replay();
        return "27 weapon segments, brace, DUL5/6/7/8, ground and aerial scythe, W, statuses, 15% mask and 5% wound, 55% close-up, nine beats, 2/2/3 Furioso, DULC 67/57-frame pose and legacy 101/86, mirror replay and strategy visibility";
    }
}
