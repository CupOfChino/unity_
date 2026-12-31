using System;
using Duel.Core;

public static partial class CombatChecks
{
    static void Check(bool ok, string id)
    {
        if (!ok) throw new InvalidOperationException("Combat check failed: " + id);
    }
    static Match Close(bool swap = false)
    {
        var m = Match.New(swap);
        m.P1.X = 680; m.P2.X = 900;
        return m;
    }
    static Feedback UntilContact(ref Match m, Key first, Key second)
    {
        for (int i = 0; i < 115; i++)
        {
            var fx = Fight.Step(ref m, first, second);
            if (fx.Kind != Contact.None) return fx;
        }
        throw new InvalidOperationException("Expected contact");
    }
    // Walk every legal route from hit-stop, using one tap per link.
    static int Routes(Match state, Skill skill, Key input, int depth)
    {
        Check(depth <= 8, "unexpected loop in move book");
        // Release between taps, including repeated presses of the same button.
        if(depth>1) Fight.Step(ref state,0,0);
        var hit=Fight.Step(ref state,input,0);
        if(hit.Kind==Contact.None) hit=UntilContact(ref state,0,0);
        Check(hit.Kind==Contact.Hit && hit.Move1==skill && state.P1.Combo==depth, "link "+skill);
        var move=state.P1.Kit.GetMove(skill);
        if(move.Ender) return 1;
        int paths=0;
        foreach(var key in new[]{Key.J,Key.K,Key.L})
        {
            var next=move.Chain(key);
            if(next!=Skill.None) paths+=Routes(state,next,key,depth+1);
        }
        return paths;
    }

    static void HitStopTiming()
    {
        foreach (var swap in new[]{false,true})
        foreach (var key in new[]{Key.J,Key.K,Key.L})
        {
            var m = Close(swap);
            var hit = UntilContact(ref m, key, 0);
            int stop = key == Key.J ? 4 : key == Key.K ? 7 : 5;
            Check(hit.Kind == Contact.Hit && m.Stop == stop, "contact weight "+hit.Move1);
            int x = m.P2.X, hp = m.P2.Hp, age = m.P1.Age, remaining = m.Remaining;
            Ticks(ref m, stop);
            Check(m.Stop == 0 && m.P1.Age == age && m.P2.X == x && m.P2.Hp == hp &&
                m.Remaining == remaining, "freeze holds poses and timers "+hit.Move1);
            Fight.Step(ref m, 0, 0);
            Check(m.P2.X != x && m.Remaining == remaining - 1, "release "+hit.Move1);
        }
        var test = Close();
        UntilContact(ref test, Key.K, 0);
        Check(UntilContact(ref test, Key.K, 0).Move1 == Skill.Pierce && test.Stop == 9, "heavy finisher");
        test = Close();
        UntilContact(ref test, Key.L, 0);
        Fight.Step(ref test, 0, 0);
        UntilContact(ref test, Key.K | Key.L, 0);
        Fight.Step(ref test, 0, 0);
        Check(UntilContact(ref test, Key.L, 0).Move1 == Skill.Volley && test.Stop == 9, "volley");
        Fight.Step(ref test, 0, 0);
        Check(UntilContact(ref test, Key.L, 0).Move1 == Skill.Elephant && test.Stop == 11, "elephant");
    }

    static void Spacing()
    {
        var m = Close();
        UntilContact(ref m, Key.K, 0);
        var contact = m;
        int origin = m.P1.X, target = m.P2.X;
        Ticks(ref m, m.Stop + 16);
        Check(m.P1.X == origin && m.P2.X == target + 560 && m.P2.Drift.Height == 0,
            "release to launch without chase");
        Check(!m.P1.Chasing && m.P1.Combo == 1, "no automatic follow-up");

        m = contact;
        Ticks(ref m, m.Stop + 9, Key.K);
        Check(m.P1.X == origin && m.P2.X - m.P1.X > 645 && m.P2.Drift.Height > 104, "launch arc");
        var airborne = m;
        var hit = UntilContact(ref m, Key.K, 0);
        Check(hit.Move1 == Skill.Pierce && m.P1.Combo == 2 && m.P1.X - origin > 390
            && m.Frame - airborne.Frame == 5 && m.P2.Drift.Height > 0, "five frame air pursuit");
        UntilContact(ref airborne, Key.K, 0);
        Check(airborne.Equals(m), "mid-flight restore");
        Ticks(ref m, m.Stop + 19);
        Check(m.P2.X - m.P1.X >= 1150 && m.P2.Drift.Height == 0, "ender reset space");

        m = contact;
        Ticks(ref m, m.Stop + 9);
        Fight.Step(ref m, Key.L, 0); // W+10, last possible cancel to the longest startup.
        hit = UntilContact(ref m, 0, Key.Guard);
        Check(hit.Kind == Contact.Hit && hit.Move1 == Skill.Sweep && m.P1.Combo == 2
            && m.P1.X > m.P2.X, "late pursuit and side switch");
        int crossed = m.P2.X;
        for (int i = 0; i < 14; i++) Fight.Step(ref m, 0, 0);
        Check(m.P2.X < crossed - 350, "knockback follows new facing");

        m = Close();
        m.P1.X = Fight.Right - 220; m.P2.X = Fight.Right;
        UntilContact(ref m, Key.K, 0);
        Ticks(ref m, m.Stop + 9, Key.K);
        Check(m.P2.X == Fight.Right && m.P2.X - m.P1.X > 645, "corner recoil");
        Check(UntilContact(ref m, Key.K, 0).Move1 == Skill.Pierce && m.P1.Combo == 2,
            "corner chase");

        m = Match.New();
        int before = m.P1.X;
        for (int i = 0; i < 40; i++) Fight.Step(ref m, Key.L, 0);
        Check(m.P1.X == before + 475 && m.P2.Hp == m.P2.MaxHp, "fixed travel on miss");
        m = Close();
        UntilContact(ref m, Key.K, Key.Guard);
        for (int i = 0; i < 19; i++) Fight.Step(ref m, Key.K, Key.Guard);
        Check(m.P2.X - m.P1.X >= 450 && !m.P1.Chasing, "block creates distance");

        m = Close();
        m.P2.Shield = 0; m.P2.Hp = 1;
        UntilContact(ref m, Key.K, 0);
        target = m.P2.X;
        Ticks(ref m, m.Stop + 15, Key.K, Key.J);
        Check(!m.Over && m.P1.Combo == 1 && !m.P1.Chasing, "finish launch before KO");
        Fight.Step(ref m, Key.K, Key.J);
        Check(m.Over && m.P2.X == target + 560 && !m.P2.Drift.Moving, "KO lands");
    }

    static void ManualFootwork()
    {
        const Key right=Key.Right|Key.ManualMove, left=Key.Left|Key.ManualMove;
        Match DoubleTap(Key input)
        {
            var state=Match.New();
            Fight.Step(ref state,input,0);
            Fight.Step(ref state,0,0);
            Fight.Step(ref state,input,0);
            return state;
        }
        var m=Match.New();
        Ticks(ref m,19,right);
        Check(!m.P1.Running && m.P1.Mode==Motion.Walk && m.P1.Previous==Key.Right,
            "human single hold walks without leaking replay flags");
        Fight.Step(ref m,0,0);
        Fight.Step(ref m,right,0);
        Check(m.P1.Mode==Motion.Walk,"old first tap expires");
        foreach(Key dir in new[]{left,right})
        {
            m=DoubleTap(dir);
            Check(m.P1.Mode==Motion.Dash && m.P1.Stamina==100-Fight.DashCost,"human pays for dash");
            var copy=m;
            int before=0;
            for(int i=0;i<12 && m.P1.Mode==Motion.Dash;i++)
            {
                before=m.P1.X;
                Fight.Step(ref m,dir,0);
                Fight.Step(ref copy,dir,0);
            }
            Check(m.Equals(copy) && m.P1.Mode==Motion.Walk && m.P1.Running &&
                (m.P1.X-before)*(dir==left?-1:1)>=Fight.RunSpeed,"dash continues into same-direction run");
            Fight.Step(ref m,dir==left?right:left,0);
            Check(!m.P1.Running && m.P1.Mode==Motion.Walk,"reversing stops run");
            Fight.Step(ref m,0,0);
            Check(m.P1.Mode==Motion.Idle && m.P1.Stride==0,"release stops movement");
        }
        m=DoubleTap(right);
        Fight.Step(ref m,0,0);
        Ticks(ref m,21,right);
        Check(!m.P1.Running && m.P1.Mode==Motion.Walk,"release during dash cancels run even after re-press");
        m=DoubleTap(right);
        Ticks(ref m,3,right);
        Fight.Step(ref m,right|Key.J,0);
        Check(m.P1.Attacking && !m.P1.Running,"dash retains attack cancel");
        m=Match.New();
        m.P1.Stamina=0;
        Fight.Step(ref m,right,0);
        Fight.Step(ref m,0,0);
        Ticks(ref m,18,right);
        Check(!m.P1.Running && m.P1.Mode==Motion.Walk && m.P1.Stride<18*Fight.RunSpeed,
            "unpaid double tap cannot dash or run");
        foreach(Key chord in new[]{Key.Guard,Key.Dodge,Key.Jump,Key.J,Key.Special,Key.Left})
        {
            m=Match.New();
            Fight.Step(ref m,right,0);
            Fight.Step(ref m,0,0);
            Fight.Step(ref m,right|chord,0);
            Check(m.P1.Mode!=Motion.Dash && !m.P1.Running && m.P1.TapTime==0,"chord disarms dash "+chord);
        }
        foreach(bool legacy in new[]{false,true})
        {
            m=Match.New(Role.Val,Role.Verg,legacyFacing:legacy);
            m.P1.X=680; m.P2.X=900;
            Fight.Step(ref m,right,0);
            Fight.Step(ref m,0,0);
            Ticks(ref m,18,right);
            Check(m.P1.Stride>0 && m.P1.Running && m.P1.X>m.P2.X && m.P2.X==900 && m.P1.Face==(legacy?-1:1),
                "dash runs through opponent without displacing them");
            Ticks(ref m,100,right);
            Check(m.P1.X==Fight.Right && m.P1.Stride==0 && !m.P1.Running,"no running in place against wall");
        }
    }

    static void ManualFacing()
    {
        const Key human=Key.ManualMove;
        foreach(int side in new[]{1,-1})
        {
            Key front=side>0?Key.Right:Key.Left, back=side>0?Key.Left:Key.Right;
            // Exercise both seats, including a neutral human input on release.
            Match Duel(Role role,bool legacy=false)
            {
                var m=Match.New(side>0 ? role : Role.Val,side>0 ? Role.Val : role,legacyFacing:legacy);
                m.P1.X=1790; m.P2.X=2010;
                return m;
            }
            Fighter Self(Match m) => side>0 ? m.P1 : m.P2;
            Feedback Step(ref Match m,Key key=0) =>
                Fight.Step(ref m,side>0 ? key|human : 0,side<0 ? key|human : 0);

            foreach(var role in new[]{Role.Val,Role.Verg,Role.Rien,Role.Ninja})
            {
                var turned=Duel(role);
                Step(ref turned,back);
                Check(Self(turned).Face==-side && Self(turned).Mode==Motion.Walk,"A/D turns on first tick "+role);
                // A neutral tick from the live keyboard has no ManualMove bit.
                Ticks(ref turned,60);
                Check(Self(turned).Face==-side && Self(turned).Mode==Motion.Idle,"release keeps chosen side "+role);
                var wall=Duel(role);
                if(side>0)wall.P1.X=Fight.Left; else wall.P2.X=Fight.Right;
                Step(ref wall,back);
                Check(Self(wall).Face==-side && Self(wall).Stride==0,"turn even when blocked by wall "+role);
                foreach(var key in new[]{Key.J,Key.K,Key.L})
                {
                    var m=turned;
                    Step(ref m,key);
                    Check(Self(m).Attacking && Self(m).Face==-side,"neutral opener keeps chosen side "+role+"/"+key);
                    bool swung=false;
                    for(int n=0;n<38 && !swung;n++)
                    {
                        var e=Step(ref m,front);
                        swung=side>0?e.Swing1:e.Swing2;
                        Check(e.Kind==Contact.None && Self(m).Face==-side,"cannot redirect wind-up "+role+"/"+key);
                    }
                    Check(swung && !Self(m).Confirm,"rear target not hit by a forward swing "+role+"/"+key);
                }
                var guard=turned;
                Step(ref guard,Key.Guard);
                Check(Self(guard).Mode==Motion.Guard && Self(guard).Face==side,"guard faces opponent "+role);
                var dodge=turned;
                for(int n=0;n<12;n++)Step(ref dodge,n==0?front|Key.Dodge:0);
                Check(Self(dodge).Crossed && Self(dodge).Face==-side,"forward dodge still passes "+role);

                foreach(bool legacy in new[]{false,true})
                {
                    var auto=Duel(role,legacy);
                    var away=back|(legacy?human:0);
                    var idle=legacy?human:0;
                    Fight.Step(ref auto,side>0?away:0,side<0?away:0);
                    Fight.Step(ref auto,side>0?idle:0,side<0?idle:0);
                    Check(Self(auto).Face==side,"AI and DULJ retain automatic facing "+role);
                }
            }
            var instant=Duel(Role.Val);
            Step(ref instant,back|Key.K);
            Check(Self(instant).Skill==Skill.Point && Self(instant).Face==-side,
                "turn and use an ordinary attack on the same tick");
            foreach(var test in new[]{
                (Role.Verg,back|Key.J,Route.Road), (Role.Verg,back|Key.K,Route.Burn),
                (Role.Verg,front|Key.L,Route.Flow), (Role.Val,back|Key.J,Route.Execution)})
            {
                var m=Duel(test.Item1);
                if(test.Item3==Route.Execution)m.P1.EnergyUnits=m.P2.EnergyUnits=Fight.EnergyCapacity;
                Step(ref m,back);
                Step(ref m);
                Step(ref m,test.Item2);
                Check(Self(m).Manual==test.Item3 && Self(m).Face==side,
                    "relative command from a back-facing pose "+test.Item3);
            }
        }

        var crossed=Close();
        crossed.P2.X=crossed.P1.X+10;
        Fight.Step(ref crossed,human|Key.Right,human|Key.Left);
        Ticks(ref crossed,6);
        Check(crossed.P1.X>crossed.P2.X && crossed.P1.Face==1 && crossed.P2.Face==-1,
            "two players can pass and remain back to back");
        Fight.Step(ref crossed,human|Key.Left,human|Key.Right);
        Check(crossed.P1.Face==-1 && crossed.P2.Face==1,"both players can turn on the next tick");
    }

    static void EvadeFootwork()
    {
        foreach(bool legacy in new[]{false,true})
        {
            foreach(Key direction in new[]{Key.None,Key.Left,Key.Right})
            {
                var m=Match.New(Role.Val,Role.Verg,legacyMobility:legacy);
                int x=m.P1.X, y=m.P2.X;
                Fight.Step(ref m,Key.Dodge|direction,0);
                Ticks(ref m,11,Key.Right);
                int distance=direction==Key.Right ? 744 : legacy ? -456 : direction==0 ? -288 : -744;
                Check(m.P1.X==x+distance && m.P2.X==y && m.P1.Mode==Motion.Evade &&
                    m.P1.Stamina==85 && m.P1.InvulnerableFrames==13,"evade locks length and eye cost "+direction);
                m=Match.New(Role.Val,Role.Verg,legacyMobility:legacy);
                Fight.Step(ref m,0,Key.Dodge|(direction==0?0:direction==Key.Right?Key.Left:Key.Right));
                Ticks(ref m,11);
                Check(m.P2.X==y-distance && m.P2.Stamina==80,"mirrored evade "+direction);
            }
            for(int remaining=1;remaining<=24;remaining++)
            {
                var m=Match.New(Role.Val,Role.Verg,legacyMobility:legacy);
                m.P1.Mode=Motion.Stun; m.P1.Length=24; m.P1.Age=24-remaining;
                m.Stop=3;
                Fight.Step(ref m,Key.Dodge|Key.Left,0);
                Ticks(ref m,2);
                int window=legacy?11:15;
                Check(m.P1.BufferTime==window && m.P1.Stamina==100,"freeze preserves dodge without spending");
                Ticks(ref m,remaining-1);
                Check(m.P1.Mode==Motion.Stun && m.P1.Stamina==100,"cannot dodge out of hit stun");
                Fight.Step(ref m,0,0);
                Check((m.P1.Mode==Motion.Evade)==(remaining<=window),"bounded dodge input on first free tick");
            }
        }
        // A fresh hit replaces the stun timer. A short one can leave a gap
        // before the tap expires, but no attack grants extra input time.
        foreach(Key attack in new[]{Key.L,Key.J})
        {
            var m=Match.New(Role.Ninja,Role.Val);
            m.P1.X=1100; m.P2.X=1400;
            m.P2.Mode=Motion.Stun; m.P2.Length=13;
            Fight.Step(ref m,attack,0);
            Fight.Step(ref m,0,0);
            Fight.Step(ref m,0,Key.Dodge);
            Check(UntilContact(ref m,0,0).Kind==Contact.Hit && m.P2.Buffer==Key.Dodge &&
                m.P2.BufferTime==11,"hit does not renew pending dodge");
            Ticks(ref m,m.Stop+m.P2.Length-m.P2.Age-1);
            Check(m.P2.Mode==Motion.Stun && m.P2.Stamina==100,"renewed hit stun is binding");
            Fight.Step(ref m,0,0);
            Check((m.P2.Mode==Motion.Evade)==(attack==Key.L),"only a real gap within the original buffer allows evasion");
        }
        var escape=ThreeHits(false);
        Fight.Step(ref escape,0,Key.Dodge);
        Fight.Step(ref escape,0,Key.Guard);
        Ticks(ref escape,escape.Stop+1);
        Check(escape.P2.Mode==Motion.Escape && escape.P2.EnergyUnits==Fight.EnergyUnit &&
            escape.P2.Buffer==0,"paid escape takes priority over queued dodge");
    }

    static void FreeCrossing()
    {
        foreach(int dir in new[]{1,-1})
        {
            Key toward=dir==1 ? Key.Right : Key.Left;
            Key away=dir==1 ? Key.Left : Key.Right;
            foreach(Role role in new[]{Role.Val,Role.Verg,Role.Rien,Role.Ninja})
            {
                var m=Match.New(role,Role.Val,legacyFacing:true);
                m.P1.X=1900-dir*110; m.P2.X=1900;
                m.P1.Face=dir; m.P2.Face=-dir;
                for(int tick=0;tick<15;tick++)
                {
                    int before=m.P1.X;
                    var e=Fight.Step(ref m,toward|Key.ManualMove,0);
                    Check((m.P1.X-before)*dir>0 && m.P2.X==1900 && !m.P1.Crossed && e.Pass==0 &&
                        m.P1.Riposte==0 && m.P1.RabbitTime==0,"walk through without evade rewards "+role);
                    if((m.P1.X-m.P2.X)*dir>0)
                        Check(m.P1.Face==-dir && m.P2.Face==dir,"same-frame turn after walk "+role);
                }
                int end=m.P1.X;
                Check((end-m.P2.X)*dir>0 && Math.Abs(end-m.P2.X)<Fight.Gap,"close cross "+role);
                Ticks(ref m,8);
                Check(m.P1.X==end && m.P2.X==1900,"no passive push "+role);
                // Return to exact overlap after switching sides. Retain that
                // order for idle, a subsequent strike and the next dodge.
                m.P1.X=1900;
                Ticks(ref m,8);
                Check(m.P1.X==1900 && m.P2.X==1900 && m.P1.Face==-dir && m.P2.Face==dir,"same-X order "+role);
                var attack=m;
                var hit=UntilContact(ref attack,Key.J,0);
                Check(hit.Kind==Contact.Hit && hit.Source==1 && hit.Direction==-dir,"overlapping strike "+role);
                int passes=0;
                for(int i=0;i<12;i++)
                    if(Fight.Step(ref m,away|Key.Dodge,0).Pass==1)passes++;
                Check(passes==1 && m.P1.Crossed && (m.P2.X-m.P1.X)*dir>0,"point blank evade "+role);
            }
            var both=Match.New(Role.Val,Role.Verg,legacyFacing:true);
            both.P1.X=1900-dir*10; both.P2.X=1900+dir*10;
            Fight.Step(ref both,toward|Key.ManualMove,away|Key.ManualMove);
            Check((both.P1.X-both.P2.X)*dir>0 && both.P1.Face==-dir && both.P2.Face==dir,"simultaneous crossing");
            Fight.Step(ref both,toward|Key.K,0);
            Check(both.P1.CommandDirection==-1,"directional input after switching sides");
            both=Match.New();
            both.P1.X=1900-dir*10; both.P2.X=1900+dir*10;
            Ticks(ref both,3,toward|Key.Dodge,away|Key.Dodge);
            Check(both.P1.Crossed && both.P2.Crossed && (both.P1.X-both.P2.X)*dir>0,"point blank dual evade");
            var wall=Match.New(Role.Ninja,Role.Val);
            wall.P1.X=wall.P2.X=dir==1 ? Fight.Left : Fight.Right;
            wall.P1.X+=dir;
            Fight.Step(ref wall,0,0);
            Ticks(ref wall,4,away|Key.ManualMove);
            Check(wall.P1.X==wall.P2.X && wall.P1.Face==-dir,"walk to shared wall");
            UntilContact(ref wall,Key.L,0);
            Check(wall.P1.X==wall.P2.X+dir*Fight.Gap,"wall pursuit keeps its authored stand-off");
        }
        foreach(bool old in new[]{false,true})
        {
            var m=Match.New(Role.Val,Role.Verg,legacyGroundSpin:old,legacyPushbox:!old);
            m.P1.X=m.P2.X=1900;
            Fight.Step(ref m,0,0);
            Check(m.LegacyPushbox && Math.Abs(m.P1.X-m.P2.X)==Fight.Gap,"DULG and earlier separate bodies");
        }
    }

    static void Footwork()
    {
        var m = Match.New();
        int start = m.P1.X;
        for (int i = 1; i <= 11; i++)
        {
            Fight.Step(ref m, Key.Right, 0);
            Check(!m.P1.Running && m.P1.Mode == Motion.Walk && m.P1.X == start + 22*i*103/100
                && m.P1.Stride == 22*i*103/100, "immediate walk before hold threshold");
        }
        Fight.Step(ref m,Key.Right,0);
        Check(m.P1.Mode == Motion.Walk && m.P1.Running && m.P1.Stride == 31
            && m.P1.X == start + 280, "hold accelerates in same movement state");
        Match repeat = m;
        for (int i = 0; i < 9; i++) Fight.Step(ref m,Key.Right,0);
        Check(m.P1.Stride == 309, "actual run distance");
        for (int i = 0; i < 9; i++) Fight.Step(ref repeat,Key.Right,0);
        Check(m.Equals(repeat), "restore stride mid-run");
        Fight.Step(ref m,Key.Left,0);
        Check(!m.P1.Running && m.P1.Stride == 18 && m.P1.Age == 0, "turn resets stride");
        int here=m.P1.X;
        Fight.Step(ref m,0,0);
        Check(m.P1.X==here && m.P1.Stride==0 && m.P1.Mode==Motion.Idle, "stop on release");
        for (int i=0; i<90; i++) Fight.Step(ref m, Key.Left,0);
        Check(m.P1.X==Fight.Left && !m.P1.Running && m.P1.Stride==0, "no steps against wall");

        m=Match.New(Role.Val,Role.Verg,true,legacyPushbox:true);
        int dummy=m.P2.X;
        for (int i=0; i<35; i++)
        {
            Fight.Step(ref m,Key.Right,0);
            Check(!m.P1.Running, "no brief sprint during close approach");
        }
        Check(m.P2.X==dummy && m.P1.X==dummy-Fight.Gap && m.P1.Stride==0,
            "blocked walk does not slide defender");
        Fight.Step(ref m,Key.Right,Key.Right);
        Check(!m.P1.Running && m.P1.Stride==Fight.BackSpeed, "blocked time gives no free sprint");
        m=Close();
        int wind=m.P2.X;
        for (int i=0; i<5; i++) Fight.Step(ref m,Key.Right,Key.K);
        Check(m.P2.X==wind && m.P1.Stride>0 && m.P2.X-m.P1.X<Fight.Gap, "cannot push winding attacker");
        m=Match.New();
        for (int i=0; i<18; i++) Fight.Step(ref m,Key.Right,Key.Left);
        Check(m.P1.Running && m.P2.Running && m.P1.Stride==216 && m.P2.Stride==215, "both run");
        Fight.Step(ref m,Key.J,Key.K);
        Check(!m.P1.Running && m.P1.Stride==0 && m.P2.Stride==0, "attack interrupts gait");

        foreach (bool mirror in new[]{false,true})
        {
            m = Match.New(training:true);
            int direction = mirror ? -1 : 1;
            if (mirror) { m.P1.X=2230; m.P2.X=1570; }
            Key forward = mirror ? Key.Left : Key.Right;
            int passes = 0;
            Match earlier = m;
            for (int i = 0; i < 12; i++)
            {
                var e = Fight.Step(ref m,forward|Key.Dodge,Key.K);
                if (e.Pass == 1) passes++;
                Check(e.Kind == Contact.None, "pass without contact");
                Check(Math.Abs(m.P1.X-m.P2.X) >= Fight.Gap, "pass separation");
            }
            Check(passes == 1 && m.P1.Crossed && (m.P1.X-m.P2.X)*direction > 0, "pass once");
            Check(m.P1.Invincible && m.P2.Active && m.P2.Face == -direction && m.P1.Hp == m.P1.MaxHp,
                "thrust continues in old direction");
            for (int i = 0; i < 12; i++) Fight.Step(ref earlier,forward|Key.Dodge,Key.K);
            Check(m.Equals(earlier), "pass replay");
            var counter = UntilContact(ref m, Key.J, 0);
            Check(counter.Source == 1 && counter.Kind == Contact.Hit && m.P1.Face == -direction
                && m.P1.Lunging && m.P1.DodgeLock > 0, "turn and punish");
        }

        m = Close();
        m.P1.X=Fight.Right-220; m.P2.X=Fight.Right;
        for (int i = 0; i < 20; i++) Fight.Step(ref m,Key.Right|Key.Dodge,0);
        Check(m.P1.X==Fight.Right && m.P2.X==Fight.Right && !m.P1.Crossed, "no exit at wall");
        m = Close();
        for (int i = 0; i < 12; i++) Fight.Step(ref m,0,Key.Left|Key.Dodge);
        Check(m.P2.Crossed && m.P2.X<m.P1.X, "second player can pass");
        m = Close();
        for (int i = 0; i < 12; i++) Fight.Step(ref m,Key.Right|Key.Dodge,Key.Left|Key.Dodge);
        Check(m.P1.Crossed && m.P2.Crossed && m.P1.X>m.P2.X && m.P1.Face==-1 && m.P2.Face==1,
            "simultaneous pass");

        // A blade that is still active must miss a close target behind it, even
        // without any invulnerability, and cannot start a backwards clash.
        m = Close();
        m.P1.X=m.P2.X-Fight.Gap;
        m.P1.Mode=Motion.Attack; m.P1.Skill=Skill.Cut; m.P1.Face=-1;
        m.P1.Age=m.P1.Move.Wind-1; m.P1.Length=m.P1.Move.Total;
        Check(Fight.Step(ref m,0,0).Kind == Contact.None && m.P2.Hp==m.P2.MaxHp, "no rear hit");
        Check(m.P2.X-m.P1.X <= m.P1.Move.Reach, "rear target is in reach");
        m.P2.Mode=Motion.Attack; m.P2.Skill=Skill.Scorch; m.P2.Age=m.P2.Move.Wind-1;
        m.P2.Length=m.P2.Move.Total;
        var backHit = Fight.Step(ref m,0,0);
        Check(backHit.Kind==Contact.Hit && backHit.Source==-1, "no rear clash");
    }

    static void Ticks(ref Match m, int n, Key a = 0, Key b = 0)
    {
        for (int i = 0; i < n; i++) Fight.Step(ref m, a, b);
    }

    static void GuardRecovery()
    {
        foreach(Role role in new[]{Role.Val,Role.Verg,Role.Rien,Role.Ninja})
        {
            var m=Match.New(role,role);
            m.P1.Stamina=m.P2.Stamina=17;
            m.P1.RegenAge=m.P2.RegenAge=Fight.Rate;
            m.P1.RegenFraction=m.P2.RegenFraction=Fight.Rate-1;
            Ticks(ref m,300,Key.Guard,Key.Left|Key.Guard);
            Check(!m.LegacyGuardRegen && !m.P2.LegacyGuardRegen &&
                m.P1.Mode==Motion.Guard && m.P2.Mode==Motion.Guard &&
                m.P1.Stamina==17 && m.P2.Stamina==17 && m.P1.RegenAge==0 &&
                m.P1.RegenFraction==Fight.Rate-1,"no guard regen from first tick "+role);
            Ticks(ref m,3,0,Key.Guard);
            Check(m.P1.Stamina>17 && m.P2.Stamina==17,"release restores ordinary rest "+role);

            // No rest delay masks these cases. Enter the guard on the contact
            // tick with a full rate and a fractional point already saved.
            foreach(bool parry in new[]{false,true})
            {
                m=Match.New(Role.Val,role);
                m.P2.X=m.P1.X+220;
                Ticks(ref m,6,Key.J,0);
                m.P2.Stamina=parry ? 24 : Fight.GuardCost-1;
                m.P2.RegenAge=Fight.Rate; m.P2.RegenFraction=Fight.Rate-1;
                m.P2.ParryLock=parry ? 0 : 10;
                var hit=Fight.Step(ref m,0,Key.Guard);
                if(!parry)
                {
                    Check(hit.Kind==Contact.Break && m.P2.Stamina==0,"cannot borrow a point on guard entry "+role);
                    continue;
                }
                Check(hit.Kind==Contact.Parry && hit.GuardDelta==10 && m.P2.Stamina==34,
                    "perfect guard rewards exactly ten "+role);
                Ticks(ref m,m.Stop+2,0,Key.Guard);
                Check(m.P2.Mode==Motion.Block && m.P2.Stamina==34 && m.P2.RegenFraction==Fight.Rate-1,
                    "no passive gain in block stun "+role);
                Ticks(ref m,60,0,Key.Guard);
                Check(m.P2.Mode==Motion.Guard && m.P2.Stamina==34,"no gain after parry "+role);
            }
        }

        var buffered=Match.New();
        buffered.P1.Mode=Motion.Stun; buffered.P1.Length=2;
        buffered.P1.Stamina=33;
        Fight.Step(ref buffered,Key.Guard,0);
        buffered.P1.RegenFraction=Fight.Rate-1;
        Fight.Step(ref buffered,0,0);
        Check(buffered.P1.Mode==Motion.Guard && buffered.P1.Stamina==33 &&
            buffered.P1.RegenFraction==Fight.Rate-1,"buffered guard has no startup refund");

        var high=Match.New(Role.Ninja,Role.Ninja);
        high.P2.Style.Earn(240);
        high.P2.ParryLock=30;
        foreach(int cost in new[]{8,7,7,7,7})
        {
            Ticks(ref high,high.Stop,0,Key.Guard);
            high.P1=Fighter.New(Role.Ninja,high.P2.X-300,1);
            high.P1.Mode=Motion.Attack; high.P1.Skill=Skill.NJab;
            high.P1.Length=high.P1.Move.Total; high.P1.Age=high.P1.Move.Wind-1;
            var hit=Fight.Step(ref high,0,Key.Guard);
            Check(hit.Kind==Contact.Block && hit.GuardDelta==-cost,"SSS guard carries cost fractions");
        }
        Ticks(ref high,100,0,Key.Guard);
        Check(high.P2.Stamina==64,"SSS discount changes spending only");

        foreach(bool earlier in new[]{false,true})
        {
            var old=Match.New(Role.Val,Role.Verg,legacyGuardRegen:!earlier,legacyBladeReach:earlier);
            old.P2.Stamina=20;
            Ticks(ref old,60,0,Key.Guard);
            Check(old.LegacyGuardRegen && old.P2.LegacyGuardRegen && old.P2.Stamina==26,
                "DULI and earlier retain old guard recovery");
        }
    }

    static void Resources()
    {
        var m = Match.New();
        m.P1.Stamina = m.P2.Stamina = 20;
        Ticks(ref m, 60, 0, Key.Guard);
        Check(m.P1.Stamina == 65 && m.P2.Stamina == 20, "rest but no passive guard recovery");
        m = Close();
        Check(UntilContact(ref m, Key.K, Key.Guard).Kind == Contact.Block &&
            m.P2.Stamina == 92 && m.P2.Shield == 591 && m.P2.Hp == m.P2.MaxHp, "block spends eight and chips shield");
        Ticks(ref m, 14, 0, Key.Guard);
        Check(m.P2.Stamina == 92, "block-stun lockout");
        m = Close();
        m.P2.Stamina = 8; m.P2.RegenDelay = 30; m.P2.Shield = 3;
        var chip=UntilContact(ref m, Key.K, Key.Guard);
        Check(chip.Kind == Contact.Block && chip.ShieldDamage==3 && chip.HpDamage==6 &&
            m.P2.Stamina == 0 && m.P2.Shield == 0 && m.P2.Hp == m.P2.MaxHp - 6,
            "last eight stamina block, shield absorbs chip before health");
        m = Close();
        m.P2.Stamina = 3; m.P2.RegenDelay = 30;
        Check(UntilContact(ref m, Key.J, Key.Guard).Kind == Contact.Break &&
            m.P2.Stamina == 0 && m.P2.Shield == 569 && m.P2.Hp == m.P2.MaxHp &&
            m.P2.Mode == Motion.Broken && m.P2.Length == 40, "exhausted guard breaks and takes full hit");
        m = Close();
        m.P2.Stamina = 38;
        m.P2.RegenDelay = 30;
        Ticks(ref m, 4, Key.J);
        Check(UntilContact(ref m, Key.J, Key.Guard).Kind == Contact.Parry &&
            m.P2.Stamina == 48 && m.P2.Shield == 600 && m.P2.Style.Points > 0, "precise guard refund");
        m = Close();
        m.P2.Stamina = 0; m.P2.RegenDelay = 30;
        Ticks(ref m, 4, Key.J);
        Check(UntilContact(ref m, Key.J, Key.Guard).Kind == Contact.Parry &&
            m.P2.Stamina == 10 && m.P2.Shield == 600 && m.P2.Hp == m.P2.MaxHp, "parry at zero stamina");
        m = Close();
        m.P2.X = Fight.Right;
        m.P1.X = Fight.Right - 220;
        Ticks(ref m, 15, Key.J, Key.Dodge);
        Check(m.P2.Perfect && m.P2.Power==3 && m.P2.Stamina == 88 && m.P2.Hp == m.P2.MaxHp, "live blade refunds once");
        m = Match.New();
        Ticks(ref m, 11, Key.J, Key.Dodge);
        Check(m.P2.Stamina == 80 && !m.P2.Perfect && m.P1.Style.Points == 0, "no reward for empty air");
        m = Close();
        UntilContact(ref m, Key.J, 0);
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Stamina == 95, "same key link free");
        UntilContact(ref m, Key.K, 0);
        Check(m.P1.Stamina == 90, "pay for new button and regain five on finish");
        m = Close();
        m.P1.Stamina = 0;
        Fight.Step(ref m, Key.K, 0);
        Check(!m.P1.Attacking, "no heavy at zero");
        UntilContact(ref m, Key.J, 0);
        Ticks(ref m, 15, Key.L);
        Check(m.P1.Skill == Skill.Cut && m.P1.Stamina < 5, "free light, no unfunded switch");
        m = Match.New();
        Fight.Step(ref m, Key.Right, 0); Fight.Step(ref m, 0, 0); Fight.Step(ref m, Key.Right, 0);
        Check(m.P1.Stamina == 92, "dash cost");
        m = Match.New();
        m.P1.Stamina = 14;
        Ticks(ref m, 1, Key.Dodge);
        Check(m.P1.Free, "dodge cost required");
    }

    static void Cancels()
    {
        var m = Close();
        Fight.Step(ref m, Key.L, 0);
        var e = Fight.Step(ref m, Key.Dodge, 0);
        Check(e.Cancels == 1 && m.P1.Stamina == 65 && m.P1.Mode == Motion.Evade, "startup cancel");
        m = Close();
        Ticks(ref m, 6, Key.J);
        e = Fight.Step(ref m, Key.Right | Key.Dodge, 0);
        Check(e.Kind == Contact.Hit && e.Cancels == 0 && m.P1.Stamina == 95, "active blade committed");
        Ticks(ref m, m.Stop + 3);
        Check(m.P1.Attacking && m.P1.Age == 9, "cannot dodge active frames");
        e = Fight.Step(ref m, 0, 0);
        Check(e.Cancels == 1 && m.P1.Stamina == 70 && m.P1.Direction == 1, "buffered directional cancel");
        m = Close();
        UntilContact(ref m, Key.K, Key.Guard);
        Ticks(ref m, 8, Key.Dodge, Key.Guard);
        Check(m.P1.Stamina == 55 && m.P1.Mode == Motion.Evade, "blocked cancel");
        m = Close();
        m.P1.Stamina = 29;
        UntilContact(ref m, Key.J, 0);
        Ticks(ref m, 9, Key.Dodge);
        Check(m.P1.Attacking && m.P1.Stamina == 24, "no partial payment");
        m = Match.New();
        Ticks(ref m, 9, Key.J);
        Ticks(ref m, 14, Key.Dodge);
        Check(m.P1.DodgeLock == 0 && m.P1.Free, "no whiff cancel");
        m = Close();
        UntilContact(ref m, Key.J, 0);
        UntilContact(ref m, Key.J, 0);
        Ticks(ref m, 9, Key.J);
        Check(m.P1.Move.Ender, "entered ender");
        Ticks(ref m, 2, Key.Dodge);
        Check(m.P1.Attacking, "committed finish");
        UntilContact(ref m, 0, 0);
        Ticks(ref m, 16, Key.Dodge);
        Check(m.P1.Attacking && m.P1.Stamina == 100, "no ender recovery cancel");
    }

    static Match ThreeHits(bool wall, bool holdEarly = false)
    {
        Match m = Close();
        m.P1.EnergyUnits = Fight.EnergyUnit;
        m.P2.EnergyUnits = 2 * Fight.EnergyUnit;
        if (wall) { m.P1.X = Fight.Right - 220; m.P2.X = Fight.Right; }
        UntilContact(ref m, Key.J, 0);
        UntilContact(ref m, Key.K, Key.Guard);
        Check(!m.P2.CanEscape(m.P1), "too soon");
        UntilContact(ref m, Key.J, holdEarly ? Key.Guard : 0);
        Check(m.P2.CanEscape(m.P1) && !m.P2.EscapeQueued, "third hit opens escape");
        return m;
    }

    static void Protection()
    {
        var m = ThreeHits(false, true);
        Ticks(ref m, 11, Key.L, Key.Guard);
        Check(m.P2.EscapeReady && m.P1.Chasing, "holding guard never spends escape");
        Fight.Step(ref m, Key.L, 0);
        Check(Fight.Step(ref m, Key.L, Key.Guard).Kind == Contact.Escape, "fresh guard on pursuit");
        foreach (bool corner in new[]{false,true})
        {
            m = ThreeHits(corner);
            m.P2.Stamina = 0;
            int hp = m.P2.Hp, score = m.P1.Style.Points, attackerEnergy = m.P1.EnergyUnits;
            var shortOnPower = m;
            shortOnPower.P2.EnergyUnits = Fight.EnergyUnit - 1;
            Fight.Step(ref shortOnPower, Key.L, Key.Guard);
            Check(shortOnPower.P2.EscapeWindow(shortOnPower.P1) && !shortOnPower.P2.EscapeQueued &&
                shortOnPower.P2.EnergyUnits == Fight.EnergyUnit - 1, "one unit short cannot queue escape");
            Fight.Step(ref m, Key.L, Key.Guard);
            Check(m.P2.EscapeQueued && m.P2.EscapeReady && m.P2.EnergyUnits == 2 * Fight.EnergyUnit, "tap saved during freeze");
            var copy = m;
            Ticks(ref m, 5);
            Check(!m.P2.EscapeReady && m.P1.EscapeReady && m.P1.Combo == 0 &&
                m.P1.EnergyUnits == attackerEnergy && m.P2.EnergyUnits == Fight.EnergyUnit &&
                m.P2.EscapeCooldown == Fight.EscapeCooldownFrames && m.P1.Style.Points == score &&
                m.P2.Hp == hp && m.P2.Stamina == 0, "escape spends only the defender's power");
            Ticks(ref m, 22);
            Check(m.P1.Free && m.P2.Free && m.P2.X - m.P1.X >= 1000, "space at wall after escape");
            Ticks(ref copy, 27);
            Check(copy.Equals(m), "escape rewind");
            var again = ThreeHits(corner);
            again.P2.EnergyUnits = m.P2.EnergyUnits;
            again.P2.EscapeCooldown = m.P2.EscapeCooldown;
            Ticks(ref again, 12, Key.L, Key.Guard);
            Check(again.P1.Chasing && !again.P2.EscapeQueued && again.P2.EnergyUnits == Fight.EnergyUnit,
                "cooldown prevents a second escape");
            Ticks(ref m, m.P2.EscapeCooldown - 1);
            Check(m.P2.EscapeCooldown == 1 && !m.P2.EscapeReady, "last cooldown frame");
            Fight.Step(ref m, 0, 0);
            Check(m.P2.EscapeReady, "cooldown expires");
            again = ThreeHits(corner);
            again.P2.EnergyUnits = m.P2.EnergyUnits;
            again.P2.EscapeCooldown = m.P2.EscapeCooldown;
            Check(UntilContact(ref again, Key.L, Key.Guard).Kind == Contact.Escape &&
                again.P2.EnergyUnits == 0 && !again.P2.EscapeReady, "escape again at exact cost");
        }
        m = ThreeHits(false);
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Move.Ender && !m.P2.CanEscape(m.P1), "ender locks escape");
        Ticks(ref m, 12, 0, Key.Guard);
        Check(m.P2.EscapeReady, "late guard costs nothing");

        foreach (bool swap in new[]{false,true})
        foreach (int side in new[]{-1,0,1})
        {
            m = Close(swap);
            if (side == 1) { m.P1.X = Fight.Right - 220; m.P2.X = Fight.Right; }
            if (side == -1) { m.P1.X = Fight.Left + 220; m.P2.X = Fight.Left; }
            Check(!m.P2.EscapeReady && m.P2.Power == 0, "unfunded at round start");
            m.P2.Load = m.P2.LoadLimit - 100; m.P2.LoadQuiet = Fight.LoadDelay;
            foreach (Key key in new[]{Key.J,Key.K,Key.J,Key.L,Key.J,Key.K})
                UntilContact(ref m, key, m.P1.Combo == 0 ? Key.None : Key.Guard);
            Check(m.P1.Combo == 6 && m.P2.Staggered && m.P1.Style.Rank >= 4 &&
                (swap ? m.P2.Hp==2632 : m.P2.Hp==3000 && m.P2.Shield==380), "six hit damage");
            Ticks(ref m, m.Stop + 22, 0, Key.J);
            Check(m.P2.Staggered && m.P2.Drift.Height == 0 && !m.P2.Invincible &&
                Math.Abs(m.P1.X - m.P2.X) >= Fight.StaggerDistance + Fight.Gap, "stagger flight and corner recoil");
            var chase = m;
            for (int i = 0; i < 8 && !chase.P1.Free; i++) Fight.Step(ref chase, 0, 0);
            Key dir = chase.P1.X < chase.P2.X ? Key.Right : Key.Left;
            Fight.Step(ref chase, dir, 0); Fight.Step(ref chase, 0, 0);
            Ticks(ref chase, 9, dir);
            int prior = chase.P2.Hp + chase.P2.Shield;
            chase.P2.EnergyUnits = Fight.EnergyUnit;
            var bonus = UntilContact(ref chase, Key.L, 0);
            Check(bonus.StaggerHit && chase.P1.Combo == 7 && chase.P2.Invincible &&
                !chase.P2.CanBeChained && prior - chase.P2.Hp - chase.P2.Shield == (swap ? 56 : 33), "one manual stagger bonus");
            Check(!chase.P2.CanEscape(chase.P1), "cannot waste escape after stagger cashout");
            Ticks(ref chase, 30, Key.L, Key.Guard);
            Check(chase.P2.Free && chase.P2.Invincible && chase.P2.EscapeReady && !chase.P1.Chasing &&
                chase.P2.Hp + chase.P2.Shield == prior - (swap ? 61 : 33), "only burn continues during protection");
            Ticks(ref m, Fight.StaggerTime - 23, 0, Key.Guard);
            Check(m.P2.Staggered && !m.P2.Free, "cannot act during stagger");
            Fight.Step(ref m, 0, Key.Guard);
            Check(m.P2.Mode == Motion.Guard && m.P2.Invincible && m.P1.Combo == 0, "guard on recovery");
            m.P1.X = 680; m.P2.X = 900;
            var idle = m;
            Ticks(ref idle, 12);
            var protectedState = m;
            Ticks(ref protectedState, 12, Key.J);
            Check(protectedState.P2.Hp == idle.P2.Hp && protectedState.P2.Shield == idle.P2.Shield, "no hit during white flash");
            var attack = m;
            Fight.Step(ref attack, 0, Key.J);
            Check(attack.P2.Attacking && !attack.P2.Invincible, "offense ends protection");
            Ticks(ref m, 18, 0, Key.Guard);
            Check(!m.P2.Invincible && UntilContact(ref m, Key.J, Key.Guard).Kind == Contact.Block,
                "actual guard after wakeup");
        }
        // Keep natural recovery beyond the cap. Hit-stop and ordinary stun have different clocks.
        m = Close();
        m.P2.Mode = Motion.Stun;
        m.P2.Length = 4 * Fight.Rate;
        m.Stop = 4;
        Ticks(ref m, 4);
        Check(m.P2.StunTicks == 0, "hit-stop does not count toward continuous stun");
        Ticks(ref m, 2 * Fight.Rate);
        Check(m.P2.Stunned && !m.P2.Protected, "no recovery at the former two-second cap");
        Ticks(ref m, Fight.Rate - 1);
        Check(m.P2.Stunned && m.P2.StunTicks == 179, "stunned through frame 179");
        Fight.Step(ref m, 0, 0);
        Check(m.P2.Free && m.P2.Protected && m.P2.StunTicks == 0, "three-second continuous stun cap");
        m = ThreeHits(false);
        m.P2.StunTicks = Fight.StunLimit - 1;
        Ticks(ref m, 30, Key.L);
        Check(m.P2.Free, "continuous stun cap during pursuit");
        m = Close();
        UntilContact(ref m, Key.J, 0);
        int first = m.P1.Style.Points;
        Ticks(ref m, 34);
        m.P1.X = 680; m.P2.X = 900;
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Style.Points == first + first / 2, "repeated opener discount");
        int scoreBefore = m.P1.Style.Points;
        Ticks(ref m, m.Stop + 140);
        Check(m.P1.Style.Points < scoreBefore, "inactivity decay");
    }

    static void Timing()
    {
        var m = Close();
        Ticks(ref m, 6, Key.K);
        var e = Fight.Step(ref m, Key.Dodge, 0);
        Check(e.Cancels == 0 && m.P1.Attacking && m.P1.Stamina == 90, "heavy already committed");
        m = Close();
        Ticks(ref m, 3, Key.K);
        Fight.Step(ref m, Key.Right | Key.Dodge, 0);
        Ticks(ref m, 10);
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.CancelledAttack && m.P1.Crossed && !m.P1.EarlyCounter && !m.P1.Perfect,
            "cancel crossing alone cannot reattack");
        Ticks(ref m, 8);
        Check(!m.P1.Attacking && !m.P1.Invincible, "punishable dodge recovery");
        Fight.Step(ref m, 0, 0);
        Check(m.P1.Attacking, "buffer triggers only at frame 20");

        m = Close();
        m.P2.X = m.P1.X + 352;
        Ticks(ref m, 3, Key.K, Key.J);
        Fight.Step(ref m, Key.Dodge | Key.Right, 0);
        Ticks(ref m, 2);
        var replay = m;
        e = Fight.Step(ref m, 0, 0);
        Check(e.PerfectDodges == 1 && m.P1.CancelledAttack && m.P1.Perfect && m.P1.Crossed &&
            m.P1.Stamina == 78 && m.P1.Style.Points == 90, "blade breaks departing pose");
        Fight.Step(ref replay, 0, 0);
        Check(m.Equals(replay), "echo intersection replay");
        Ticks(ref m, m.Stop + 7);
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.Attacking && !m.P1.Invincible && m.P1.Lunging, "perfect counter frame 11");

        m = Match.New();
        Ticks(ref m, 12, Key.Dodge, Key.Dodge);
        Check(m.P1.Dodging && !m.P2.Dodging, "foreseen extends invulnerability");
        Ticks(ref m, 3);
        Check(!m.P1.Dodging, "foreseen expires");
        m = Match.New();
        Ticks(ref m, 17, Key.J);
        Fight.Step(ref m, Key.Guard, 0);
        Ticks(ref m, 3);
        Check(m.P1.Attacking && m.P1.GuardBuffer == 1, "guard never cancels recovery");
        Fight.Step(ref m, 0, 0);
        Check(m.P1.Mode == Motion.Guard && !m.P1.Perfect, "buffered guard without parry");
        m = Match.New();
        Ticks(ref m, 16, Key.J);
        Fight.Step(ref m, Key.Guard, 0);
        Ticks(ref m, 5);
        Check(m.P1.Mode == Motion.Idle, "early guard tap expires");
        m = Match.New();
        Ticks(ref m, 15, Key.Dodge);
        Ticks(ref m, 5, Key.Guard);
        Check(m.P1.Mode == Motion.Evade, "guard never skips dodge recovery");
        m = Close(true);
        UntilContact(ref m, Key.K, 0);
        UntilContact(ref m, Key.K, 0);
        Check(m.P2.Load == 75 && !m.P2.Staggered, "one kick no longer staggers");
        Ticks(ref m, m.Stop + Fight.LoadDelay);
        Check(m.P2.Load == 75, "pressure survives neutral");
        Ticks(ref m, 60);
        Check(m.P2.Load == 75 - Fight.LoadDecay, "quiet recovery");
        m = Close();
        m.P2.Load = m.P2.LoadLimit - 1;
        UntilContact(ref m, Key.J, 0);
        Check(!m.P2.Staggered && m.P2.Load == m.P2.LoadLimit, "poke cannot cause stagger");
        UntilContact(ref m, Key.J, 0);
        UntilContact(ref m, Key.J, 0);
        Check(m.P2.Staggered, "finisher spends full pressure");
        foreach (bool swap in new[]{false,true})
        foreach (int side in new[]{-1,0,1})
        {
            m = Close(swap);
            if (side == 1) { m.P1.X = Fight.Right - 220; m.P2.X = Fight.Right; }
            if (side == -1) { m.P1.X = Fight.Left + 220; m.P2.X = Fight.Left; }
            m.P1.Face = side < 0 ? -1 : 1;
            UntilContact(ref m, swap ? Key.J : Key.L, 0);
            Fight.Step(ref m,0,0);
            UntilContact(ref m,Key.K|Key.L,0);
            var hold = m;
            Ticks(ref hold, 48, Key.L);
            Check(hold.P2.Hp == m.P2.Hp - (swap ? 2 : 0) && hold.P2.Shield == m.P2.Shield && hold.P1.Free, "holding never auto-completes manual route");
            for(int i=2;i<4;i++)
            {
                Fight.Step(ref m, 0, 0);
                e = UntilContact(ref m, Key.L, 0);
                Check(e.Move1 == MoveBook.Manual(m.P1.Manual,i) && m.P1.Combo == i+1, "manual beat");
            }
            Check(m.P1.FullRoute && m.P1.Stamina == (swap ? 90 : 80) && !m.P2.Staggered &&
                (swap ? m.P2.Hp==2706 && m.P2.DefenseLevel==82 : m.P2.Hp==3000 && m.P2.Shield==398) &&
                m.P1.Power==10 && m.P1.PowerFraction==18, "four taps and finish reward");
        }
    }

    static void RabbitOnPass()
    {
        // At this distance the thrust moves beyond the old body position.
        // A side swap alone must open the route without granting a perfect dodge.
        foreach(bool swap in new[]{false,true})
        {
            var m=Close(swap);
            Key evade=Key.Dodge|(swap?Key.Left:Key.Right);
            var fx=Fight.Step(ref m,swap?Key.K:evade,swap?evade:Key.K);
            var f=swap?m.P2:m.P1;
            Check(fx.Pass==(swap?-1:1) && fx.PerfectDodges==0 && m.Stop==0 && !f.Perfect &&
                f.RabbitTime==48 && f.Eye==30 && f.Stamina==85 && f.Power==0,"early pass primes Rabbit only");
            Ticks(ref m,10);
            f=swap?m.P2:m.P1;
            Check(!f.EarlyCounter && f.RabbitTime==38,"pass respects dodge recovery");
            Fight.Step(ref m,swap?0:Key.J,swap?Key.J:0);
            f=swap?m.P2:m.P1;
            Check(f.Skill==Skill.Hare && f.Manual==Route.Rabbit && f.RabbitTime==0 &&
                f.Eye==30 && f.Stamina==80 && f.Power==0,"frame 11 Rabbit without shatter");
            Check(UntilContact(ref m,0,0).Kind==Contact.Hit,"early pass ring slash");
            Fight.Step(ref m,0,0);
            var last=UntilContact(ref m,swap?0:Key.J,swap?Key.J:0);
            f=swap?m.P2:m.P1;
            Check(last.Kind==Contact.Hit && f.FullRoute && f.Skill==Skill.Rabbit,"early pass second tap");
        }
        var old=Match.New(Role.Val,Role.Verg,legacyRabbit:true);
        old.P1.X=680; old.P2.X=900;
        Fight.Step(ref old,Key.Right|Key.Dodge,Key.K);
        Ticks(ref old,10);
        Fight.Step(ref old,Key.J,0);
        Check(old.P1.Skill==Skill.Cut,"DULA and older tapes keep ordinary J");
        var free=Close();
        Fight.Step(ref free,Key.Right|Key.Dodge,0);
        Check(free.P1.Crossed && free.P1.RabbitTime==0,"empty pass cannot prime Rabbit");
        var cancel=Close();
        Ticks(ref cancel,3,Key.K);
        Fight.Step(ref cancel,Key.Right|Key.Dodge,Key.K);
        Check(cancel.P1.CancelledAttack && cancel.P1.Crossed && cancel.P1.RabbitTime==0,"cancel needs a perfect dodge");
        var hot=Close();
        hot.P1.EyeHot=true;hot.P1.Eye=10;hot.P1.EyeTime=200;
        Ticks(ref hot,2,Key.Right|Key.Dodge,Key.K);
        Check(hot.P1.Crossed && hot.P1.RabbitTime==0,"overheated pass");
        var echo=Close();
        Fight.Step(ref echo,Key.Right|Key.Dodge,Key.J);
        Ticks(ref echo,6);
        Check(echo.P1.Perfect && echo.P1.Eye==24 && echo.P1.Stamina==93 && echo.P1.Power==3 &&
            echo.P1.RabbitTime==42,"later shatter pays once and does not restart Rabbit");
    }

    static void Extensions()
    {
        RabbitOnPass();
        var m = Match.New();
        m.P1.Stamina = 0;
        m.P1.RegenDelay = Fight.RestDelay;
        Ticks(ref m, Fight.RestDelay);
        Check(m.P1.Stamina == 0, "rest delay");
        Ticks(ref m, 30);
        int first = m.P1.Stamina;
        Ticks(ref m, 30);
        Check(first > 0 && m.P1.Stamina - first > first, "accelerating recovery");
        Fight.Step(ref m, Key.Dodge, 0);
        Check(m.P1.RegenAge == 0 && m.P1.RegenDelay == Fight.RestDelay, "spend resets acceleration");
        Ticks(ref m, 190);
        Check(m.P1.Stamina == 100, "rest cap");

        foreach (bool swap in new[]{false,true})
        foreach (int side in new[]{-1,0,1})
        foreach (var button in new[]{Key.J,Key.K,Key.L})
        foreach (var dir in new[]{-1,1})
        {
            m = Close(swap);
            m.P1.Power=swap ? 0 : Fight.MaxPower;
            var route = MoveBook.Select(m.P1.Role, dir, button);
            if (route == Route.None) continue;
            Check(route != Route.Rabbit, "no directional rabbit");
            if (side == 1) { m.P1.X=Fight.Right-220; m.P2.X=Fight.Right; }
            if (side == -1) { m.P1.X=Fight.Left+220; m.P2.X=Fight.Left; m.P1.Face=-1; }
            var key = (m.P1.Face * dir > 0 ? Key.Right : Key.Left) | button;
            UntilContact(ref m,key,0);
            for (int i=1;i<MoveBook.Length(route);i++)
            {
                Check(m.P1.Manual == route && m.P1.ManualStep == i, "route start "+route);
                Ticks(ref m,m.Stop+(m.P1.IsSuper?13:9));
                var hit = UntilContact(ref m, button, 0);
                Check(hit.Kind == Contact.Hit && m.P1.Combo == i+1 && hit.Move1 == MoveBook.Manual(route,i),
                    "last legal continuation "+route+" "+i);
            }
            Check(m.P1.FullRoute && m.P1.Move.Ender, "complete "+route);
        }
        m = Close();
        UntilContact(ref m,Key.L,0);
        Check(m.P1.Skill == Skill.Sweep && m.P1.Manual == Route.None, "L opens deer");
        m = Match.New();
        Ticks(ref m, 21, Key.Dodge);
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.Skill == Skill.Cut && m.P1.RabbitTime == 0 && m.P1.Power == 0, "empty dodge cannot grant rabbit");
        m = Close();
        Ticks(ref m,3,Key.K,Key.J);
        Fight.Step(ref m, Key.Right | Key.Dodge,0);
        Ticks(ref m,4);
        Check(m.P1.RabbitTime > 0, "perfect dodge primes rabbit");
        var timeout = m;
        Ticks(ref timeout, 60);
        Check(timeout.P1.RabbitTime == 0, "rabbit expires");
        Ticks(ref m, 9);
        UntilContact(ref m, Key.J, 0);
        Check(m.P1.Skill == Skill.Hare && m.P1.RabbitTime == 0, "J spends perfect rabbit");
        Fight.Step(ref m,0,0);
        UntilContact(ref m,Key.J,0);
        Check(m.P1.Skill == Skill.Rabbit && m.P1.FullRoute, "rabbit pass");
        foreach (var route in new[]{Route.Bullet,Route.Elephant,Route.Silence})
        {
            m = Close(route == Route.Silence);
            var open = route == Route.Silence ? Key.J : route == Route.Bullet ? Key.K : Key.L;
            var chord = route == Route.Bullet ? Key.J | Key.K : Key.K | Key.L;
            UntilContact(ref m,open,0);
            int cost = m.P1.Stamina;
            Fight.Step(ref m,0,0);
            Fight.Step(ref m,chord & ~open,0);
            Fight.Step(ref m,chord,0);
            UntilContact(ref m,0,0);
            Check(m.P1.Manual == route && m.P1.ManualStep == 2 && m.P1.Stamina == cost-10, "linked "+route);
        }
        m = Close();
        m.P1.Stamina = 16;
        UntilContact(ref m,Key.K,0);
        Fight.Step(ref m,0,0);
        Fight.Step(ref m,Key.J | Key.K,0);
        Ticks(ref m,11);
        Check(m.P1.Manual == Route.None && m.P1.Skill == Skill.Point && m.P1.Stamina < 10, "no unfunded branch");
        m = Close();
        UntilContact(ref m,Key.K,Key.K);
        Check(m.P1.Stamina == 96 && m.P2.Stamina == 96, "both recover six on clash");
        m = ThreeHits(false);
        Fight.Step(ref m,0,Key.Guard);
        Ticks(ref m,30);
        Check(m.P2.Shield == 501 && !m.P2.EscapeReady, "escape does not refill shield");
        m.P2.Shield = 80;
        m.P1.X=m.P2.X-220;
        int hp=m.P2.Hp;
        UntilContact(ref m,Key.J,0);
        Check(m.P2.Shield == 49 && m.P2.Hp == hp && m.P2.Stunned, "shield absorbs, keeps reaction");
        UntilContact(ref m,Key.J,0);
        Check(m.P2.Shield == 18 && m.P2.Hp == hp, "shield remains");
        UntilContact(ref m,Key.J,0);
        Check(m.P2.Shield == 0 && m.P2.ShieldLock==480 && m.P2.Hp == hp-32, "shield overflow");
    }

    static void SuperCorners()
    {
        foreach(int face in new[]{-1,1})
        foreach(bool cpu in new[]{false,true})
        foreach(bool late in new[]{false,true})
        {
            var m=Match.New(cpu);
            ref Fighter actor=ref (cpu?ref m.P2:ref m.P1);
            ref Fighter target=ref (cpu?ref m.P1:ref m.P2);
            actor.Power=Fight.MaxPower;
            actor.Face=face; target.Face=-face;
            target.X=face>0?Fight.Right:Fight.Left;
            actor.X=target.X-face*Fight.Gap;
            int swaps=0,hits=0;
            bool entered=false;
            for(int n=0;n<360;n++)
            {
                Key key=n==0?(face==1?Key.Left:Key.Right)|Key.J:0;
                if(actor.Confirm && !actor.FullRoute && (late ? actor.Age==actor.LinkEnd-1 : m.Stop==3))
                    key=Key.J;
                int old=actor.Face;
                var e=Fight.Step(ref m,cpu?0:key,cpu?key:0);
                Check(Math.Abs(actor.X-target.X)>=Fight.Gap && Math.Min(actor.X,target.X)>=Fight.Left &&
                    Math.Max(actor.X,target.X)<=Fight.Right,"wall limits during cross");
                if(old!=actor.Face)
                {
                    swaps++;
                    Check(actor.Skill==Skill.Impale && actor.Age<actor.Move.Wind && !actor.Spent &&
                        e.Kind==Contact.None && hits==3 && actor.Face==-face &&
                        actor.X==(face>0?Fight.Right:Fight.Left),"switch before thrust");
                    entered=true;
                }
                if(e.Kind==Contact.Hit)
                {
                    hits++;
                    if(hits==4) Check(entered && actor.Skill==Skill.Impale && target.Drift.Moving,"stab from behind");
                    if(hits==5)
                    {
                        Check(actor.Skill==Skill.Execute && (target.Drift.Next()*face)<0,"blast toward centre");
                        break;
                    }
                }
            }
            Check(hits==5 && swaps==1 && target.Hp==target.MaxHp-279 &&
                target.Shield==0 && actor.Ammo==5 && actor.AttackLevel==83 && actor.Power==0,"five hits at walls");
        }
    }

    static void CardRules()
    {
        var one = new Move("test",1,1,2,1,0,Move.MultiplierScale,0,0,0,0);
        var source = new FighterStats(attackLevel:100, attackPower:100);
        foreach(int gap in new[]{-6,-5,-3,-2,0,2,3,5,6})
        {
            int expected = gap<=-6 ? 98 : gap<=-3 ? 99 : gap>=6 ? 102 : gap>=3 ? 101 : 100;
            Check(Fight.Damage(source,new FighterStats(defenseLevel:100-gap),one)==expected,"level step "+gap);
        }
        var m = Close();
        var slots = new StatusView[PlatformEffects.Capacity];
        // Hundredths per clash, D through SSS. Use each fighter's rank before the clash.
        int[] normal = {100,103,106,109,112,115,118}, higher = {105,108,111,114,118,121,124};
        int earned1 = 0, earned2 = 0;
        for(int i=1;i<=29;i++)
        {
            m.P1.X=680; m.P2.X=900;
            earned1 += normal[m.P1.Style.Rank];
            earned2 += higher[m.P2.Style.Rank];
            // Future may shorten one startup. Match the live edges instead
            // of relying on the old three-frame pre-contact allowance.
            var pair=m;
            Fight.Step(ref pair,Key.J,Key.J);
            int delta=pair.P1.Move.Wind-pair.P2.Move.Wind;
            if(delta!=0)Ticks(ref m,Math.Abs(delta),delta>0?Key.J:0,delta<0?Key.J:0);
            Check(UntilContact(ref m,Key.J,Key.J).Kind==Contact.Clash,"repeat clash "+i);
            Check(m.P1.Power==earned1/100 && m.P1.PowerFraction==earned1%100 &&
                m.P2.Power==earned2/100 && m.P2.PowerFraction==earned2%100,"precise clash reward");
            if(i==29) Check(m.P2.EscapeReady && !m.P1.EscapeReady,"fraction crosses one stock");
            Check(PlatformEffects.Read(m.P1,slots)==4 && slots[0].Kind==StatusKind.Future &&
                slots[0].Amount==Math.Min(i,5) && slots[0].Remaining==m.P1.AdvantageTime && slots[1].Kind==StatusKind.Ammo,"future display");
            Ticks(ref m,50);
        }
        Check(m.P2.Power==34 && m.P2.PowerFraction==5,"ranked clash total");
        m.P1.X=680; m.P2.X=900;
        UntilContact(ref m,Key.J,0);
        UntilContact(ref m,Key.K,0);
        UntilContact(ref m,Key.J,0);
        int remainder=m.P2.EnergyRemainder;
        Check(UntilContact(ref m,Key.L,Key.Guard).Kind==Contact.Escape &&
            m.P2.EnergyCount==0 && m.P2.EnergyRemainder==remainder &&
            m.P2.Power==2 && m.P2.PowerFraction==58,"keep clash and damage fractions after escape");
        Check(m.P2.Shield==0 && m.P2.ShieldLock==0 && m.P2.CanResupply,
            "no free shield on escape after repeated starters");
        Ticks(ref m,m.Stop);
        m.Intro=3;
        Ticks(ref m,3);
        Check(m.P2.EscapeCooldown==300,"freeze and cut-in pause cooldown");
        m=Close(true);
        m.P1.Power=99;
        UntilContact(ref m,Key.J,Key.J);
        Check(m.P1.Power==100 && m.P1.PowerFraction==0,"cap fractional gain");
    }

    static void Signatures()
    {
        var m=Close();
        Check(m.P1.MaxHp==3000 && m.P2.MaxHp==3000 && m.P1.LoadLimit==600 && m.P2.LoadLimit==600,
            "stagger scales with max hp");
        SuperCorners();
        foreach(var key in new[]{Key.J,Key.K,Key.L})
        {
            m=Close();
            Fight.Step(ref m,Key.Left|key,0);
            Check(m.P1.Manual==0 && m.P1.Skill==m.P1.Kit.First(key),"no direct or unfunded branch "+key);
        }
        m=Close(true);
        Fight.Step(ref m,Key.Left|Key.L,0);
        Check(m.P1.Manual==0,"no shortcut to kick route");
        m=Close();
        Ticks(ref m,85,Key.J);
        Check(m.P1.Power==8 && m.P1.PowerFraction==12,"light route earns per hit and on finish");
        m=Close();
        Ticks(ref m,85,Key.L);
        Check(m.P1.Power==8 && m.P1.PowerFraction==12,"same charge for deer");
        m=Close();
        m.P1.Power=Fight.MaxPower-1;
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(!m.P1.IsSuper && m.P1.Power==99,"full power required");
        m=Close();
        m.P1.Power=Fight.MaxPower-3*Fight.HeavyPower;
        UntilContact(ref m,Key.K,0);
        Fight.Step(ref m,0,0);
        UntilContact(ref m,Key.J|Key.K,0);
        Check(m.P1.Power==97 && m.P1.PowerFraction==0,"partial branch charges per hit");
        Fight.Step(ref m,0,0);
        UntilContact(ref m,Key.K,0);
        Check(m.P1.Charged && m.P1.Power==Fight.MaxPower,"K branch reaches full charge");
        foreach(bool swap in new[]{false,true})
        {
            m=Close(swap);
            UntilContact(ref m,Key.K,Key.Guard);
            Check(m.P1.Power==0 && m.P2.Power==1,"block charges only defender");
            m=Close(swap);
            UntilContact(ref m,Key.J,Key.J);
            Check(m.P1.Power==1 && m.P2.Power==1 && m.P1.PowerFraction==(swap?5:0) &&
                m.P2.PowerFraction==(swap?0:5),"clash grants 1.05 to higher attack and 1.00 to lower attack");
            m=Close(swap);
            UntilContact(ref m,0,Key.J);
            Ticks(ref m,m.Stop+2);
            Check(m.P2.Power==Fight.PowerPerHit && m.P1.Power==0 && m.P1.PowerFraction==(swap?0:68),
                "hit stop awards once, only direct life loss charges defender");
        }
        m=Close();
        m.P1.Power=Fight.MaxPower; m.P1.Stamina=19;
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(m.Intro==0 && m.P1.Power==Fight.MaxPower,"failed activation keeps power");
        m=Close();
        m.P1.Power=Fight.MaxPower;
        Fight.Step(ref m,Key.Left|Key.J,0);
        Check(m.Intro==42 && m.P1.Power==0 && m.P1.Stamina==80,"pay on activation");
        var enemy=m;
        int remaining=m.Remaining;
        Ticks(ref m,42,Key.J,Key.Guard);
        Check(m.Remaining==remaining && m.P1.Age==0 && m.P2.Age==enemy.P2.Age,"camera freezes both");
        Check(UntilContact(ref m,0,Key.Guard).Kind==Contact.Block && m.P1.Power==0 &&
            m.P2.Hp==m.P2.MaxHp && m.P2.Shield==588,"block consumes and chips shield");
        m=enemy;
        Ticks(ref m,42);
        Ticks(ref m,6);
        var punish=UntilContact(ref m,0,Key.J);
        Check(punish.Source==-1 && punish.Armored && m.P1.IsSuper && m.P1.Power==0 && m.P1.PowerFraction==68,
            "armored opener consumes super and earns only damage taken");
        m=enemy;
        m.P2.X=Fight.Right;
        Ticks(ref m,90);
        Check(m.P1.Power==0 && m.P2.Shield<600 && m.P2.X==Fight.Right,"rush reaches far wall without dragging");
        m=enemy;
        UntilContact(ref m,Key.J,0);
        var miss=m;
        Ticks(ref miss,55,Key.J);
        Check(miss.P1.Power==0 && miss.P2.Hp==miss.P2.MaxHp && miss.P2.Shield==538,"held opener cannot chain");
        Ticks(ref m,55,Key.K);
        Check(m.P1.Power==0 && m.P2.Hp==m.P2.MaxHp && m.P2.Shield==538,"wrong key ends super");
        m=enemy;
        m.P2.EnergyUnits=Fight.EnergyUnit;
        for(int n=0;n<250 && !(m.P1.FullRoute && m.P1.Confirm);n++)
        {
            Fight.Step(ref m,m.P1.Confirm && m.Stop==3?Key.J:0,0);
            Check(!m.P2.CanEscape(m.P1),"no mid-super escape");
        }
        Check(m.P2.Hp==m.P2.MaxHp-279 && m.P2.Shield==0 && m.P2.Tremor==7 && m.P2.HotTremor &&
            m.P1.Power==0 && m.P1.Combo==5,"execution damage and persistent hot tremor");
        m=Match.New(Role.Val,Role.Val);
        m.P2.Power=Fight.MaxPower;
        Fight.Step(ref m,0,Key.Right|Key.J);
        Check(m.IntroSide==-1 && m.Intro==42 && m.P2.Power==0,"mirror cut-in");
    }

    static void StatusTimers()
    {
        var m=Close();
        var one=new Move("base",1,1,2,1,0,Move.MultiplierScale,0,0,0,0);
        Check(Fight.Damage(m.P1,m.P2,one)==96 && Fight.Damage(m.P2,m.P1,one)==117,
            "same power, level and direct damage passives");
        m.P1.OffenseUp.Apply(EffectSource.Palermo,6);
        m.P1.OffenseUp.Apply(EffectSource.Palermo,2);
        Check(m.P1.AttackLevel==83 && Fight.Damage(m.P1,m.P2,one)==98,"same source cap");
        m.P1.OffenseUp.Apply(EffectSource.Road,3);
        m.P1.OffenseUp.Apply(EffectSource.Road,3);
        Check(m.P1.AttackLevel==86 && Fight.Damage(m.P1,m.P2,one)==99,"distinct sources stack");
        UntilContact(ref m,Key.J,Key.J);
        Check(m.P2.PowerFraction==2,"clash reads live attack");
        Ticks(ref m,m.Stop+30);
        m.P1.OffenseUp.Apply(EffectSource.Palermo,2);
        Ticks(ref m,299);
        Check(m.P1.AttackLevel==86,"already capped still refreshes");
        Ticks(ref m,1);
        Check(m.P1.AttackLevel==77,"temporary levels expire together");

        m=Match.New(Role.Val,Role.Val);
        m.P2.Burn=5; m.P2.BurnTime=300; m.P2.Tremor=10; m.P2.TremorTime=300;
        m.Stop=5; m.Intro=4;
        Ticks(ref m,38);
        Check(m.P2.Hp==3000 && m.P2.BurnTime==271 && m.P2.TremorTime==271,"freeze pauses effects");
        Ticks(ref m,1);
        Check(m.P2.Hp==2995,"first burn tick");
        Ticks(ref m,270);
        Check(m.P2.Hp==2950 && m.P2.Burn==0 && m.P2.Tremor==9,"tenth tick before clear");
        Ticks(ref m,300);
        Check(m.P2.Hp==2950 && m.P2.Tremor==8,"only tremor continues");
        m=Match.New(Role.Verg,Role.Val);
        m.P1.X=m.P2.X-220;
        m.P2.Burn=5; m.P2.BurnTime=300;
        Ticks(ref m,22);
        UntilContact(ref m,Key.J,0);
        Check(m.P2.Burn==5 && m.P2.BurnTime==300,"burn refresh and cap");
        int hp=m.P2.Hp;
        Ticks(ref m,m.Stop+1);
        Check(m.P2.Hp==hp-5,"reapplication preserves pulse clock");

        m=Close();
        m.P2.Tremor=7; m.P2.TremorTime=300;
        UntilContact(ref m,Key.L,0);
        UntilContact(ref m,Key.L,0);
        var fx=UntilContact(ref m,Key.L,0);
        Check(fx.Bursts==2 && fx.BurstLoad==20 && fx.HotDamagePerBurst==30 && m.P2.Tremor==8,"10 layers twice, then consume two");
        m=Close(true);
        m.P1.HeatCooldown=1;
        m.P2.Shield=300;
        fx=UntilContact(ref m,Key.J,0);
        Check(m.P2.Hp==2970 && m.P2.Shield<300 && fx.HeatDamage==30 && m.P1.HeatCooldown==300,
            "heat bypasses absorption");
        Ticks(ref m,m.Stop+299);
        Check(m.P1.HeatCooldown==1,"heat window");
        Ticks(ref m,1);
        Check(m.P1.HeatCooldown==0,"heat reset");
        m=Close(true);
        m.P1.Shield=0; m.P1.ShieldLock=1;
        Ticks(ref m,Fight.Rate,Key.Special);
        Check(m.P1.ResupplyTicks==Fight.Rate-1 && m.P1.Shield==0,"last locked tick gives no progress");
        Ticks(ref m,1,Key.Special);
        Check(m.P1.Shield==600 && !m.P1.CanResupply,"cannot top off an active shield");
    }

    static void InterruptLastSupplyTick(bool swap)
    {
        var m = Close(swap);
        m.P1.Ammo = m.P1.Shield = 0;
        int wind = m.P2.Kit.GetMove(MoveBook.First(m.P2.Role, Key.J)).Wind;
        int duration = swap ? PlatformEffects.ResupplyTime : PlatformEffects.ReloadTime;
        Ticks(ref m, duration - wind - 1, Key.Special);
        Ticks(ref m, wind, Key.Special, Key.J);
        Check(m.P1.ResupplyTicks == duration - 1, "one tick left before resupply");
        var contact = Fight.Step(ref m, Key.Special, Key.J);
        Check(contact.Kind == Contact.Hit && m.P1.ResupplyTicks == 0 &&
            m.P1.Ammo == 0 && m.P1.Shield == 0, "hit takes priority over completing resupply");
    }

    static void GearChecks()
    {
        InterruptLastSupplyTick(false);
        InterruptLastSupplyTick(true);
        var m = Match.New(Role.Val, Role.Val);
        Check(m.P1.Ammo == 5 && m.P1.AttackLevel == 77 && m.P2.DefenseLevel == 85, "gear at spawn");
        var feint = m;
        Fight.Step(ref feint, Key.K, 0);
        Check(Fight.Step(ref feint, Key.Dodge, 0).Cancels == 1 && feint.P1.Ammo == 5, "feint saves ammo");

        // Mirror match, with the defender's +6 Heart defense and the same K input.
        var loaded = m;
        loaded.P1.X = 680; loaded.P2.X = 900;
        var hit = UntilContact(ref loaded, Key.K | Key.Special, 0);
        Check(hit.Move1 == Skill.Point && loaded.P1.Ammo == 4 && loaded.P1.Move.Wind == 8 &&
            loaded.P2.MaxHp - loaded.P2.Hp == 76, "boosted point");
        Check(UntilContact(ref loaded, Key.K | Key.Special, 0).Move1 == Skill.Pierce && loaded.P1.Ammo == 4,
            "holding W cannot spend twice");

        for (int i = 1; i <= 5; i++)
        {
            m.P1.X = Fight.Left;
            Fight.Step(ref m, Key.K | Key.Special, 0);
            Ticks(ref m, 40);
            Check(m.P1.Ammo == 5 - i && m.P2.Hp == m.P2.MaxHp, "one round per missed swing");
        }
        m.P2.X = m.P1.X + 220;
        var empty = m;
        Check(UntilContact(ref empty, Key.K | Key.Special, 0).Move1 == Skill.Point && empty.P1.Ammo == 0 &&
            empty.P2.MaxHp - empty.P2.Hp == 47, "empty point has no bonus");

        Ticks(ref m, Fight.Rate / 4, Key.Special);
        Check(m.P1.ResupplyTicks == Fight.Rate / 4 && m.P1.Ammo == 0, "reload in progress");
        var cutIn = m;
        cutIn.Intro = 3;
        Fight.Step(ref cutIn, Key.Special, 0);
        Check(cutIn.P1.ResupplyTicks == Fight.Rate / 4, "cut-in suspends reload");
        Fight.Step(ref cutIn, 0, 0);
        Fight.Step(ref cutIn, Key.Special, 0);
        Check(cutIn.P1.ResupplyTicks == 0, "cut-in release interrupts reload");
        var blocked = m;
        Check(UntilContact(ref blocked, Key.Special, Key.J).Kind == Contact.Hit &&
            blocked.P1.ResupplyTicks == 0 && blocked.P1.Ammo == 0, "being hit interrupts reload");
        Fight.Step(ref m, 0, 0);
        Check(m.P1.ResupplyTicks == 0, "release interrupts reload");
        Ticks(ref m, PlatformEffects.ReloadTime - 1, Key.Special);
        Check(m.P1.ResupplyTicks == PlatformEffects.ReloadTime - 1 && m.P1.Ammo == 0, "no early reload");
        Fight.Step(ref m, Key.Special, 0);
        Check(m.P1.Ammo == 5 && m.P1.ResupplyTicks == 0, "reload after uninterrupted supply");

        m = Match.New(Role.Val, Role.Val);
        m.P1.X = 680; m.P2.X = 900;
        Check(UntilContact(ref m, Key.L, 0).Move1 == Skill.Sweep && m.P2.Tremor == 2 && m.P2.Burn == 0, "former burn converts to tremor");
        Check(UntilContact(ref m, Key.L, 0).Move1 == Skill.Return && m.P2.Tremor == 4, "second tremor");
        var replay = m;
        hit = UntilContact(ref m, Key.L, 0);
        Check(hit.Move1 == Skill.Sever && hit.HotBurst && hit.HotDamagePerBurst == 12 && hit.BurstLoad == 8 && m.P2.Load == replay.P2.Load + 50 + 8 &&
            m.P2.Tremor == 2 && m.P2.HotTremor && m.P1.AttackLevel == 81, "both bursts use pre-hit tremor");
        Check(UntilContact(ref replay, Key.L, 0).Equals(hit) && replay.Equals(m), "burst replay");
        PersistentTremor(m);

        m = Close(true);
        Check(m.P1.Shield == 600, "initial blood shield");
        Check(m.P1.Kit.GetMove(Skill.Scorch).Multiplier == 3521 && MoveBook.Get(Skill.Scorch).Multiplier == 3353 &&
            m.P1.Kit.GetMove(Skill.Silence).Multiplier == 8400, "Vergilius card bonus, shared template unchanged");
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.Shield == 540 && m.P1.Hp == m.P1.MaxHp, "starter pays shield first");
        Check(UntilContact(ref m, Key.J, 0).HeatDamage == 30 && m.P1.Hp == m.P1.MaxHp, "first heat and no overheal");
        Check(UntilContact(ref m, Key.J, 0).HeatDamage == 15 && m.P1.Shield == 540, "repeat heat and free follow-up");
        m = Close(true);
        m.P1.Hp -= 200;
        m.P2.Hp = 80;
        UntilContact(ref m, Key.J, 0);
        Check(m.P2.Hp > 0 && m.P1.Hp == m.P1.MaxHp - 200 + (80 - m.P2.Hp) / 10, "heal from life lost");
        int beforeKO=m.P2.Hp;
        var kill=UntilContact(ref m, Key.J, 0);
        Check(kill.Kind == Contact.Hit && kill.HpDamage==beforeKO && kill.ShieldDamage==0 && m.P2.Hp == 0 &&
            m.P1.Hp == m.P1.MaxHp - 192, "heal carries fractions and excludes overkill");

        m = Match.New(true);
        m.P1.Shield = 20;
        Fight.Step(ref m, Key.J, 0);
        Check(m.P1.Shield == 0 && m.P1.Hp == m.P1.MaxHp - 40 && m.P1.ShieldLock == 480, "shield break and cost overflow");
        Ticks(ref m, 30);
        var low = m;
        low.P1.Hp = 1;
        Fight.Step(ref low, Key.J, 0);
        Check(low.P1.Attacking && low.P1.Hp == 1, "starter cost cannot kill");
        Ticks(ref m, 120, Key.Special);
        Check(!m.P1.CanResupply && m.P1.ResupplyTicks == 0 && m.P1.Shield == 0, "no shield progress during lock");
        Ticks(ref m, m.P1.ShieldLock);
        Check(m.P1.ShieldLock == 0 && m.P1.Shield == 0, "unlock does not grant shield");
        Ticks(ref m, Fight.Rate, Key.Special);
        Check(m.P1.Shield == 600 && m.P1.ResupplyTicks == 0, "one second to restore shield");
    }

    static void MeterAndGuard()
    {
        var m = Close(true);
        Check(m.P1.Kit.Stats.AttackPower == 100 && m.P2.Kit.Stats.AttackPower == 100, "roster base power");
        m.P1.Style.Earn(360);
        m.P2.Style.Earn(360);
        m.P1.Hp -= 200;
        var block = m;
        var fx = UntilContact(ref block, Key.J, Key.Guard);
        Check(fx.Kind == Contact.Block && fx.GuardDelta == -8 && block.P2.Hp == 2992 &&
            block.P2.Power == 1 && block.P2.PowerFraction == 18 && block.P1.Power == 0 &&
            block.P1.Hp == 2800 && block.P1.Shield == 540 && block.P1.HeatCooldown == 0 &&
            block.P2.Burn == 0 && block.P2.Load == 0 && !block.P1.Confirm,
            "ranked block: chip alone, no heat, leech, burn or confirmed hit");
        var broken = m;
        broken.P2.Stamina = 7;
        broken.P2.RegenDelay = 30;
        Check(UntilContact(ref broken, Key.J, Key.Guard).Kind == Contact.Break &&
            broken.P2.Hp == 2929 && broken.P2.Burn == 1 && broken.P2.PowerFraction == 80 &&
            broken.P1.Power == 2 && broken.P1.PowerFraction == 36,
            "broken guard: full damage and effects, meter only for 41 direct HP at pre-hit SSS");
        UntilContact(ref m, Key.J, 0);
        Check(m.P2.Hp == broken.P2.Hp && m.P2.Power == 0 && m.P2.PowerFraction == 80 &&
            m.P1.Power == 2 && m.P1.PowerFraction == 36 && m.P2.Style.Rank < Style.MaxRank,
            "SSS attack and hurt meter before rank drop");
        m = Close(true);
        m.P2.Shield = 300;
        UntilContact(ref m, Key.J, 0);
        Check(m.P2.Hp == 2970 && m.P2.Power == 0 && m.P2.PowerFraction == 0,
            "shield and heat do not fund escape");
        Ticks(ref m, 80);
        Check(m.P2.Power == 0 && m.P2.PowerFraction == 0, "burn does not fund escape");

        // Three single-HP leaks should earn five hundredths even after separate hits.
        m = Match.New(Role.Val, Role.Val);
        m.P1.X = m.P2.X - 220;
        foreach (var skill in new[] {Skill.Cut, Skill.Rise, Skill.Sever})
        {
            var move = m.P1.Kit.GetMove(skill);
            m.P2.Shield = Fight.Damage(m.P1, m.P2, move, 100 - 10 * m.P1.Combo) - 1;
            UntilContact(ref m, Key.J, 0);
        }
        Check(m.P2.Hp == 2997 && m.P2.Power == 0 && m.P2.PowerFraction == 5, "preserve hurt fractions");
    }

    public static string Run()
    {
        AirChecks();
        HitStopTiming();
        LinkFeedback();
        EnergyStocks();
        EyeAndHeart();
        AcceleratorRounds();
        BoostedFinish();
        StarterArmor();
        ExecutionArmor();
        ShieldAtLowHealth();
        BloodTearRules();
        BloodAndHeat();
        MeterAndGuard();
        StatusTimers();
        GearChecks();
        CardRules();
        Signatures();
        Extensions();
        Timing();
        Resources();
        GuardRecovery();
        Cancels();
        Protection();
        Spacing();
        Footwork();
        FreeCrossing();
        ManualFootwork();
        ManualFacing();
        EvadeFootwork();
        var m = Close();
        var e = UntilContact(ref m, Key.J, Key.J);
        Check(e.Kind == Contact.Clash && e.Source == 0 && m.P1.Future == 1 && m.P1.Hp == m.P1.MaxHp, "clash");
        for (int i = 0; i < 17; i++) Fight.Step(ref m, 0, 0);
        Check(m.P2.X - m.P1.X == Fight.Gap + 456 && m.P1.Riposte > 0, "tie recoil");
        e = UntilContact(ref m, Key.J, Key.J);
        Check(e.Kind == Contact.Clash && e.Source == 0 && m.P2.Length == m.P1.Length && m.P1.Future == 2, "future");
        Ticks(ref m, m.Stop + m.P1.AdvantageTime);
        Check(m.P1.Future == 1 && m.P1.AdvantageTime == PlatformEffects.FutureDuration, "future decays by one");
        Ticks(ref m, PlatformEffects.FutureDuration);
        Check(m.P1.Future == 0, "decay");
        m = Close();
        for (int i = 0; i < 4; i++) Fight.Step(ref m, Key.J, 0);
        e = UntilContact(ref m, Key.J, Key.Guard);
        Check(e.Kind == Contact.Parry && m.P2.Power==3 && m.P1.Power==0 && m.P2.Hp == m.P2.MaxHp, "parry");
        m = Close();
        e = UntilContact(ref m, Key.K, Key.Guard);
        Check(e.Kind == Contact.Block && m.P2.Stamina == 92 && m.P2.Shield == 591 && m.P2.Hp == m.P2.MaxHp, "guard");
        m = Close();
        m.P2.Stamina = 7; m.P2.RegenDelay = 30;
        Check(UntilContact(ref m, Key.K, Key.Guard).Kind == Contact.Break && m.P1.Power==3 && m.P2.Power==0 &&
            m.P2.Stamina==0 && m.P2.Shield==554 && m.P2.Mode == Motion.Broken && m.P2.Length==40, "break just below cost");
        m = Close();
        for (int i = 0; i < 24; i++) Fight.Step(ref m, Key.J, Key.Dodge);
        Check(m.P2.Hp == m.P2.MaxHp && m.P2.DodgeLock > 0, "dodge");
        m = Match.New();
        int start=m.P1.X;
        Fight.Step(ref m,Key.Left,0);
        Check(m.P1.X==start-18,"retreat pace");
        m = Match.New();
        Fight.Step(ref m, Key.Right, 0);
        Fight.Step(ref m, 0, 0);
        Fight.Step(ref m, Key.Right, 0);
        Check(m.P1.Mode == Motion.Dash && m.P1.X==Fight.Width/2-640+22+70, "dash");

        foreach (bool swap in new[]{false,true})
        foreach (var key in new[]{Key.J,Key.K,Key.L})
        {
            m = Close(swap);
            int hits = 0;
            for (int i = 0; i < 130; i++)
                if (Fight.Step(ref m, key, 0).Kind == Contact.Hit) hits++;
            int expected = key == Key.K || (swap && key == Key.L) ? 2 : 3;
            Check(hits == expected, "held " + swap + key + " got " + hits);
            if (key == Key.L && !swap) Check(m.P1.X > m.P2.X, "cross-up");
        }
        m = Close(true);
        UntilContact(ref m, Key.J, 0);
        Fight.Step(ref m, Key.K, 0);
        Check(UntilContact(ref m, 0, 0).Move1 == Skill.Burn, "buffer in freeze");
        e = UntilContact(ref m, Key.L, 0);
        Check(e.Move1 == Skill.Flow, "manual chain");
        e = UntilContact(ref m, Key.K, 0);
        Check(e.Move1 == Skill.Silence && m.Stop == 14, "kick");
        int x = m.P2.X, hp = m.P2.Hp;
        for (int i = 0; i < 14; i++) Fight.Step(ref m, 0, 0);
        Check(m.P2.X == x && m.P2.Hp == hp, "freeze");
        Fight.Step(ref m, 0, 0);
        Check(m.P2.X > x && m.P2.Hp == hp, "launch once");
        m = Close();
        m.P2.Shield = 0; m.P2.Hp = 1;
        UntilContact(ref m, Key.J, 0);
        for (int i = 0; i < 30; i++) Fight.Step(ref m, Key.J, 0);
        Check(m.Over && m.P2.Hp == 0, "KO");
        m = Match.New();
        m.Remaining = 1;
        Fight.Step(ref m, 0, 0);
        Check(m.Over, "timeout");

        m = Match.New();
        Check(m.P2.X-m.P1.X==1280, "opening space");
        for(int i=0;i<150;i++) Fight.Step(ref m,Key.Left,Key.Right);
        Check(m.P1.X==Fight.Left && m.P2.X==Fight.Right, "arena bounds");
        m.P1.X=Fight.Right-220;
        UntilContact(ref m,Key.L,0);
        Check(m.P1.X < m.P2.X && m.P2.X<=Fight.Right, "no wall cross");
        var bot = new Sparring(321);
        var aiViews = new StrategyViews();
        m = Match.New();
        Match past = default;
        // Allow the opening shield to break before checking for HP damage.
        var keys = new Key[Fight.Rate * 10];
        for (int i = 0; i < keys.Length; i++)
        {
            if (i == 97) past = m;
            aiViews.Read(m,out _,out var aiView);
            keys[i] = bot.Next(aiView);
            Fight.Step(ref m, i % 54 < 30 ? Key.Right : Key.J, keys[i]);
            Check(Math.Min(m.P1.X,m.P2.X)>=Fight.Left && Math.Max(m.P1.X,m.P2.X)<=Fight.Right,
                "free crossing stays inside arena");
        }
        Check(m.P1.Hp < m.P1.MaxHp || m.P2.Hp < m.P2.MaxHp, "AI engagement");
        for (int i = 97; i < keys.Length; i++)
            Fight.Step(ref past, i % 54 < 30 ? Key.Right : Key.J, keys[i]);
        Check(past.Equals(m), "snapshot playback");
        int paths=0;
        foreach (bool swap in new[]{false,true})
        foreach (var key in new[]{Key.J,Key.K,Key.L})
        {
            var test=Close(swap);
            Skill first=MoveBook.First(test.P1.Role,key);
            int count=Routes(test,first,key,1);
            paths+=count;
            test.P1.X=Fight.Right-220; test.P2.X=Fight.Right;
            Check(count==Routes(test,first,key,1), "right corner routes");
            test.P1.X=Fight.Left+220; test.P2.X=Fight.Left;
            Check(count==Routes(test,first,key,1), "left corner routes");
        }
        return "OK: "+paths+" tap routes at center and both walls, 5 rounds, W 42-tick reload and one-second shield, final-tick interruption, shield lock, heat, blood cost, burst, launch, late cancel, aerial pursuit, wall recoil, clash, advantage, decay, parry, block, break, dodge, dash, tap, hold, stop, stride replay, pass, rear counter, 6 held routes, side switch, input buffer, manual route, kick timing, KO, timeout, AI, rewind, stamina, style, cancel gates, card levels, fractional clash rewards, status snapshots, escape cooldown, wall reset, stagger chase protected recovery, guard buffer, perfect echo, decay, manual finish, ramp, shield, rabbit, shared starters, cinematic, payment, interruption, block, manual super, 2/3 meter, finisher and rank gains, guard chip, stamina threshold, mirrored wall pass before thrust and blast";
    }
}
