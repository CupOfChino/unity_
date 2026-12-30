using System;

namespace Duel.Core
{
    // Immutable card values. Live HP, cooldowns and platform buffs stay in Fighter snapshots.
    public sealed class FighterStats
    {
        public const int DefaultAttackPower=100;
        public readonly int MaxHp, AttackPower, AttackLevel, DefenseLevel, Speed;

        public static readonly FighterStats Valencina=new FighterStats(3000,77,79);
        public static readonly FighterStats Vergilius=new FighterStats(3000,93,89);
        public static readonly FighterStats VergiliusBloom=new FighterStats(Vergilius.MaxHp,
            Vergilius.AttackLevel+5, Vergilius.DefenseLevel+5, Vergilius.Speed+3, Vergilius.AttackPower);

        public FighterStats(int maxHp=3000, int attackLevel=77, int defenseLevel=79, int speed=0, int attackPower=DefaultAttackPower)
        {
            if(maxHp<1 || maxHp>1000000) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if(attackLevel<1 || attackLevel>10000) throw new ArgumentOutOfRangeException(nameof(attackLevel));
            if(defenseLevel<0 || defenseLevel>10000) throw new ArgumentOutOfRangeException(nameof(defenseLevel));
            if(speed< -90 || speed>300) throw new ArgumentOutOfRangeException(nameof(speed));
            if(attackPower<1 || attackPower>10000) throw new ArgumentOutOfRangeException(nameof(attackPower));
            MaxHp=maxHp;
            AttackPower=attackPower;
            AttackLevel=attackLevel;
            DefenseLevel=defenseLevel;
            Speed=speed;
        }
    }

    // Null inherits the template. Skill.None removes that button's follow-up.
    public sealed class SkillOverride
    {
        public readonly Skill Skill;
        internal readonly Move Move;
        public SkillOverride(Skill skill, int? multiplier=null, Skill? light=null, Skill? heavy=null, Skill? special=null)
        {
            if((int)skill<=0 || (int)skill>=MoveBook.Count) throw new ArgumentOutOfRangeException(nameof(skill));
            Skill=skill;
            var t=MoveBook.Get(skill);
            Move=new Move(t.Name,t.Wind,t.Active,t.Total,t.Reach,t.Travel,multiplier ?? t.Multiplier,
                t.Force,t.Knockback,t.Lift,t.Flight,light ?? t.Light,heavy ?? t.Heavy,
                special ?? t.Special,t.CrossAt,t.LightArmor,t.BaseInterruptLevel,t.ResistanceCap);
        }
    }
}
