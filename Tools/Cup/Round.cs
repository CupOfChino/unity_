using Duel.Core;
using System;
using System.Collections.Generic;
using System.IO;

namespace Octagon
{
    // Collect events from the settled simulation. Parry and Block name the attacker
    // in Source, Escape names the defender, and the perfect dodge mask can include both.
    sealed class Stats
    {
        public int Hits, Parry, Block, Dodge, Escape, Combo, Ammo, Supply, Shift, Super, Finish,
            Kick, Heat, Clash, First, Rabbit, Stagger, HpAtShift, EnemyHpAtShift,
            Unmask, SuperHp, SuperShield, Requiem;
        public void Count(in Fighter was,in Fighter now,in Fighter enemy,in Feedback fx,int seat,int tick)
        {
            if((fx.PerfectDodges & (seat==1?1:2))!=0) Dodge++;
            if(fx.Source==-seat && fx.Kind==Contact.Parry) Parry++;
            if(fx.Source==-seat && fx.Kind==Contact.Block) Block++;
            if(fx.Source==seat && fx.Kind==Contact.Escape) Escape++;
            if(fx.Source==seat && fx.Kind==Contact.Clash) Clash++;
            if(was.Ammo>now.Ammo) Ammo+=was.Ammo-now.Ammo;
            if(was.Ammo<now.Ammo || (was.Shield==0 && now.Shield>0 && was.ResupplyTicks>0) || (now.IsRien && now.R.W>was.R.W)) Supply++;
            if(!was.Staggered && now.Staggered) Stagger++;
            if(!was.Transformed && now.Transformed)
            {
                Shift=tick; HpAtShift=now.Hp; EnemyHpAtShift=enemy.Hp;
            }
            if(!was.R.Open && now.R.Open) Unmask=tick;
            if(now.Attacking && !was.IsSuper && now.IsSuper && !now.Transforming)
            {
                Super++;
                if(now.IsRien && now.R.Tier==2) Requiem++;
            }
            if(now.IsSuper && fx.Source==seat)
            {
                SuperHp+=fx.HpDamage;
                SuperShield+=fx.ShieldDamage;
            }
            if(fx.Source!=seat || (fx.Kind!=Contact.Hit && fx.Kind!=Contact.Break)) return;
            if(Hits++==0) First=tick;
            Heat+=fx.HeatDamage;
            Combo=Math.Max(Combo,now.Combo);
            if(now.Skill==Skill.Silence) Kick++;
            if(now.Skill==Skill.Rabbit) Rabbit++;
            if(now.Skill==Skill.Execute || now.Skill==Skill.FuneralEnd || (now.IsRien && now.IsSuper && now.ManualStep==9)) Finish++;
        }
    }

    sealed class Round
    {
        const Key Valid=Key.Left|Key.Right|Key.Attacks|Key.Guard|Key.Dodge|Key.Special|Key.Jump|Key.Down|Key.Finale;
        public readonly Entry Left,Right;
        public readonly int Gap;
        public readonly Stats One=new Stats(), Two=new Stats();
        public readonly Match Start,End;
        public readonly int Clashes;
        public readonly bool Swapped;
        public int Winner=>End.P1.Hp.CompareTo(End.P2.Hp);
        public Round(Entry a,Entry b,int gap,bool swapped,bool platforms,BinaryWriter tape,uint seed)
        {
            Gap=gap; Swapped=swapped;
            Left=swapped?b:a; Right=swapped?a:b;
            var m=Match.New(Left.Role,Right.Role,seed:seed);
            m.Platforms=platforms;
            m.P1.X=(Fight.Width-gap)/2; m.P2.X=(Fight.Width+gap)/2;
            Start=m;
            var p=Left.Strategy.Create();
            var q=Right.Strategy.Create();
            var views=new StrategyViews();
            var keys=new List<(Key A,Key B)>(5500);
            var audit=Start;
            while(!m.Over)
            {
                if(m.Frame>=30000) throw new InvalidDataException("超过 30000 帧仍未结束。");
                var old=m;
                views.Read(m,out var aView,out var bView);
                Key x=Next(Left,p,aView);
                Key y=Next(Right,q,bView);
                var fx=Fight.Step(ref m,x,y);
                keys.Add((x,y));
                if(fx.Kind==Contact.Clash) Clashes++;
                One.Count(old.P1,m.P1,m.P2,fx,1,m.Frame);
                Two.Count(old.P2,m.P2,m.P1,fx,-1,m.Frame);
            }
            // Replay only the submitted keys with no strategy decisions. For each
            // filmed matchup also check that fresh instances reproduce every input.
            if(tape!=null) { p=Left.Strategy.Create(); q=Right.Strategy.Create(); }
            foreach(var k in keys)
            {
                if(tape!=null)
                {
                    views.Read(audit,out var aView,out var bView);
                    if(k.A!=Next(Left,p,aView) || k.B!=Next(Right,q,bView))
                        throw new InvalidDataException($"第 {audit.Frame+1} 帧重新开局后输入不同，请检查随机种子和共享状态。");
                }
                Fight.Step(ref audit,k.A,k.B);
            }
            if(!audit.Equals(m)) throw new InvalidDataException("回放终局不一致。");
            End=m;
            if(tape!=null) Record(tape,keys);
        }
        static Key Next(Entry entry,IDuelStrategy strategy,in StrategyFrame view)
        {
            try
            {
                var key=strategy.Next(view);
                if((key&~Valid)!=0) throw new ArgumentException("包含未定义按键");
                return key;
            }
            catch(Exception e)
            {
                throw new InvalidDataException($"{entry.Id} 第 {view.Frame+1} 帧决策出错。",e);
            }
        }
        void Record(BinaryWriter w,List<(Key A,Key B)> keys)
        {
            const int tail=90;
            w.Write((byte)Left.Role); w.Write((byte)Right.Role);
            w.Write((ushort)Start.P1.X); w.Write((ushort)Start.P2.X);
            w.Write((byte)0); w.Write((byte)0);
            w.Write(checked((ushort)(keys.Count+tail))); w.Write(Start.Platforms);
            w.Write(Start.RienSeed);
            foreach(var k in keys) { w.Write((ushort)k.A); w.Write((ushort)k.B); }
            for(int i=0;i<tail;i++) w.Write(0);
        }
    }
}
