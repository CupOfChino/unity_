using System;

namespace Duel.Core
{
    // 只观察正式 Fight.Step 前后的快照。每场创建独立策略和观察历史。
    public static class Probe
    {
        public static void Run(int rounds, int offset, string opponent, bool platforms, bool mirror)
        {
            Console.WriteLine($"正式 Duel.Core  |  普通电脑互打  |  {(platforms?"双平台":"平地")}  |  种子 {offset+1}..{offset+rounds}  |  {(mirror?"交换左右":"原站位")}");
            if (!opponent.Equals("Verg",StringComparison.OrdinalIgnoreCase)) RunSet(Role.Val,rounds,offset,platforms,mirror);
            if (!opponent.Equals("Val",StringComparison.OrdinalIgnoreCase)) RunSet(Role.Verg,rounds,offset,platforms,mirror);
        }

        static void RunSet(Role opponent,int rounds,int offset,bool platforms,bool mirror)
        {
            int wins=0, ties=0, right=0, rightWins=0, timeout=0, opens=0, castGames=0;
            int casts=0, ninth=0, finish=0, hits=0, full=0, clashes=0, supplements=0, orders=0, swings=0;
            int transforms=0, funerals=0;
            long leads=0, frames=0;
            for(int seed=offset+1; seed<=offset+rounds; seed++)
            {
                bool swap=((seed&1)!=0) ^ mirror;
                if(swap) right++;
                var left=new Sparring((uint)(1663+seed*13));
                var rightSeat=new Sparring((uint)(743+seed*17));
                if(mirror) (left,rightSeat)=(rightSeat,left);
                var views=new StrategyViews();
                var m=Match.New(swap?opponent:Role.Rien, swap?Role.Rien:opponent, seed:(uint)seed);
                m.Platforms=platforms;
                ref Fighter r=ref (swap?ref m.P2:ref m.P1);
                ref Fighter target=ref (swap?ref m.P1:ref m.P2);
                int side=swap?-1:1, hitsThisCast=0;
                bool used=false;
                while(!m.Over)
                {
                    views.Read(m,out var a,out var b);
                    bool wasCasting=r.IsSuper, wasFuneral=target.Manual==Route.Funeral;
                    int step=r.ManualStep;
                    var fx=Fight.Step(ref m,left.Next(a),rightSeat.Next(b));
                    if(m.Frame>20000 || r.EnergyUnits<0 || r.R.Mask>511)
                        throw new InvalidOperationException($"状态异常 {opponent}, seed={seed}, frame={m.Frame}");
                    if(!wasFuneral && target.Manual==Route.Funeral) funerals++;
                    if(!r.IsSuper) continue;
                    if(!wasCasting)
                    {
                        used=true;
                        casts++;
                        hitsThisCast=0;
                    }
                    if(r.ManualStep==9)
                    {
                        if(step!=9) ninth++;
                        if(swap?fx.Swing2:fx.Swing1) finish++;
                    }
                    if(fx.Kind==Contact.Clash) clashes++;
                    if(fx.Source==side && (fx.Kind==Contact.Hit || fx.Kind==Contact.Break))
                    {
                        hits++;
                        if(++hitsThisCast==9) full++;
                    }
                }
                if(r.Hp>target.Hp) {wins++; if(swap) rightWins++;}
                if(r.Hp==target.Hp) ties++;
                if(!m.Knockout) timeout++;
                leads+=r.Hp-target.Hp;
                frames+=m.Frame;
                if(r.R.Open) opens++;
                if(used) castGames++;
                if(target.BloodBloom) transforms++;
                supplements+=r.R.W;
                orders+=r.R.Done;
                swings+=r.R.Swings;
            }
            Console.WriteLine($"{opponent}  N={rounds} W={wins} D={ties} L={rounds-wins-ties} " +
                $"win={100.0*wins/rounds:F2}% left={wins-rightWins}/{rounds-right} right={rightWins}/{right} " +
                $"HP={(double)leads/rounds:F1} TIME={frames/(double)Fight.Rate/rounds:F2} timeout={timeout} " +
                $"maskoff={opens} castGames={castGames} casts={casts} 9start={ninth} 9swing={finish} " +
                $"9hits={full} hits={hits} clashes={clashes} Wkey={supplements} swings={swings} " +
                $"flower={orders} bloom={transforms} funeral={funerals}");
        }
    }
}
