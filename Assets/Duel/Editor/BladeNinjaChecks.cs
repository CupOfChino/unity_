using System;
using Duel.Core;
using Trial = Duel.Core.BladeNinjaTrial;

public static class BladeNinjaChecks
{
    static void Check(bool ok, string scenario)
    {
        if (!ok) throw new InvalidOperationException("刀忍 · " + scenario);
    }

    // 以首次升龙命中为零点。演示、逐帧和手动按键走相同入口。
    public static Key CourseKeys(int t)
    {
        if(t==-7)return Key.Right|Key.K;
        if ((t >= -7 && t <= 0) || (t >= 102 && t <= 109)) return Key.K;
        if (t == 54 || t == 62 || t == 70 || t == 78 || (t >= 86 && t <= 96)) return Key.J;
        return t switch {
            4 => Key.J, 13 => Key.J, 22 => Key.L, 31 => Key.L,
            40 => Key.Left | Trial.Arrows, 46 => Trial.Twins, 113 => Key.K,
            123 => Trial.Ball, 132 => Key.Finale, _ => Key.None
        };
    }

    // 演示在十字斩后闪身，让幻影与真身分列木人两侧。
    public static Key DemoKeys(int t) =>
        t == 54 ? Key.Special : t == 55 ? Key.Right | Key.J : CourseKeys(t > 54 ? t - 1 : t);

    static Trial WithEcho()
    {
        var s=new Trial(1,2170);
        s.Step(Key.Special);
        return s;
    }

    static Trial Course(int through, int shift = 0, int release = 97, int from = 4)
    {
        var s = WithEcho();
        for (int t = -7; t <= through; t++)
        {
            int k = t < from + Math.Min(shift, 0) ? t : Math.Max(from - 1, t - shift);
            s.Step(k >= 86 && k < 102 ? (k < release ? Key.J : Key.None) : CourseKeys(k));
        }
        return s;
    }

    static void Wait(Trial s, int frames)
    {
        for (int i = 0; i < frames; i++) s.Step(Key.None);
    }

    static void Mirror()
    {
        var s = new Trial(3);
        int x = s.X;
        s.Step(Key.Special);
        Check(s.X == x + Trial.Distance && s.Face == 1 && s.EchoX == x && s.Energy == 2, "W 保持原朝向");
        Wait(s, 8);
        Check(s.Hp == 5000 && s.EchoAction == Trial.Move.Idle, "穿身不自动出手");
        s.Step(Key.Special);
        Check(s.Energy == 2 && s.EchoX == x, "W 不递归");
        s.Step(Key.J);
        Check(s.EchoAction == Trial.Move.Jab, "同拍复现");
        Wait(s, 5);
        Check(s.Hp == 4980 && s.Hits == 0 && s.EchoHits == 1 && s.Progress == 0, "背向挥空，幻影独立命中");
        Wait(s, 5);
        s.Step(Key.Left | Key.J);
        Wait(s, 5);
        Check(s.Face == -1 && s.EchoFace == 1 && s.Hp == 4910 && s.Hits == 1 && s.EchoHits == 2, "手动转身夹击");
        Wait(s, 16);
        s.Step(Key.None, -540);
        Check(s.EchoFace == -1 && s.EchoX == x, "木人过身，幻影原地转向");
        Wait(s, 179 - s.Frame);
        Check(s.EchoFrames == 1, "幻影第 180 帧");
        s.Step(Key.None);
        Check(s.EchoFrames == 0, "幻影按期消失");

        s = new Trial(3);
        s.Step(Key.Special);
        s.Step(Key.Left | Trial.Arrows);
        s.Step(Key.None, 180);
        s.Step(Key.None);
        Check(s.Hits == 0 && s.EchoHits == 0, "双方落矢都不追踪");
        s = new Trial(3);
        s.Step(Key.Special);
        Wait(s, 175);
        s.Step(Key.Left | Key.K);
        Wait(s, 7);
        Check(s.Hits == 1 && s.EchoHits == 0, "幻影消失后没有延迟伤害");
        s = new Trial(1, Fight.Right - Fight.Gap, Fight.Right);
        s.Step(Key.Special);
        Check(s.Energy == 1 && s.EchoFrames == 0, "墙边无落点不扣豆");
        s = new Trial(0);
        s.Step(Key.Special);
        Check(s.EchoFrames == 0, "零豆");
        s = new Trial();
        s.Step(Key.None, incoming: 2);
        s.Step(Key.Special);
        Check(s.Stunned && s.Energy == 1, "不能 W 解控");
        s.Step(Key.Guard);
        Check(!s.Stunned, "U 解控");

        // 起手先向左穿过木人。真身朝右打完整套，右侧幻影最终不会重复 F。
        s = new Trial(1, 2170);
        s.Step(Key.Special);
        for (int t = -7; t <= 162; t++)
        {
            s.Step(CourseKeys(t) | (t == -7 ? Key.Right : Key.None));
            if (t == 42) Check(s.EchoAction == Trial.Move.Rain, "同步神秘之矢");
            if (t == 128) Check(s.EchoAction == Trial.Move.Yo && s.Reward, "幻影复现球，真身确认");
            if (t == 132) Check(s.EchoFrames > 0 && s.EchoAction == Trial.Move.Idle, "不复制 F");
        }
        Check(s.Lethal && s.EchoHits > 0 && s.Hits == 17, "W 衔接完整连段，幻影不重复计数");
    }

    static void Continuous()
    {
        var s = WithEcho();
        int airAt = 0;
        for (int t = -7; t <= 162; t++)
        {
            // 每一帧尝试横移、格挡、普攻。即使漏出一帧，也会被反击打断。
            bool resist = t > 0;
            s.Step(CourseKeys(t), resist ? 540 : 0, block: resist, incoming: resist ? 2 : 0);
            if (t < 0) continue;
            Check(s.Controlled && !s.Stunned, "正常操作脱控 T" + t);
            if (t > 0 && t < 119) Check(s.TargetHeight > 0, "提前落地 T" + t);
            if (t < 119) Check(s.Target == 1900, "受控中移动 T" + t);
            if (t == 42 || t == 45 || t == 48) Check(s.RainContact, "落矢 T" + t);
            if (t == 119) Check(s.TargetHeight == 0, "砸地");
            if (t > 119) Check(s.TargetHeight > 0, "反弹后不能二次着地 T" + t);
            if (t == 123) Check(s.X == 2170 && s.Target < 1900, "落点外开始追击");
            if (t == 126) Check(s.X < 2000 && s.Target == 1720, "冲到反弹位置下方");
            if (t == 161) airAt = s.TargetHeight;
        }
        Check(s.TargetHeight == airAt && s.RainHits == 3 && s.Lethal, "空中斩杀");
        Check(Course(161, -1, from: 31).Lethal && !Course(160, -2, from: 31).Lethal, "合鞘当帧可穿身");
        foreach (var (start, slack) in new[] { (31,1), (40,2), (46,2), (54,6), (62,6), (123,1), (132,6) })
        {
            Check(Course(162 + slack, slack, from: start).Lethal, "最后一帧能接 " + start);
            Check(!Course(163 + slack, slack + 1, from: start).Lethal, "迟一帧断连 " + start);
        }
        s = Course(36);
        for (int t = 37; t < 45; t++) s.Step(Key.None);
        s.Step(Key.None, incoming: 2);
        Check(s.Stunned && !s.Controlled && s.Progress == 0, "穿身后漏掉剑雨就会脱控");
        s = Course(42);
        s.Step(Key.None, escape: true);
        Wait(s, 7);
        Check(!s.Controlled && s.RainHits == 1 && s.Progress == 0, "解控后余下剑雨不能自动续控");
    }

    static Trial SlowCourse(int delay)
    {
        // 每对岚刀都在最晚一拍接，F 也在 +10 触发。松刀再晚一帧就会碰到保护。
        var s = Course(50);
        for (int t = 51; t <= 198 + delay; t++)
        {
            Key input = Key.None;
            if (t < 116) { if (t >= 60 && (t - 60) % 14 == 0) input = Key.J; }
            else if (t < 126 + delay) input = Key.J;
            else if (t < 162 + delay) input = CourseKeys(t - 30 - delay);
            else if (t == 168 + delay) input = Key.Finale;
            s.Step(input);
        }
        return s;
    }

    static void Storm()
    {
        var demo = new Trial(1);
        for (int t = -7; t <= 163; t++)
        {
            demo.Step(DemoKeys(t));
            if (t == 59) Check(demo.X < demo.Target && demo.Target < demo.StormX && demo.StormCuts == 2, "演示两侧回斩");
        }
        Check(demo.Lethal, "编辑器演示换边后完成科目一");
        var s = Course(50);
        for (int t = 51; t <= 90; t++)
        {
            s.Step(CourseKeys(t));
            if (t < 55) continue;
            int n = t - 55;
            Check(s.StormCuts == 2 * (n / 8) + (n % 8 < 3 ? 1 : 2), "双侧刀序 T" + t);
            Check(s.StormX == s.EchoX && s.Controlled && s.Energy == 0, "W 延迟回斩");
        }
        Check(s.Progress == 8 && s.Hp == Course(50).Hp - 90, "五次 J 十刀共用原伤害");
        s = Course(54);
        for (int i = 0; i < 10; i++) s.Step(Key.J);
        Check(s.StormCuts == 2 && s.Progress == 7, "按住不自动连发");
        s = Course(55);
        s.Step(Key.None, escape: true);
        Wait(s, 4);
        Check(!s.Controlled && s.StormX < 0 && s.Hp == Course(50).Hp - 9, "解控取消幻影补刀");
        s = Course(86);
        Wait(s, 4);
        Check(s.StormCuts == 10 && s.Progress == 0, "第五下点按可以出完十刀");
        s = Course(89);
        Wait(s, 1);
        Check(s.Progress == 0 && s.StormCuts == 10, "第五下提前放开不自动精准");
        Check(!Course(162, 0, 96).Lethal, "早一帧松手");
        Check(SlowCourse(1).Lethal, "第 179 个控制帧仍能命中");
        s = SlowCourse(2);
        Check(!s.Lethal && s.Energy == 3 && s.Hp > 0, "预计第 180 个控制帧首刀，拒绝启动并保留豆");
    }

    static Match Matchup(int distance=270)
    {
        var m=Match.New(Role.Ninja,Role.Val,true,seed:123);
        m.P1.X=1680; m.P2.X=m.P1.X+distance;
        return m;
    }

    static Feedback Tick(ref Match m,Key a=0,Key b=0)
    {
        while(m.Stop>0)Fight.Step(ref m,m.P1.Previous,m.P2.Previous);
        return Fight.Step(ref m,a,b);
    }

    // T170/T175/T197 denote the frame on which the blade catches the target.
    // Inspect the impact itself without Tick consuming the rest of the cut-in.
    static Feedback Shatter(ref Match m)
    {
        int side=m.SeverSide, hp=m.P1.Hp+m.P2.Hp;
        Check(side!=0 && m.SeverAge==0 && m.Stop==126 && !m.Knockout,"收刀起始帧");
        for(int i=1;i<106;i++)
        {
            var wait=Fight.Step(ref m,0,0);
            Check(m.SeverSide==side && m.SeverAge==i && wait.Kind==Contact.None &&
                wait.HpDamage==0 && m.P1.Hp+m.P2.Hp==hp,"碎裂前不结算");
        }
        var hit=Fight.Step(ref m,0,0);
        Check(m.SeverAge==106 && m.Stop==20 && hit.Kind==Contact.Hit && hit.Source==side &&
            hit.HpDamage>0 && hit.HpDamage==hp-m.P1.Hp-m.P2.Hp,"第 106 帧碎裂并结算");
        return hit;
    }

    static void BallWind()
    {
        foreach(bool legacy in new[]{false,true})
        {
            var m=Match.New(Role.Ninja,Role.Val,seed:123,legacyDimension:legacy);
            m.P1.X=1680; m.P2.X=1950;
            m.P1.EnergyUnits=Fight.EnergyUnit;
            for(int t=-14;t<=139;t++)Tick(ref m,PairedKeys(t));
            var idle=m;
            Tick(ref idle);
            var tired=m;
            tired.P1.Stamina=0;
            tired.P1.RegenDelay=5;
            Tick(ref tired,Key.Finale);
            Check(idle.P2.Length==21 && !idle.P1.BladeFinale && tired.P2.Length==idle.P2.Length &&
                !tired.P1.BladeFinale && tired.P1.Charged,"不接 F 或耗体失败都不延长悠悠球");
            Tick(ref m,Key.Finale);
            int wind=legacy?10:30;
            Check(m.P1.N.Armed && m.P1.Skill==Skill.NExecute && m.P1.Move.Wind==wind &&
                m.P2.Length==21+wind-10,"追球 F 起手与 DULK 兼容");
            int count=m.P2.StunTicks;
            for(int i=1;i<=wind;i++)
            {
                var escape=m;
                escape.P2.EnergyUnits=Fight.EnergyUnit;
                Check(Tick(ref escape,0,Key.Guard).Kind==Contact.Escape &&
                    escape.SeverSide==0,"追球 F 起手期间保留解控 "+i);
                Tick(ref m);
                if(i<wind)Check(m.SeverSide==0 && m.P2.CanBeChained &&
                    m.P2.StunTicks==count+Math.Max(0,i-(wind-10)),"仅特写增量暂停保护计数 "+i);
            }
            Check(m.SeverSide==1 && m.P2.StunTicks==150,"追球 F 原控制帧锁定");
            Shatter(ref m);
            Check(m.P2.Hp==0,"追球 F 科目一结算");
        }
    }

    static void LiveSever()
    {
        var m=Match.New(Role.Ninja,Role.Val,seed:123);
        m.P1.X=1680; m.P2.X=1950;
        m.P1.EnergyUnits=Fight.EnergyUnit;
        for(int t=-14;t<170;t++)Tick(ref m,PairedKeys(t));
        m.P2.EnergyUnits=Fight.EnergyUnit;
        Check(m.P2.CanEscape(m.P1),"锁定前一帧仍能花豆解控");
        int hp=m.P2.Hp;
        var first=Tick(ref m);
        Check(first.Kind==Contact.None && first.HpDamage==0 && m.P2.Hp==hp &&
            m.P1.N.Armed && !m.P1.Confirm && m.SeverSide==1,"命中先锁定，不提前扣血");

        // A legal escape one frame earlier cannot become a command during
        // the close-up. Include post-KO frames and compare with idle inputs.
        m.P1.ParryLock=13; m.P1.DodgeLock=24; m.P1.EscapeCooldown=67;
        m.P2.ShieldLock=71; m.P2.HeatCooldown=35; m.P2.BloodTearLock=9;
        var quiet=m;
        int clock=m.Remaining;
        for(int i=1;i<=126;i++)
        {
            Key spam=i%2==1 ? Key.Guard|Key.Dodge|Key.Special|Key.J|Key.K|Key.Jump|Key.Finale : 0;
            var hit=Fight.Step(ref m,spam,spam);
            Fight.Step(ref quiet,0,0);
            Check(m.Remaining==clock && m.Stop==126-i && m.P1.ParryLock==13 &&
                m.P1.DodgeLock==24 && m.P1.EscapeCooldown==67 && m.P2.EscapeCooldown==0 &&
                m.P2.ShieldLock==71 && m.P2.HeatCooldown==35 && m.P2.BloodTearLock==9,
                "特写和碎裂尾帧冻结对局倒计时及冷却");
            Check(!m.P1.EscapeQueued && !m.P2.EscapeQueued && m.P1.Buffer==0 && m.P2.Buffer==0 &&
                m.P1.GuardBuffer==0 && m.P2.GuardBuffer==0,"特写按键不排队");
            Check(hit.Kind==(i==106?Contact.Hit:Contact.None) && hit.HpDamage==(i==106?hp:0) &&
                m.P2.Hp==(i<106?hp:0),"锁定后按解控无效，斩杀仅结算一次");
        }
        Check(m.SeverSide==0 && m.SeverAge==-1 && m.P1.Equals(quiet.P1) && m.P2.Equals(quiet.P2),
            "收刀结束后双方状态与未按键一致");

        foreach(bool legacy in new[]{false,true})
        {
            var duel=Match.New(Role.Ninja,Role.Val,legacySever:legacy);
            duel.P1.EnergyUnits=Fight.EnergyCapacity;
            var block=duel;
            for(int i=0;i<30;i++)Tick(ref block,i==0?Key.Finale:0,Key.Guard);
            Check(Tick(ref block,0,Key.Guard).Kind==Contact.Block && block.SeverSide==0,
                "普通格挡不进入收刀特写");
            for(int i=0;i<30;i++)Tick(ref duel,i==0?Key.Finale:0);
            var parry=duel;
            Check(Tick(ref parry,0,Key.Guard).Kind==Contact.Parry && parry.SeverSide==0,
                "完美格挡不进入收刀特写");
            var contact=Tick(ref duel);
            if(legacy)
            {
                Check(contact.Kind==Contact.Hit && duel.P2.Hp==2822 && duel.Stop==94 &&
                    duel.SeverSide==0,"DULE 普通 F 仍立即结算");
                var old=Match.New(Role.Ninja,Role.Val,legacySever:true);
                old.P1.X=1680; old.P2.X=1950; old.P1.EnergyUnits=Fight.EnergyUnit;
                for(int t=-14;t<155;t++)Tick(ref old,CleaveKeys(t));
                Check(Tick(ref old).Kind==Contact.Hit && old.Knockout && old.P1.N.Armed &&
                    old.Stop==94 && old.SeverSide==0,"DULE T155 重劈斩杀仍立即结算");
            }
            else
            {
                Check(contact.Kind==Contact.None && duel.P2.Hp==3000,"DULF 普通 F 锁定不扣血");
                Shatter(ref duel);
                for(int i=0;i<20;i++)Check(Fight.Step(ref duel,0,0).Kind==Contact.None,"普通 F 不重复结算");
                Check(duel.SeverSide==0 && duel.Stop==0 && duel.P2.Hp==2822,"普通 F 碎裂后收尾");
            }
        }
    }

    static void SeverOpener()
    {
        var m=Match.New(Role.Ninja,Role.Val);
        m.P1.EnergyUnits=m.P2.EnergyUnits=Fight.EnergyCapacity;
        for(int t=0;t<30;t++)Tick(ref m,t==0?Key.Finale:0);
        Tick(ref m,0,Key.Right|Key.J);
        Check(m.SeverSide==1 && m.P2.Skill==Skill.Sentence && m.P2.OpeningArmor>0,
            "处置与收刀锁定同帧启动");
        for(int i=0;i<Fight.SeverDuration;i++)
        {
            Check(m.SeverAge==i && m.Intro==0 && m.IntroSide==0 && m.P2.Age==0,
                "收刀期间处置不抢镜、不消耗前摇");
            Fight.Step(ref m,0,0);
        }
        Check(m.SeverSide==0 && m.P2.Hp>0 && m.P2.Hp<m.P2.MaxHp && m.P2.Skill==Skill.Sentence &&
            m.IntroSide==-1 && m.Intro==m.P2.IntroFrames && m.Intro>0,"霸体扛伤后完整播放处置特写");
        for(int i=m.Intro;i>0;i--)Fight.Step(ref m,0,0);
        Fight.Step(ref m,0,0);
        Check(m.Intro==0 && m.P2.Skill==Skill.Sentence && m.P2.Age==1,"处置特写只播一次");
    }

    static void SeverBloom()
    {
        var last=Match.New(Role.Verg,Role.Ninja);
        last.P1.Transformed=true;
        last.P1.Shield=0;
        last.P2.EnergyUnits=Fight.EnergyCapacity;
        // Arrange identical hits at the boundary and one action frame later.
        for(int i=0;i<Fight.BloomBoostDuration-31;i++)Tick(ref last);
        var expired=last;
        Tick(ref expired);
        for(int i=0;i<=30;i++)
        {
            Key key=i==0?Key.Finale:0;
            Tick(ref last,0,key);
            Tick(ref expired,0,key);
        }
        Check(last.SeverSide==-1 && last.P1.BloomBoostRemaining==1 &&
            expired.P1.BloomBoostRemaining==0,"末帧绽放加成保留到碎裂");
        var boosted=Shatter(ref last);
        var normal=Shatter(ref expired);
        Check(boosted.HpDamage==normal.HpDamage && expired.P1.EnergyUnits>0 &&
            last.P1.EnergyUnits==2*expired.P1.EnergyUnits && last.P1.BloomBoostRemaining==0 &&
            last.P1.EnergyGainMultiplier==1,"第 600 帧先按双倍结算受伤回气，再结束绽放加成");
    }

    static Key LiveKeys(int t)
    {
        if(t>=-14 && t< -2 || t>=102 && t<114)return Key.K;
        if(t==54 || t==62 || t==70 || t==78 || t>=86 && t<=96)return Key.J;
        return t switch {
            4 or 13 => Key.J, 22 or 31 => Key.L, 40 => Key.Left|Key.J|Key.L,
            46 => Key.K|Key.L, 120 => Key.K, 130 => Key.J|Key.K, 139 => Key.Finale, _ => 0
        };
    }

    static Key PairedKeys(int t,bool mirror=false)
    {
        if(t==40 && mirror)return Key.Right|Key.J|Key.L;
        if(t==54)return Key.Special;
        if(t==55)return (mirror?Key.Left:Key.Right)|Key.J;
        return LiveKeys(t>54?t-1:t);
    }

    static void LiveCourse()
    {
        var m=Matchup();
        m.P1.EnergyUnits=Fight.EnergyUnit;
        for(int t=-14;t<=170;t++)
        {
            Tick(ref m,PairedKeys(t));
            if(t>=0 && t<170)Check(m.P2.CanBeChained,"真连断点 "+t);
            if(t==0)Check(m.P2.Length==16 && m.P1.Skill==Skill.NRise && Fight.InterruptLevel(m.P1)==2,"短蓄 12+2");
            if(t==9)Check(m.P2.DefenseDown.Amount==4 && m.P1.Style.Points==105,"两刀叠层");
            if(t==18)Check(m.P2.DefenseDown.Amount==6 && m.P1.Style.Points==168,"三刀满层");
            if(t==91)Check(m.P1.N.Beats==5 && m.P1.N.Course==7,"第五对回斩");
            if(t==99)Check(m.P2.Length==25 && m.P1.Skill==Skill.NPerfect,"收鞘再挑");
            if(t==135)Check(!m.P1.Charged,"不提前补气");
            if(t==136)Check(m.P1.Charged && m.P2.Hp==2595 && m.P2.DefenseDown.Amount==6,"球命中补气");
            if(t==139)
            {
                var late=m;
                late.P2.StunTicks=170;
                Tick(ref late,Key.Finale);
                Check(late.P1.Charged && !late.P1.BladeFinale,"保护边界不白扣");
            }
            if(t==169)
            {
                var escape=m;
                escape.P2.EnergyUnits=Fight.EnergyUnit;
                Check(Tick(ref escape,0,Key.Guard).Kind==Contact.Escape && !escape.P1.N.Armed,"斩杀前一帧可解控");
            }
        }
        Shatter(ref m);
        Check(m.Knockout && m.P1.N.Armed && m.P1.EnergyUnits==0,"T170 斩杀");
        for(int i=0;i<180 && !m.Over;i++)Fight.Step(ref m,0,0);
        Check(m.Over,"斩杀正常结束");

        // No required starter. Pass and lift instead of the first K.
        m=Matchup();
        m.P1.EnergyUnits=Fight.EnergyUnit;
        for(int t=-9;t<=170;t++)Tick(ref m,t<0?Key.L:t==0?0:PairedKeys(t));
        Shatter(ref m);
        Check(m.Knockout && m.P1.N.Armed,"L 追挑自由起手");

        m=Matchup();
        m.P1.EnergyUnits=Fight.EnergyCapacity;
        for(int t=-14;t<=53;t++)
        {
            Key key=t<0?LiveKeys(t):t==4?Key.K:t==14?Key.J|Key.K:t==23?Key.Finale:0;
            Tick(ref m,key);
        }
        Shatter(ref m);
        Check(m.P1.Skill==Skill.NExecute && !m.P1.N.Armed && m.P1.Confirm && m.P2.Hp>2600,"短连自费 F 不斩杀");
    }

    // Keep the T170 route as a separate test. Here the second air J
    // stays held through the sheathing flash six ticks after contact.
    static Key AirFlowKeys(int t,bool mirror)
    {
        if(t<13)return PairedKeys(t,mirror);
        if(t<=24)return Key.J;
        if(t<30)return Key.None;
        if(t<129)return PairedKeys(t-8,mirror);
        Key forward=mirror?Key.Left:Key.Right;
        Key back=mirror?Key.Right:Key.Left;
        return t switch {
            129 => forward|Key.J, 139 => forward|Key.L, 148 => back|Key.K,
            158 => Key.J|Key.K, 167 => Key.Finale, _ => Key.None
        };
    }

    static void LiveAirFlow()
    {
        foreach(bool mirror in new[]{false,true})
        {
            var m=Match.New(mirror?Role.Val:Role.Ninja,mirror?Role.Ninja:Role.Val,seed:123);
            m.P1.X=1680; m.P2.X=1950;
            ref Fighter ninja=ref (mirror?ref m.P2:ref m.P1);
            ref Fighter target=ref (mirror?ref m.P1:ref m.P2);
            ninja.EnergyUnits=Fight.EnergyUnit;
            for(int t=-14;t<=197;t++)
            {
                Key key=AirFlowKeys(t,mirror);
                if(t==167 && !mirror)
                {
                    var latest=m;
                    Tick(ref latest);
                    Tick(ref latest);
                    var late=latest;
                    Tick(ref latest,Key.Finale);
                    for(int i=0;i<30;i++)Tick(ref latest);
                    Shatter(ref latest);
                    Check(latest.Knockout && latest.P1.N.Armed,"延迟两帧仍在 T199 斩杀");
                    Tick(ref late);
                    Tick(ref late,Key.Finale);
                    Check(!late.P1.BladeFinale && late.P1.Charged,"延迟三帧撞第 180 个控制帧 保护不扣豆");
                }
                if(t==144 || t==157 || t==197)
                {
                    var escape=m;
                    if(mirror)escape.P1.EnergyUnits=Fight.EnergyUnit;
                    else escape.P2.EnergyUnits=Fight.EnergyUnit;
                    var e=mirror?Tick(ref escape,Key.Guard,key):Tick(ref escape,key,Key.Guard);
                    var actor=mirror?escape.P2:escape.P1;
                    Check(e.Kind==Contact.Escape && !escape.Knockout && !actor.N.Armed &&
                        actor.N.Course==0,"空中换边路线解控 T"+t);
                }
                var hit=mirror?Tick(ref m,0,key):Tick(ref m,key);
                if(t==197)
                {
                    Check(hit.Kind==Contact.None && m.SeverSide==(mirror?-1:1),"T197 锁定镜头朝向");
                    hit=Shatter(ref m);
                }
                if(t>=0 && t<197)Check(target.CanBeChained,"空中换边断点 T"+t);
                Skill move=t switch {
                    26 or 107 => Skill.NPerfect, 125 => Skill.NRise, 135 => Skill.NSpin,
                    144 => Skill.NPass, 154 => Skill.NSlam, 163 => Skill.NBall,
                    197 => Skill.NExecute, _ => Skill.None
                };
                if(move!=Skill.None)Check(hit.Kind==Contact.Hit && ninja.Skill==move,"空中换边招式 T"+t);
                if(t==26)Check(ninja.Y==285 && target.Y==285,"空中松刀停身");
                if(t==144)Check(ninja.Y==390 && target.Y==390 && ninja.N.Course==9 &&
                    (mirror?ninja.X<target.X:ninja.X>target.X),"旋身再升 105 后穿身");
                if(t==154)Check(target.Y>0 && ninja.N.Course==10,"下砸命中保留下降过程");
                if(t==157)Check(target.Y==0 && ninja.Y==0,"下砸 +3 触地");
                if(t==158)Check(target.Y>0 && ninja.Skill==Skill.NBall,"触地次帧反弹追球");
                if(t==162)Check(!ninja.Charged && target.Y>0,"反弹后不提前补豆");
                if(t==163)Check(ninja.Charged && ninja.N.Course==11 && target.Y>0,"追球托空补满");
            }
            Check(m.Knockout && target.Hp==0 && ninja.N.Armed && ninja.EnergyUnits==0,"T197 斩杀");
        }
    }

    static void AirFlowBranches()
    {
        foreach(bool legacy in new[]{false,true})
        {
            var m=Match.New(Role.Ninja,Role.Val,seed:123,legacyBladeFlow:legacy);
            int lockTick=legacy?150:170;
            Key Input(int frame) => legacy && frame==97 ? Key.None : PairedKeys(frame);
            m.P1.X=1680; m.P2.X=1950; m.P1.EnergyUnits=Fight.EnergyUnit;
            for(int t=-14;t<=lockTick;t++)
            {
                if(t==30)
                {
                    // Cancel on the sheathe tick itself and move the whole suffix up one tick.
                    var early=m;
                    for(int k=31;k<=lockTick;k++)Tick(ref early,Input(k));
                    if(!legacy)Shatter(ref early);
                    Check(early.Knockout!=legacy && early.P1.N.Armed!=legacy,"合鞘当帧点 L 与 DULD 兼容");
                }
                if(t==59)
                {
                    // Only the first return comes from the wrong side. It still
                    // hits and holds the target, but cannot qualify a new tape.
                    var same=m;
                    int x=same.P1.N.EchoX;
                    same.P1.N.EchoX=same.P1.X;
                    Check(Tick(ref same).Kind==Contact.Hit && same.P1.N.StormReturned,"同侧回刀仍命中");
                    same.P1.N.EchoX=x;
                    for(int k=60;k<=136;k++)Tick(ref same,Input(k));
                    Check(same.P1.Skill==Skill.NBall && same.P1.Confirm && same.P1.Charged==legacy,
                        "五次回刀有一次同侧，完美路线不补豆，DULD 保留旧判定");
                    for(int k=137;k<=lockTick;k++)Tick(ref same,Input(k));
                    Check(same.Knockout==legacy && same.P1.N.Armed==legacy,"同侧回刀斩杀资格");
                }
                if(t==121)
                {
                    var tap=m;
                    for(int i=0;i<=5;i++)Tick(ref tap,i==0?Key.J:Key.None);
                    Check(tap.P1.Skill==Skill.NAir && tap.P1.Confirm &&
                        tap.P1.N.Course==(legacy?1:9),"再挑后普通空 J 保留进度与 DULD 兼容");
                    if(legacy)
                    {
                        var forward=m;
                        Tick(ref forward,Key.Right|Key.J);
                        Check(forward.P1.Skill==Skill.NAir,"DULD 再挑前 J 仍出空一");
                    }
                }
                Tick(ref m,Input(t));
                if(t==127 && legacy)Check(m.P2.Y==0,"DULD 下砸命中当帧触地");
            }
            if(!legacy)Shatter(ref m);
            Check(m.Knockout && m.P1.N.Armed,"T170 路线与 DULD T150 兼容");
        }
    }

    static void LiveBranches()
    {
        // Same position and attack time. Only the moves and force differ.
        foreach(var (skill,wind,opening,response,advantage) in new[] {
            (Skill.NJab,5,Key.J,Key.J,0), (Skill.NPass,5,Key.L,Key.J,0), (Skill.NPoke,7,Key.K,Key.J,0),
            (Skill.NRise,14,Key.K,Key.J,1), (Skill.NVoid,12,Key.Right|Key.L,Key.J,1), (Skill.NJab,5,Key.J,Key.K,-1)
        })
        {
            var duel=Matchup(300);
            Feedback outcome=default;
            for(int t=-15;t<=0;t++)
            {
                var one=t==-wind?opening:skill==Skill.NRise && t> -wind && t< -2?Key.K:
                    skill==Skill.NVoid && t==-13?Key.Left:Key.None;
                outcome=Fight.Step(ref duel,one,t==(response==Key.K?-11:-6)?response:Key.None);
            }
            Check(outcome.Move1==skill && outcome.Source==advantage,"拼刀等级 "+skill);
            if(advantage==0)
                Check(outcome.Kind==Contact.Clash && duel.P1.Hp==3000 && duel.P2.Hp==3000 &&
                    duel.P2.DefenseDown.Amount==0,"同级拼刀不叠破防 "+skill);
            else Check(outcome.Kind==Contact.Hit && outcome.WonClash && outcome.HpDamage>0 &&
                (advantage>0 ? duel.P2.Stunned : duel.P1.Stunned),"高等级打穿 "+skill);
        }
        var m=Matchup();
        for(int t=-14;t<=48;t++)
        {
            Key key=t<12?LiveKeys(t):t>=13 && t<26 || t>=31 && t<=36 || t>=42 && t<=46?Key.J:0;
            Tick(ref m,key);
            if(t==26)Check(m.P1.Skill==Skill.NPerfect && m.P1.Y==285,"空中第一次精准");
            if(t==36)Check(m.P1.Skill==Skill.NPerfect2 && m.P1.Style.Rank>=4,"连中升至 S");
        }
        Check(m.P1.Skill==Skill.NPerfect3 && m.P1.Confirm && m.P1.Y==285,"第三次精准握刀到亮鞘");
        m=Matchup();
        for(int i=0;i<=7;i++)Tick(ref m,i==0?Key.K:0);
        Check(m.P1.Skill==Skill.NPoke && m.P1.Confirm && !m.P2.Airborne,"点 K 鞘突");
        m=Matchup();
        m.P1.EnergyUnits=Fight.EnergyCapacity;
        for(int i=0;i<=14;i++)Tick(ref m,i==0?Key.Finale:0,i==3?Key.K:0);
        Check(m.P1.Stunned && m.P1.EnergyUnits<Fight.EnergyUnit,"近身重击打断 F");
        m=Matchup();
        for(int i=0;i<=5;i++)Tick(ref m,i==0?Key.J:0,Key.Guard);
        Check(m.P2.Mode==Motion.Block && m.P2.DefenseDown.Amount==0,"格挡不叠破防");
        m=Matchup();
        for(int t=-14;t<=149;t++)
        {
            Key key=LiveKeys(t);
            if(t==40)key=Key.J|Key.L;
            Tick(ref m,key);
        }
        Check(!m.Knockout && !m.P1.N.Armed && !m.P1.Charged,"穿身未回头，无法跳步领豆");
        m=Match.New(Role.Val,Role.Ninja,true);
        m.P1.X=1680; m.P2.X=1950;
        m.P2.EnergyUnits=Fight.EnergyUnit;
        for(int t=-14;t<=170;t++)Tick(ref m,0,PairedKeys(t,true));
        Shatter(ref m);
        Check(m.P1.Hp==0 && m.P2.N.Armed,"二号位镜像科目一");
    }

    static Key GroundStorm(int t,bool echo)
    {
        if(echo && t==-2)return Key.Special;
        if(t==0)return Key.J | (echo?Key.Left:Key.None);
        return t==9 || t==18 || t==31 || t==39 || t==47 || t==55 || t>=63 && t<=73?Key.J:0;
    }

    static void LiveStorm()
    {
        foreach(bool ground in new[]{true,false})
        foreach(bool echo in new[]{false,true})
        {
            var m=Matchup();
            if(echo)m.P1.EnergyUnits=Fight.EnergyUnit;
            int first=ground?32:echo?56:55;
            Key Tap(int t)=>ground?GroundStorm(t,echo):echo?PairedKeys(t):LiveKeys(t);
            for(int t=-14;t<first;t++)Tick(ref m,Tap(t));
            for(int beat=0;beat<5;beat++)
            {
                int at=first+beat*8;
                var real=Tick(ref m,Tap(at));
                Check(real.Kind==Contact.Hit && m.P1.BladeStorm && m.P1.N.Beats==beat+1 &&
                    m.P2.Length==5 && !m.P1.N.StormReturned,"岚刀真身五帧 "+at);
                var snap=m;
                int energy=m.P1.EnergyUnits,score=m.P1.Style.Points;
                for(int offset=1;offset<=7;offset++)
                {
                    var z=Tick(ref m,Tap(at+offset));
                    bool back=echo && offset==3;
                    Check((z.Kind==Contact.Hit)==back && (z.HpDamage>0)==back,"只在第三帧回斩");
                    if(back)Check(m.P1.N.StormReturned && m.P2.Length-m.P2.Age==15 &&
                        m.P1.EnergyUnits==energy && m.P1.Style.Points==score,"回斩续控，不重复得分与攒气");
                    Check(m.P2.CanBeChained==(echo || offset<5),"空隙核验 "+at+"+"+offset);
                }
                if(beat==4)continue;
                // Press dodge inside the opening. An active return closes that same opening.
                for(int i=1;i<=8;i++)Tick(ref snap,Tap(at+i),i==6?Key.Dodge:0);
                Check(echo?snap.P2.Stunned && snap.P1.Confirm:
                    snap.P2.Dodging && !snap.P1.Confirm && snap.P1.Combo==0,"第六帧实际闪避");
            }
            if(!ground)Check(m.P1.N.Course==(echo?7:0),"缺回斩不能保留科目一");
        }

        var atHit=Matchup();
        atHit.Training=false;
        atHit.P1.EnergyUnits=Fight.EnergyUnit;
        for(int t=-14;t<=56;t++)Tick(ref atHit,PairedKeys(t));
        foreach(int fail in new[]{0,1,2})
        {
            var m=atHit;
            if(fail==0)m.P1.N.EchoTicks=3;
            if(fail==1)m.P1.N.EchoX=Fight.Left;
            if(fail==2)m.P1.N.EchoY=1200;
            int hp=m.P2.Hp;
            for(int t=57;t<=61;t++)Tick(ref m,PairedKeys(t));
            Check(m.P2.Hp==hp && m.P2.Free && !m.P1.N.StormReturned && m.P1.N.Course==0,
                "回斩当帧重新校验幻影存续、距离与高度 "+fail);
        }
        var escaped=atHit;
        escaped.P2.EnergyUnits=Fight.EnergyUnit;
        int before=escaped.P2.Hp;
        Check(Tick(ref escaped,0,Key.Guard).Kind==Contact.Escape,"解控优先");
        for(int i=0;i<5;i++)Tick(ref escaped);
        Check(escaped.P2.Hp==before && escaped.P1.N.Course==0,"解控后取消待发回斩");

        var noEcho=Matchup();
        for(int t=-14;t<=149;t++)Tick(ref noEcho,LiveKeys(t));
        Check(!noEcho.Knockout && !noEcho.P1.N.Armed && noEcho.P1.N.Course==0,"免费穿身残影不参与岚刀");
    }

    static void LiveStats()
    {
        var m=Matchup();
        var n=m.P1;
        Check(n.Hp==3000 && n.AttackLevel==80 && n.DefenseLevel==81 && n.Speed==3,"基础面板");
        n.Style.Earn(40);
        Check(n.Style.Points==60 && n.AttackLevel==81,"评分加速与攻等");
        n.Style.Grace=0;
        for(int i=0;i<20;i++)n.Style.Tick();
        Check(n.Style.Points==50,"评分半速衰减");
        int saved=0;
        var repeat=n;
        for(int i=0;i<4096;i++)
        {
            n.Style.Points=repeat.Style.Points=300;
            n.Style.Hurt(); repeat.Style.Hurt();
            Check(n.Style.Points==repeat.Style.Points,"保分随机回放");
            if(n.Style.Points==300)saved++;
        }
        Check(saved>900 && saved<1150,"保分概率");
        m.P1.Style.Earn(160);
        for(int i=0;i<=5;i++)Tick(ref m,i==0?Key.J:0);
        Check(m.P1.EnergyUnits==840 && m.P2.DefenseLevel==83,"S 回气乘区及破防");
        for(int i=0;i<300;i++)Tick(ref m);
        Check(m.P2.DefenseDown.Amount==0,"破防 5 秒到期");
        m=Matchup();
        m.P1.Style.Earn(240);
        Check(m.P1.AttackLevel==86 && m.P1.Speed==6,"SSS 攻速");
        for(int i=0;i<=32;i++)
        {
            Tick(ref m,Key.K);
            if(i==12)Check(m.P1.Stamina==91,"SSS 两笔 5 点体力共扣 9");
            if(i==30)Check(Fight.InterruptLevel(m.P1)==3 && Fight.ResistanceLevel(m.P1,m.P2)==1,"满蓄挥刀");
        }
        Check(m.P2.Length==28,"满蓄控制 28 帧");
        m=Matchup();
        m.Training=false;
        m.P1.EnergyUnits=Fight.EnergyCapacity;
        Tick(ref m,Key.Finale,Key.K);
        Check(m.P1.BladeFinale && Fight.ResistanceLevel(m.P1,m.P2)==1,"独立 F 正面 1 级抗打断");
        for(int i=1;i<30 && m.P1.BladeFinale;i++)Tick(ref m);
        Check(m.P1.Stunned && !m.P1.BladeFinale && m.P1.EnergyCount==0 && m.P2.Hp==3000,
            "瓦伦希娜 K 打断独立 F，消耗的豆不返还");
        m=Matchup(1700);
        m.P1.EnergyUnits=Fight.EnergyCapacity;
        for(int t=0;t<=30;t++)Tick(ref m,t==0?Key.Finale:0);
        Shatter(ref m);
        Check(m.P1.Confirm && !m.P1.N.Armed && m.P2.Hp==2822 && m.P1.Invincible,"全屏普通大招");
        m=Matchup();
        m.P1.EnergyUnits=Fight.EnergyUnit;
        Tick(ref m,Key.Special);
        Check(m.P1.N.EchoTicks==180 && m.P1.N.EchoX==1680 && m.P1.X==2220 && m.P1.EnergyUnits==0,"W 原地留影");
        for(int t=0;t<=5;t++)Tick(ref m,t==0?Key.J:0);
        Check(m.P1.Face==1 && m.P1.Combo==0 && m.P1.Style.Points==0 && m.P2.Hp==2988,"幻影独中不替真身回头或刷分");
        for(int i=0;i<174;i++)Tick(ref m);
        Check(m.P1.N.EchoTicks==0,"幻影 180 帧");
    }

    // Start from the real J,J,J wind-up, then put the target across the
    // fighter on the last frame. The model must not turn on contact.
    static void GroundSpin(Match start,int dir)
    {
        Match Behind(int distance=270)
        {
            var p=start;
            p.Training=false;
            p.P2=Fighter.New(Role.Val,p.P1.X-dir*distance,dir);
            return p;
        }

        Check(start.P1.GroundSpin && start.P1.Age==4 && start.P1.Move.Active==1,"翻身劈仍为第 5 帧单次判定");
        foreach(int d in new[]{695,696})
        foreach(int y in new[]{Fight.BodyHeight,Fight.BodyHeight+1})
        {
            var p=Behind(d);
            p.P2.Y=y;
            var hit=Tick(ref p);
            Check(hit.Swing1 && (hit.Kind==Contact.Hit)==(d==695 && y==Fight.BodyHeight),"翻身劈后缘与高度边界");
        }
        var m=Behind();
        var e=Tick(ref m);
        Check(e.Kind==Contact.Hit && e.Source==1 && e.Direction==-dir && e.X==m.P2.X+dir*37 &&
            m.P1.Face==dir && m.P2.Face==dir && m.P1.Confirm && m.P1.Spent,"翻身劈背面受击与刀光方向");
        int bodyDamage=e.HpDamage;
        foreach(int wait in new[]{3,7})
        {
            var link=m;
            for(int j=0;j<wait;j++)
                Check(Tick(ref link).Kind==Contact.None && link.P1.Face==dir,"翻身劈只打一次且不翻面");
            Tick(ref link,Key.J);
            Check(link.P1.Skill==(wait==3?Skill.NEnd:Skill.NStorm) && link.P1.Face==-dir,"背面命中可转向续燃烧刀或岚刀");
            for(int j=0;j<10 && !link.P1.Confirm;j++)Tick(ref link);
            Check(link.P1.Confirm,"翻身劈续段命中");
        }
        m=Behind();
        (m.P1,m.P2)=(m.P2,m.P1);
        e=Tick(ref m);
        Check(e.Kind==Contact.Hit && e.Source==-1 && e.Direction==-dir && m.P2.Face==dir,"翻身劈换边来源");
        m=Behind();
        m.P1.N.EchoTicks=3; m.P1.N.EchoX=m.P2.X-dir*250;
        e=Tick(ref m);
        Check(e.Kind==Contact.Hit && e.HpDamage>bodyDamage && !m.P1.N.EchoOnly && e.Direction==-dir &&
            Tick(ref m).Kind==Contact.None,"翻身劈与分身仍合并一次结算");
        m=Behind(696);
        m.P1.N.EchoTicks=3; m.P1.N.EchoX=m.P2.X+dir*250;
        e=Tick(ref m);
        Check(e.Kind==Contact.Hit && m.P1.N.EchoOnly && e.Direction==-dir && !m.P1.Confirm,"分身单独命中方向");
        m=Behind();
        e=Tick(ref m,0,Key.Dodge);
        Check(e.Kind==Contact.None && e.PerfectDodges==2,"翻身劈背面完美闪避");
        foreach(bool parry in new[]{false,true})
        {
            m=Behind();
            if(!parry)m.P2.ParryLock=9;
            e=Tick(ref m,0,Key.Guard);
            Check(e.Kind==(parry?Contact.Parry:Contact.Block) && e.Direction==-dir,"翻身劈背面格挡");
            int a=m.P1.X,b=m.P2.X;
            Tick(ref m);
            Check((m.P1.X-a)*dir>0 && (parry || (m.P2.X-b)*dir<0),"翻身劈格挡后向外弹开");
        }
        m=Behind();
        m.P2.Mode=Motion.Attack; m.P2.Skill=Skill.Cut;
        m.P2.Length=m.P2.Move.Total; m.P2.Age=m.P2.Move.Wind-3;
        var early=m;
        Check(Tick(ref early).Kind==Contact.Hit,"前摇不是出刀，不能提前拼刀");
        m.P2.Age=m.P2.Move.Wind-1;
        e=Tick(ref m);
        Check(e.Kind==Contact.Clash && e.Swing2,"翻身劈背面拼刀");
        int x=m.P1.X,z=m.P2.X;
        Tick(ref m);
        Check((m.P1.X-x)*dir>0 && (m.P2.X-z)*dir<0,"翻身劈拼刀后两侧分开");
        m=Match.New(Role.Ninja,Role.Val,legacyGroundSpin:true);
        m.P1.X=start.P1.X; m.P1.Face=dir; m.P1.Mode=Motion.Attack; m.P1.Skill=Skill.NThird;
        m.P1.Age=4; m.P1.Length=m.P1.Move.Total;
        m.P2.X=m.P1.X-dir*270;
        Check(!m.P1.GroundSpin && Tick(ref m).Kind==Contact.None &&
            Match.New(Role.Ninja,Role.Val,legacySever:true).P1.LegacyGroundSpin,"DULF 及更早仅判前方");
    }

    static void BladeEdges()
    {
        foreach(int dir in new[]{1,-1})
        {
            Match Tip(Role actor,Role target,int offset=0)
            {
                var m=Match.New(actor,target);
                m.P1.X=1900; m.P2.X=m.P1.X+dir*900;
                m.P1.Face=dir; m.P2.Face=-dir;
                Tick(ref m,Key.J);
                for(int n=0;n<40 && m.P1.Age<m.P1.Move.Wind-1;n++)Tick(ref m);
                m.P1.Chasing=true; // Probe blade length alone, without first-step travel.
                m.P2.X=m.P1.X+dir*(m.P1.Move.Reach+m.P2.HurtHalfWidth+offset);
                return m;
            }
            // Ten independent contacts at the same verified tip distance.
            // Only two defender edges are live. Isolate timing from movement,
            // hit-stop and knockback so this is not a scripted ten-hit combo.
            int clashes=0, hits=0;
            for(int beat=0;beat<10;beat++)
            {
                var cut=Tip(Role.Val,Role.Val);
                cut.P2.Mode=Motion.Attack;
                cut.P2.Skill=Skill.Cut;
                cut.P2.Chasing=true;
                cut.P2.Length=cut.P2.Move.Total;
                bool same=beat%5==0;
                cut.P2.Age=cut.P2.Move.Wind-1-(same?0:1+beat%3);
                var contact=Tick(ref cut);
                if(contact.Kind==Contact.Clash && contact.Source==0)clashes++;
                if(contact.Kind==Contact.Hit && contact.Source==1 && contact.HpDamage>0)hits++;
                Check(same==(contact.Kind==Contact.Clash),"只拼本刀的有效帧 "+beat);
            }
            Check(clashes==2 && hits==8,"十刀中仅两次同时出刀 "+dir);
            var roles=new[]{Role.Val,Role.Verg,Role.Rien,Role.Ninja};
            foreach(Role actor in roles)
            foreach(Role target in roles)
            foreach(int offset in new[]{0,1})
            {
                var m=Tip(actor,target,offset);
                Check(m.P1.UsesHurtWidth && m.P2.HurtHalfWidth==(target==Role.Rien?55:target==Role.Ninja?85:50),
                    "躯干半宽 "+target);
                var hit=Tick(ref m);
                Check(hit.Swing1 && (hit.Kind==Contact.Hit)==(offset==0),"刀尖触边 "+actor+"/"+target+"/"+dir);
            }
            foreach(int offset in new[]{0,1})
            {
                bool edge=offset==0;
                var m=Tip(Role.Ninja,Role.Val,offset);
                var parry=m;
                Check((Tick(ref parry,0,Key.Guard).Kind==Contact.Parry)==edge,"刀尖完美格挡");
                var block=m;
                block.P2.ParryLock=10;
                Check((Tick(ref block,0,Key.Guard).Kind==Contact.Block)==edge,"刀尖普通格挡");
                Check((Tick(ref m,0,Key.Dodge).PerfectDodges==2)==edge,"刀尖完美闪避");
                m=Tip(Role.Val,Role.Val,offset);
                m.P2.Mode=Motion.Attack; m.P2.Skill=Skill.Cut; m.P2.Chasing=true;
                m.P2.Age=m.P2.Move.Wind-1; m.P2.Length=m.P2.Move.Total;
                Check((Tick(ref m).Kind==Contact.Clash)==edge,"刀尖拼刀不叠加两次修正");
                foreach(var role in new[]{Role.Val,Role.Ninja})
                {
                    m=Tip(role,Role.Val);
                    m.P2.X=m.P1.X-dir*(m.P2.HurtHalfWidth+offset);
                    Check((Tick(ref m).Kind==Contact.Hit)==edge,"刀根交叠与完全离身 "+role);
                }
                m=Tip(Role.Ninja,Role.Val);
                m.P2.X=m.P1.X+dir*900;
                m.P1.N.EchoX=m.P2.X+dir*(585+offset); m.P1.N.EchoTicks=4;
                Check((Tick(ref m).Kind==Contact.Hit)==edge && m.P1.N.EchoOnly==edge,"幻影单独触边");
                m=Matchup();
                m.Training=false;
                m.P2.X=m.P1.X+dir*(585+offset);
                var views=new StrategyViews();
                views.Read(m,out var self,out _);
                Check(((new Sparring(123).Next(self)&Key.J)!=0)==edge,"普通电脑能在刀尖起手");
            }
        }
        // Old tapes are not allowed to inherit the new body, blade or spin.
        var skills=new[]{Skill.NJab,Skill.NDraw,Skill.NThird,Skill.NEnd,Skill.NMark,Skill.NStorm,Skill.NPair,Skill.NCleave};
        foreach(int era in new[]{0,1,2,3,4})
        {
            var m=Match.New(Role.Ninja,Role.Val,legacyMobility:era==0,legacyGroundSpin:era==1,
                legacyPushbox:era==2,legacyBladeReach:era==3);
            int[] reach=era==0 ? new[]{285,315,360,395,360,460,460,460} :
                era<4 ? new[]{400,440,485,535,440,460,460,460} : new[]{535,585,645,715,585,645,645,645};
            Check(m.P1.LegacyBladeReach==(era<4) && m.P2.HurtHalfWidth==(era<4?0:50) &&
                m.LegacyPushbox==(era<=2),"距离版本与穿身分开");
            for(int i=0;i<skills.Length;i++)
            {
                var actor=m.P1;
                actor.Skill=skills[i];
                var live=MoveBook.Get(actor.Skill);
                Check(actor.Move.Reach==reach[i] && actor.Move.Wind==live.Wind && actor.Move.Active==live.Active &&
                    actor.Move.Total==live.Total && actor.Move.Multiplier==live.Multiplier && actor.Move.Travel==live.Travel,
                    "旧录像距离与节奏 "+era+"/"+skills[i]);
                if(actor.Skill==Skill.NThird)Check(actor.GroundSpin==(era>=2),"旧版单侧翻身劈");
            }
        }
    }

    static void GroundReach()
    {
        foreach(int dir in new[]{1,-1})
        {
            Match Duel(int gap)
            {
                var m=Matchup();
                m.P1.X=1900-dir*gap/2;
                m.P2.X=m.P1.X+dir*gap;
                m.P1.Face=dir; m.P2.Face=-dir;
                return m;
            }
            var m=Duel(585);
            var moves=new[]{Skill.NJab,Skill.NDraw,Skill.NThird,Skill.NEnd};
            int[] limits={535,585,645,715};
            for(int i=0;i<moves.Length;i++)
            {
                if(i!=0)for(int j=0;j<3;j++)Tick(ref m);
                Tick(ref m,Key.J);
                Check(m.P1.Skill==moves[i],"地面 J 续段 "+i);
                while(m.P1.Age<m.P1.Move.Wind-1)Tick(ref m);
                if(i==2)GroundSpin(m,dir);
                else
                {
                    var rear=m;
                    rear.P2.X=rear.P1.X-dir*270;
                    Check(Tick(ref rear).Kind==Contact.None,"其余地面斩只判前方 "+moves[i]);
                }
                for(int offset=0;offset<=1;offset++)
                {
                    var probe=m;
                    Check(probe.P1.Move.Reach==limits[i],"地面 J 刀锋长度 "+moves[i]);
                    probe.P2.X=probe.P1.X+dir*(limits[i]+probe.P2.HurtHalfWidth+offset);
                    var e=Tick(ref probe);
                    Check(e.Swing1 && (e.Kind==Contact.Hit)==(offset==0),"刀尖边界 "+moves[i]+"/"+dir);
                }
                var hit=Tick(ref m);
                Check(hit.Kind==Contact.Hit && m.Stop==4 && (i==3 || m.P1.X==1900-dir*(585/2)),
                    "极限距离原地四连与顿帧 "+moves[i]);
                if(i==1 || i==2)
                {
                    var alt=m;
                    for(int j=0;j<7;j++)Tick(ref alt);
                    Tick(ref alt,Key.J);
                    Check(alt.P1.Skill==(i==1?Skill.NMark:Skill.NStorm),"最远起手的停顿派生");
                    for(int j=0;j<12 && !alt.P1.Confirm;j++)Tick(ref alt);
                    Check(alt.P1.Confirm,"最远起手接藏刃或岚刀");
                }
            }
        }
    }

    static Key CleaveKeys(int t,bool mirror=false)
    {
        if(t<=87)return PairedKeys(t,mirror);
        if(t>=108 && t<120)return Key.K;
        return t switch { 95 or 126=>Key.K,136=>Key.J|Key.K,145=>Key.Finale,_=>0 };
    }

    static void LiveCleave()
    {
        // Fifth tap, release J early, press K. Without a return stroke,
        // the defender is already free before the cleave even starts.
        foreach(bool echo in new[]{false,true})
        {
            var m=Matchup();
            m.Training=false;
            if(echo)m.P1.EnergyUnits=Fight.EnergyUnit;
            for(int t=-2;t<71;t++)Tick(ref m,t<=63?GroundStorm(t,echo):0);
            Check(m.P2.Stunned==echo,"第五拍单侧有防守空隙");
            int x=m.P2.X;
            Tick(ref m,Key.K);
            Check(m.P1.Skill==Skill.NCleave && Fight.InterruptLevel(m.P1)==2,"第五拍 K 重劈");
            if(!echo)
            {
                var defend=m;
                for(int t=72;t<=80;t++)Tick(ref defend,0,t==78?Key.Dodge:0);
                Check(!defend.P1.Confirm && !defend.P1.N.CleaveLift,"单侧第五刀后能闪开重劈");
            }
            for(int t=72;t<=80;t++)Tick(ref m);
            Check(m.P1.Confirm && m.P1.N.CleaveLift==echo && m.Stop==7,"重劈落点和顿帧");
            if(echo)
            {
                for(int t=81;t<=131;t++)Tick(ref m,CleaveKeys(t+24));
                Check(!m.P1.Charged && !m.P1.N.Armed && m.P2.Hp>0,"地面夹击不能跳过科目一前置");
            }
            else
            {
                for(int t=81;t<=98;t++)Tick(ref m);
                Check(m.P2.X==x+780 && m.P2.Y==0,"单侧重劈水平击飞后落地");
            }
        }

        var paired=Matchup();
        paired.P1.EnergyUnits=Fight.EnergyUnit;
        for(int t=-14;t<=175;t++)
        {
            if(t==103)
            {
                // Recheck both weapons at contact. An echo cannot qualify
                // from the same side, out of range, above the stage or expired.
                foreach(int fail in new[]{0,1,2,3,4})
                {
                    var probe=paired;
                    if(fail==0)probe.P1.N.EchoX=probe.P1.X;
                    if(fail==1)probe.P1.N.EchoX=probe.P2.X+696;
                    if(fail==2)probe.P1.N.EchoY=1200;
                    if(fail==3)probe.P1.N.EchoTicks=2;
                    if(fail==4)probe.P1.X=probe.P2.X-696;
                    Tick(ref probe);
                    var hit=Tick(ref probe);
                    Check(hit.Kind==Contact.Hit && !probe.P1.N.CleaveLift &&
                        probe.P1.Confirm==(fail!=4),"重劈命中帧复核真身、幻影 "+fail);
                }
            }
            Tick(ref paired,CleaveKeys(t));
            if(t>=0 && t<175)Check(paired.P2.CanBeChained,"重劈路线断点 "+t);
            if(t==104)
            {
                Check(paired.P1.N.CleaveLift && paired.P1.N.Course==8 && paired.P2.Length==25,
                    "五次对侧回斩接真身重劈");
                var escape=paired;
                escape.P2.EnergyUnits=Fight.EnergyUnit;
                Check(Tick(ref escape,0,Key.Guard).Kind==Contact.Escape,"重劈后仍可主动解控");
                var noPress=paired;
                for(int j=0;j<16;j++)Tick(ref noPress);
                Check(noPress.P1.Skill==Skill.NCleave && noPress.P2.X==paired.P2.X &&
                    noPress.P2.Y==180,"只挑空，未再次按 K 不自动升龙");
            }
            if(t==122)Check(paired.P1.Skill==Skill.NRise && paired.P1.N.Course==9,"重新长按 K 升龙");
        }
        Shatter(ref paired);
        Check(paired.Knockout && paired.P1.N.Armed,"T175 重劈斩杀");
        var reverse=Match.New(Role.Val,Role.Ninja,true);
        reverse.P1.X=1680; reverse.P2.X=1950; reverse.P2.EnergyUnits=Fight.EnergyUnit;
        for(int t=-14;t<=175;t++)Tick(ref reverse,0,CleaveKeys(t,true));
        Shatter(ref reverse);
        Check(reverse.P1.Hp==0 && reverse.P2.N.Armed,"镜像重劈斩杀");

        var wrongSide=Matchup();
        wrongSide.P1.EnergyUnits=Fight.EnergyUnit;
        for(int t=-14;t<=175;t++)
        {
            int x=wrongSide.P1.N.EchoX;
            if(t==59)wrongSide.P1.N.EchoX=wrongSide.P1.X;
            Tick(ref wrongSide,CleaveKeys(t));
            if(t==59)wrongSide.P1.N.EchoX=x;
            if(t==104)Check(wrongSide.P1.N.CleaveLift && wrongSide.P1.N.Course==0,
                "缺一次对侧回斩，重劈可挑空但不续科目一");
        }
        Check(!wrongSide.Knockout && !wrongSide.P1.N.Armed,"禁止同侧补足科目一");
        var old=Match.New(Role.Ninja,Role.Val,true,legacyMobility:true);
        old.P1.X=1680; old.P2.X=1950; old.P1.EnergyUnits=Fight.EnergyUnit;
        for(int t=-14;t<=95;t++)Tick(ref old,CleaveKeys(t));
        Check(old.P1.Skill==Skill.NPoke,"旧回放第五拍 K 保留鞘突");
    }

    static void PlatformCourses()
    {
        foreach(byte arena in new byte[]{2,3})
        foreach(var p in Fight.PlatformsFor(arena))
        foreach(bool high in new[]{false,true})
        foreach(bool cleave in new[]{false,true})
        {
            var m=Matchup();
            m.Arena=arena;
            m.P1.X=(p.Left+p.Right)/2-135;
            m.P2.X=m.P1.X+270;
            if(high){m.P1.Y=m.P2.Y=p.Height;m.P1.OnPlatform=m.P2.OnPlatform=true;}
            m.P1.EnergyUnits=Fight.EnergyUnit;
            for(int t=-14;t<=(cleave?175:170);t++)Tick(ref m,cleave?CleaveKeys(t):PairedKeys(t));
            Shatter(ref m);
            Check(m.Knockout && m.P1.N.Armed,"平台上下科目一 "+arena+"/"+p.Height+"/"+high+"/"+cleave);
        }
    }

    static void RemoteDraw()
    {
        // A released J then a held J. No opponent or input is teleported
        // to the attacker, including on the other seat and on a platform.
        foreach(bool reverse in new[]{false,true})
        foreach(bool old in new[]{false,true})
        {
            var m=Match.New(reverse?Role.Val:Role.Ninja,reverse?Role.Ninja:Role.Val,legacyDimension:old);
            m.P1.X=Fight.Left; m.P2.X=Fight.Right;
            int hits=0;
            for(int t=0;t<66;t++)
            {
                Key j=t==0 || t>=11 ? Key.J|Key.ManualMove : 0;
                var e=Fight.Step(ref m,reverse?0:j,reverse?j:0);
                Fighter f=reverse?m.P2:m.P1, dst=reverse?m.P1:m.P2;
                if(e.Kind==Contact.Hit)
                {
                    hits++;
                    Check(f.Skill==Skill.NPerfect && f.N.PinX==dst.X && f.Combo==1 &&
                          f.N.Course==0 && !f.Chasing && e.HpDamage>0,"远程首斩只算一次");
                }
                Check(m.P1.X==Fight.Left && m.P2.X==Fight.Right,"不吸附穿越全场");
            }
            Check(hits==(old?0:1),"两端起步与 DULK 兼容");
        }

        var high=Match.New(Role.Ninja,Role.Val);
        high.Arena=2;high.P1.X=Fight.Left;high.P2.X=1800;
        high.P2.Y=Fight.PlatformAt(2,1800);high.P2.OnPlatform=true;
        for(int t=0;t<23;t++)Fight.Step(ref high,t==0 || t>=11?Key.J:0,0);
        Check(high.P1.Skill==Skill.NPerfect && high.P1.N.PinY==high.P2.Y && high.P1.N.PinY>0,"远程高台锁点");
        var left=high; left.P2.X+=Fight.CutHalfWidth+1;
        var parry=high;
        for(int t=0;t<2;t++)
        {
            Fight.Step(ref high,Key.J,0);
            Fight.Step(ref left,Key.J,0);
            Fight.Step(ref parry,Key.J,Key.Guard);
        }
        Check(high.P1.Confirm && high.P2.Hp<high.P2.MaxHp && high.P2.Y==high.P1.N.PinY &&
              high.P1.Y==0,"台上命中不拽回地面");
        Check(!left.P1.Confirm && left.P2.Hp==left.P2.MaxHp,"离开锁点可躲过");
        Check(parry.P1.Mode==Motion.Recoil && parry.P2.Hp==parry.P2.MaxHp,"次元斩可完美格挡");
        var air=Match.New(Role.Ninja,Role.Val);
        air.P1.X=Fight.Left;air.P2.X=Fight.Right;
        for(int t=0;t<34;t++)Fight.Step(ref air,t==0?Key.Jump:t==5 || t>=16?Key.J:0,0);
        Check(air.P1.DimensionCut && air.P1.Confirm && air.P1.Y>0 &&
            air.P2.Y==0 && !air.P2.Airborne,"空中远斩不抬起地上对手");

        var combo=Match.New(Role.Ninja,Role.Val);
        combo.P1.X=Fight.Left;combo.P2.X=Fight.Right;
        for(int t=0;t<=38;t++)
        {
            Fight.Step(ref combo,t%10==0?Key.J:0,0);
            if(t%10==0)Check((int)combo.P1.Skill==(int)Skill.NJab+t/10,"刀忍四段挥空 "+t);
            Check(combo.P1.N.Course==0 && combo.P1.Combo==0 && !combo.P1.Chasing &&
                combo.P1.Style.Points==0 && combo.P1.EnergyUnits==0 && combo.P2.Hp==combo.P2.MaxHp,"挥空无奖励");
        }
        var tie=Match.New(Role.Ninja,Role.Ninja);
        tie.P1.X=1720;tie.P2.X=2000;
        for(int t=0;t<=20;t++)
        {
            var k=t==0 || t==7 ? Key.J : 0;
            Fight.Step(ref tie,k,k);
            if(t==5)Check(tie.P1.Mode==Motion.Recoil && tie.P2.Mode==Motion.Recoil,"双侧翻刀互弹");
        }
        Check(tie.P1.Skill==Skill.NDraw && tie.P2.Skill==Skill.NDraw &&
            !tie.P1.Chasing && !tie.P2.Chasing,"平手后缓冲续回劈");
    }

    static void AutomaticDraw()
    {
        foreach(bool old in new[]{false,true})
        foreach(bool held in new[]{true,false})
        {
            var m=Match.New(Role.Ninja,Role.Val,true,seed:123,legacyFacing:old);
            m.P1.X=1600; m.P2.X=1930;
            bool second=false, first=false, repeated=false;
            for(int t=0;t<58;t++)
            {
                Key k=t==0 || t==13 || held && t>=13 ? Key.J|Key.ManualMove : Key.None;
                Fight.Step(ref m,k,Key.None);
                second|=m.P1.Skill==Skill.NDraw && m.P1.Confirm;
                first|=m.P1.Skill==Skill.NPerfect && m.P1.Confirm;
                repeated|=m.P1.Skill==Skill.NPerfect2;
            }
            Check(second && first==(!old && held) && !repeated,"第二刀按住在亮鞘时出斩，轻点和旧回放保持原路，长按不自动出第二斩");
        }
    }

    static void SheathChecks()
    {
        // Isolate each recovery, including earlier beats of Storm, heavy
        // finishers and the attacks that do not start with J.
        foreach(Skill s in Enum.GetValues(typeof(Skill)))
        {
            if(s<Skill.NJab || s>Skill.NCleave || s>=Skill.NDim && s<=Skill.NPerfect3 ||
               s==Skill.NFinish || s==Skill.NExecute)continue;
            var m=Match.New(Role.Ninja,Role.Val);
            m.P1.X=Fight.Left; m.P2.X=Fight.Right;
            ref var f=ref m.P1;
            f.Mode=Motion.Attack; f.Skill=s;
            f.Age=f.Move.Wind+(f.BladeStorm?Fight.StormDelay:0);
            f.Length=f.Move.Total+(f.BladeStorm?Fight.StormDelay:0);
            if(f.BladeStorm)f.N.Beats=2;
            f.Previous=Key.J;
            for(int i=1;i<=12 && !f.DimensionCut;i++)
            {
                int prev=f.SheathBeat;
                Tick(ref m,Key.J);
                Check(f.DimensionCut==(prev==Fight.SheathFlash-1),"按住到合鞘 "+s+"/"+i);
            }
            Check(f.Skill==Skill.NPerfect && !f.Chasing && f.N.Course==0,"空挥收刀 "+s);
        }
        // No hold, late hold, early release, and a continuous hold across a flash.
        int Cuts(Func<int,bool> held,bool old=false)
        {
            var m=Match.New(Role.Ninja,Role.Val,legacySheath:old);
            m.P1.X=Fight.Left; m.P2.X=Fight.Right;
            int count=0;
            for(int t=0;t<=36;t++)
            {
                Tick(ref m,(t==0 || t==11 || held(t))?Key.J:Key.None);
                if(m.P1.DimensionCut && m.P1.Age==0)count++;
            }
            return count;
        }
        Check(Cuts(t=>false)==0 && Cuts(t=>t>=11 && t<22)==0,"轻点与亮前松开不触发");
        Check(Cuts(t=>t>=11)==1,"持续按住只能出一次");
        for(int start=27;start<=30;start++)
        for(int length=1;length<=3;length++)
            Check(Cuts(t=>t>=start && t<start+length)==(length==3?1:0),"停手后握刀 "+start+"/"+length);
        Check(Cuts(t=>t>=11 && t<=22 || t==27,true)==2 &&
              Cuts(t=>t>=11 && t<=22 || t==27)==1,"DULL 点按续斩仅限旧录像");
        foreach(int cut in new[]{2,3})
        for(int begin=1;begin<=7;begin++)
        for(int end=7;end<=8;end++)
        {
            var m=Matchup();
            int hit=cut==2?26:36;
            for(int t=-14;t<=hit+8;t++)
            {
                bool hold=t>=13 && t<=24 || cut==3 && t>=31 && t<=34 ||
                          t>=hit+begin && t<=hit+end;
                Tick(ref m,t<12?LiveKeys(t):hold?Key.J:0);
            }
            bool ok=begin>=(cut==2?1:4) && begin<=6 && end==8;
            var expected=cut==2?Skill.NPerfect2:Skill.NPerfect3;
            Check((m.P1.Skill==expected)==ok,"重握窗口 "+cut+"/"+begin+"/"+end);
        }
    }

    public static string Run()
    {
        SheathChecks();
        RemoteDraw();
        AutomaticDraw();
        BladeEdges();
        GroundReach();
        BallWind();
        LiveSever();
        SeverOpener();
        SeverBloom();
        LiveStorm();
        LiveCleave();
        PlatformCourses();
        LiveBranches();
        LiveStats();
        LiveCourse();
        LiveAirFlow();
        AirFlowBranches();
        Mirror();
        Continuous();
        Storm();
        var s = Course(26);
        foreach (int v in new[]{ -20, -12, -6, 0, 0 })
        {
            Check(!s.Frozen && s.Controlled && s.TargetSpeed == v, "回字斩逐帧减速 " + v);
            s.Step(Key.None);
        }
        Check(s.TargetSpeed > 0 && !s.Airborne, "合鞘后重新挑起");
        s = Course(127);
        Check(s.Energy == 0 && !s.Reward && s.Progress == 11, "球未收尾");
        s.Step(Key.None, escape: true);
        Check(!s.Reward && s.Energy == 0, "球末击前解控不送豆");
        s = Course(128);
        Check(s.Reward && s.Energy == 3 && s.Stamina == 20, "球末击补满");
        Wait(s, 11);
        Check(!s.Reward && s.Energy == 3, "超时只保留豆");
        s = Course(132);
        Check(!s.Reward && s.Energy == 0 && s.Stamina == 0 && s.Wait == 30, "确认 F 一次性消费");
        Wait(s, 30);
        Check(s.Lethal && s.Hp == 0 && s.Frozen && s.Invulnerable, "T162 科目一秒杀");
        s = Course(161);
        s.Step(Key.None, escape: true);
        Check(!s.Lethal && s.Hp > 0, "首刀同帧解控优先");
        s = new Trial(3);
        s.Step(Key.Finale);
        Wait(s, 29);
        s.Step(Key.None, block: true);
        Check(!s.Lethal && s.Hp == 5000 && !s.Frozen, "独立 F 首刀可挡");
        s = new Trial(1);
        for (int i = 0; i < 8; i++) s.Step(Key.K);
        Wait(s, 3);
        s.Step(Key.K);
        Wait(s, 9);
        s.Step(Trial.Ball);
        Wait(s, 5);
        Check(s.Action == Trial.Move.Yo && !s.Reward && s.Energy == 1, "短线悠悠球不补豆");
        s = new Trial(3);
        s.Step(Key.Finale);
        Wait(s, 28);
        Check(s.Resistance == 1 && !s.Invulnerable, "普通大招压鞘");
        s.Step(Key.None, incoming: 2);
        Check(s.Stunned && !s.Busy, "第 29 帧可打断");
        s = new Trial(3);
        s.Step(Key.Finale);
        Wait(s, 29);
        s.Step(Key.None, incoming: 2);
        Check(!s.Stunned && s.Invulnerable && !s.Lethal && s.Hp == 4680, "第 30 帧普通全屏斩");
        return "刀忍正式战斗面板、四被动、T170 自由起手、T175 双侧重劈、T197 空中换边、DULD/DULE 回放、DULF 收刀碎裂、DULG 双向翻身劈、DULI 躯干触边、DULM 逐段收刀与连续握刀、普通大招、解控与练习 W、停身、剑雨、岚刀十连斩、悠悠球、两种 F 和 180 帧边界验证通过";
    }
}
