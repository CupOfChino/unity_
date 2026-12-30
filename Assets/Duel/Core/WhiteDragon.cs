namespace Duel.Core
{
    // Valencina. Keep a separate instance for each seat, even in mirror matches.
    public sealed class WhiteDragon : IDuelStrategy
    {
        int attacks, dashes, reads;
        Key dash;
        AirTactics air=new AirTactics(173);
        public Key Next(StrategyFrame m)
        {
            Fighter a=m.Self, b=m.Opponent;
            if(m.Over || m.Knockout) return 0;
            int d=GroundRead.Distance(m);
            Key front=a.X<b.X?Key.Right:Key.Left;
            Key back=a.Face>0?Key.Left:Key.Right;
            if(m.Intro>0) return !a.Airborne && m.IntroSide<0 && m.Intro==1?Key.Guard:0;
            if(a.CanEscape(b) && b.Chasing && !a.EscapeQueued && !b.Spent) return Key.Guard;
            // Our confirm is live even while the visible opponent is still winding up.
            if(a.LinkReady && m.Stop==3)
            {
                if(a.ManualStep>0)
                {
                    if(a.FullRoute || !AirTactics.CanLink(m,MoveBook.Manual(a.Manual,a.ManualStep))) return 0;
                    bool boost=a.Ammo>0 && (a.Manual==Route.Elephant || a.Manual==Route.Execution);
                    return boost ? a.RouteKey|Key.Special : a.RouteKey;
                }
                if(a.Move.Ender) return 0;
                var z=a.Kit.Branch(a.Skill);
                if(z!=null && a.Stamina>=z.Cost) return z.Chord;
                if(a.Skill==Skill.Cut && a.Stamina>=20) return Key.K;
                if(a.Skill==Skill.Rise && a.Stamina>=10) return Key.K;
                return a.RouteKey;
            }
            if(m.Stop>0) return 0;
            if(air.Decide(m,out Key movement)){dashes=0;return movement;}
            if(a.Free && a.CanResupply && a.Ammo<=2 && !b.Staggered && (a.ResupplyTicks>0 || d>1400))
            { dashes=0; return a.SpecialUsed ? Key.None : Key.Special|back; }
            if(a.EarlyCounter && a.RabbitTime>1 && d<820) return Key.J;
            if(!(a.Free || (a.Mode==Motion.Dash && a.Age>=2))) {dashes=0;return 0;}
            // The visible wind-up may have finished during the observation delay.
            int age=b.Age+(m.Frame-m.OpponentFrame);
            if(b.Attacking && !b.Spent && age<b.Move.Wind+b.Move.Active && d<b.Move.Reach+205)
            {
                int soon=b.Move.Wind-age;
                if(soon<=3)
                {
                    dashes=0;
                    if(a.Mode==Motion.Guard) return Key.Guard;
                    if(a.Stamina>=27 && a.DodgeLock==0 && !a.Charged && (reads++%3!=1 || !a.Free))
                        return front|Key.Dodge;
                    return Key.Guard;
                }
                if(soon<8 || d>375) return 0;
            }
            bool riposte=a.Riposte>1;
            int bonus=riposte?350:0;
            if(b.Protected && b.Protection>7) return d>440?front:0;
            if(dashes!=0){--dashes;return dashes==0?dash:0;}
            if(a.Charged && a.Stamina>=20 && d<642+bonus && (b.Staggered || b.Mode==Motion.Recoil || !b.Attacking))
                return back|Key.J;
            if(a.RabbitTime>1 && d<535+bonus) return Key.J;
            if(d>693+bonus)
            {
                if(a.Free && d>895 && a.Stamina>32 && a.TapTime==0)
                {dash=front;dashes=2;return front;}
                return front;
            }
            if(!riposte && a.Stamina<16 && !b.Attacking && !b.Stunned && d>336)
                return d<470 && a.X>550 && a.X<3250?back:0;
            if(d<358+bonus && (a.Stamina<20 || (b.Attacking && !b.Spent) || attacks%4==2))
            {attacks++;return Key.J;}
            if(d<570+bonus && a.Stamina>=10 && (a.Stamina<25 || attacks%3!=1 || b.Attacking))
            {attacks++;return a.Ammo>0?Key.Special|Key.K:Key.K;}
            if(a.Stamina>=15){attacks++;return Key.L;}
            return front;
        }
    }
}
