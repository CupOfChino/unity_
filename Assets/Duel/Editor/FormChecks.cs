using System;
using Duel.Core;

// Only real inputs go through Fight.Step. These checks also run with the standalone Core.
public static class FormChecks
{
    static void Expect(bool ok,string task)
    {
        if(!ok) throw new InvalidOperationException("Blood ritual: "+task);
    }

    static Match Pair(int wall)
    {
        var m=Match.New(true);
        m.P1.X=wall==0 ? 1650 : wall<0 ? Fight.Left+250 : Fight.Right-250;
        m.P2.X=m.P1.X+(wall<0 ? -250 : 250);
        m.P1.Face=wall<0 ? -1 : 1; m.P2.Face=-m.P1.Face;
        return m;
    }

    static void Change(ref Match m)
    {
        Expect(!m.P1.BloodRitual && m.P1.Kit.ShiftEnergy==0 && m.P1.EnergyGainMultiplier==1 &&
            m.P1.AttackLevel==93 && m.P1.DefenseLevel==89 && m.P1.Speed==2,"base card before baptism");
        int hp=m.P1.Hp, shield=m.P1.Shield, freeze=m.P1.ShieldLock;
        m.P1.Power=100;
        Fight.Step(ref m,(m.P1.Face>0?Key.Left:Key.Right)|Key.J,0);
        Expect(m.Intro==222 && m.P1.Transforming && m.P1.Baptizing && !m.P1.BloodBloom && !m.P1.Transformed && m.P1.EnergyUnits==0,
            "transformation spends all three stocks on activation");
        int time=m.Remaining;
        for(int i=0;i<222;i++) Fight.Step(ref m,Key.K,Key.J);
        Expect(m.P1.Transformed && m.P1.Free && !m.P1.Transforming && m.Intro==0 &&
            m.P1.EnergyCount==1 && m.P1.EnergyRemainder==Fight.EnergyUnit/2 &&
            m.P1.Power==50 && m.P1.Shield==shield && m.P1.Hp==hp && m.Remaining==time &&
            m.P1.ShieldLock==Math.Max(0,freeze-1),"one change, preserve health, lock, half gauge");
        Expect(m.P1.BloodBloom && !m.P1.Baptizing && m.P1.EnergyGainMultiplier==2 &&
            m.P1.AttackLevel==98 && m.P1.DefenseLevel==94 && m.P1.Speed==5 &&
            m.P1.Kit.Ultimate.Id==Route.Funeral,"form stats");
        Fight.Step(ref m,0,0);
        Expect(m.P1.Free && m.P2.Free,"no queued inputs inside cinematic");
    }

    static void Path(int wall,Route route)
    {
        var m=Pair(wall);
        Change(ref m);
        if(route==Route.Funeral)m.P1.Power=100;
        var path=Roster.RouteOf(route);
        Key start=route==Route.BloodSlash?Key.L:Key.J;
        if(route==Route.Funeral)start|=wall<0?Key.Right:Key.Left;
        int count=0,passes=0,old=m.P1.Face;
        for(int t=0;t<570 && count<path.Beats.Count;t++)
        {
            Key input=t==0?start:m.Stop==3 && m.P1.Confirm ? path.Button : Key.None;
            var fx=Fight.Step(ref m,input,0);
            if(old!=m.P1.Face){ passes++;old=m.P1.Face; }
            if(fx.Kind!=Contact.Hit)continue;
            Expect(fx.Source==1 && m.P1.Skill==path.Beats[count],"beat "+route+" "+count);
            count++;
            if((route==Route.Drown && count==2)||(route==Route.Funeral && count==3))
                Expect(m.P2.Bleed==0 && m.P2.Blind==(route==Route.Drown?3:4),"conversion "+route);
        }
        Expect(count==path.Beats.Count && m.P1.FullRoute && m.P1.Manual==route,
            route+" wall "+wall+" hits "+count+" end "+m.P1.Skill);
        Expect(passes==(route==Route.Funeral?3:1),"crossings "+route+" "+passes);
        Expect(m.P1.Shield==PlatformEffects.ShieldMax-60,"single opener payment "+route);
        if(route==Route.Drown || route==Route.Funeral)
            Expect(m.P2.Blind==5 && m.P2.Bleed==0 && m.P2.BleedTime==300,"only blind refreshes");
        if(route==Route.Funeral)Expect(m.P1.EnergyUnits==0,"super costs a full gauge");
    }

    static void BloomClock()
    {
        var m=Pair(0);
        Change(ref m);
        m.Stop=8;
        m.Intro=5;
        for(int i=0;i<13;i++) Fight.Step(ref m,0,0);
        Expect(m.P1.BloomBoostRemaining==599,"pauses do not consume the bonus");

        // The first J connects seven frames after activation. Test both sides of the boundary.
        for(int i=0;i<591;i++) Fight.Step(ref m,0,0);
        var after=m;
        Fight.Step(ref after,0,0);
        for(int i=0;i<8;i++)
        {
            Fight.Step(ref m,i==0?Key.J:0,0);
            Fight.Step(ref after,i==0?Key.J:0,0);
        }
        Expect(m.P1.Confirm && after.P1.Confirm && m.P1.Power==54 && after.P1.Power==52,
            "final doubled hit on frame 600, normal gain on frame 601");
        Expect(m.P1.BloomBoostRemaining==0 && m.P1.EnergyGainMultiplier==1 && m.P1.BloodBloom &&
            m.P1.AttackLevel==98 && m.P1.DefenseLevel==94,"form survives expiration");
        foreach(bool oldArmor in new[]{true,false})
        {
            var old=Match.New(Role.Verg,Role.Val,legacyRules:oldArmor,legacyBlood:true);
            Change(ref old);
            for(int i=0;i<610;i++) Fight.Step(ref old,0,0);
            Fight.Step(ref old,Key.J,0);
            Expect(old.P1.EnergyGainMultiplier==2 && old.P1.Shield==555,"DUL2/3 preserve old reward and cost");
        }
    }

    public static string Run()
    {
        BloomClock();
        foreach(int wall in new[]{-1,0,1})
            foreach(var route in new[]{Route.InternalBleed,Route.Drown,Route.BloodSlash,Route.Funeral})
                Path(wall,route);
        var m=Pair(0);
        m.P1.Power=100;
        for(int i=0;i<6;i++)Fight.Step(ref m,0,Key.J);
        Fight.Step(ref m,Key.Left|Key.J,Key.J);
        Expect(!m.P1.Transforming && !m.P1.Transformed && m.Intro==0 && m.P1.Power<50,
            "interrupted transformation must not leave a cut-in");
        m=Pair(0);
        Fight.Step(ref m,Key.Left|Key.J,0);
        Expect(m.P1.Manual==Route.Road,"normal back J preserved");
        m=Pair(0);m.P1.Shield=0;m.P1.ShieldLock=180;Change(ref m);
        Fight.Step(ref m,Key.K,0);
        Expect(m.P1.Skill==Skill.BloodHeavy && m.P1.Hp==2940,"solo heavy");
        m=Pair(0);Change(ref m);
        Fight.Step(ref m,Key.L,0);
        for(int n=0;n<72;n++)Fight.Step(ref m,m.Stop==3||m.P1.Skill==Skill.BloodBurst?Key.L:0,0);
        Expect(m.P1.ChargeTicks==16 && m.P1.Skill==Skill.BloodBurst && m.P1.Confirm,"held explosion: "+m.P1.Skill+" age "+m.P1.Age+" charge "+m.P1.ChargeTicks+" range "+Math.Abs(m.P1.X-m.P2.X));
        return "Both forms, 600-tick boost, legacy costs, full charge, blind conversion, independent heavy, 12 routes incl. both walls";
    }
}
