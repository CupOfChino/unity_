using System;

namespace Duel.Core
{
    // Weapon effects attach to real attack segments, independent of the visual timeline.
    static class WeaponEffects
    {
        // A swing is the unique first active frame, including whiffs and clashes.
        // Cancellations before that frame and movement never trigger bleeding.
        internal static void Swing(ref Fighter f, ref Feedback fx, int side)
        {
            Rien.Swing(ref f);
            PlatformEffects.TriggerBleed(ref f, ref fx, side);
        }

        internal static void OnHit(ref Fighter owner, ref Fighter target, ref Feedback fx)
        {
            if(owner.IsRien) Rien.Hit(ref owner,ref target);
            switch (owner.Kit.Weapon)
            {
                case Weapon.Palermo: Palermo(ref owner, ref target, ref fx); break;
                case Weapon.Gladius: Gladius(ref owner, ref target, ref fx); break;
            }
        }

        static void Palermo(ref Fighter owner, ref Fighter target, ref Feedback fx)
        {
            int tremor = 0, bursts = 0, burn = 0;
            switch (owner.Skill)
            {
                case Skill.Cut: burn = 1; break;
                case Skill.Point:
                case Skill.Twin: tremor = 1; break;
                case Skill.Pierce: if (owner.Prior == Skill.Point) tremor = 1; break;
                case Skill.Bullet: bursts = 1; break;
                case Skill.Hare: tremor = 2; break;
                case Skill.Rabbit: bursts = 1; break;
                case Skill.Sweep: tremor = burn = 1; break;
                case Skill.Return: tremor = 2; break;
                case Skill.Sever: if (owner.Prior == Skill.Return) bursts = 2; break;
                // Sweep is shared with Deer. Make up its missing stack on the confirmed branch.
                case Skill.Thrust: tremor = 3; burn = 1; break;
                case Skill.Elephant: bursts = 2; break;
                case Skill.Sentence:
                case Skill.Turn:
                case Skill.Pursuit:
                case Skill.Impale: tremor = burn = 1; break;
                case Skill.Execute: tremor = burn = 1; bursts = 3; break;
            }
            // Palermo's former burn application now adds the same amount of tremor.
            PlatformEffects.Shake(ref target, tremor + burn);
            if (target.Tremor > 0 && (owner.Skill == Skill.Rabbit ||
                (owner.Skill == Skill.Sever && owner.Prior == Skill.Return) ||
                owner.Skill == Skill.Volley || owner.Skill == Skill.Impale))
                target.HotTremor = true;
            PlatformEffects.Burst(ref owner, ref target, bursts, ref fx);
        }

        static void Gladius(ref Fighter owner, ref Fighter target, ref Feedback fx)
        {
            // First landed hit opens the five-second window. Subsequent hits do not reset it.
            bool first = owner.HeatCooldown == 0;
            if (first) owner.HeatCooldown = PlatformEffects.Duration;
            int loss = (target.MaxHp * (first ? 2 : 1) + 199) / 200;
            fx.HeatDamage = Math.Min(target.Hp, loss);
            target.Hp -= fx.HeatDamage;

            if (owner.BloodBloom)
            {
                BloodBlade(owner.Skill, ref target, ref fx);
                return;
            }

            switch (owner.Skill)
            {
                case Skill.Scorch:
                case Skill.Reverse:
                case Skill.Burn:
                case Skill.Flow:
                case Skill.Road:
                case Skill.Sear:
                case Skill.Slice:
                case Skill.Rush:
                    PlatformEffects.Ignite(ref target, 1); break;
                case Skill.Backcut:
                    owner.OffenseUp.Apply(EffectSource.Road, 3); break;
                case Skill.Reprise:
                    PlatformEffects.Ignite(ref target, 1);
                    target.DefenseDown.Apply(EffectSource.Silence, 3); break;
            }
        }
        static void BloodBlade(Skill skill, ref Fighter target, ref Feedback fx)
        {
            switch (skill)
            {
                case Skill.BloodMoon:
                    PlatformEffects.Bleed(ref target, 1, false);
                    PlatformEffects.TriggerBleed(ref target, ref fx, fx.Source>0 ? 2 : 1);
                    break;
                case Skill.BloodBurst:
                    target.DefenseDown.Apply(EffectSource.Silence, 3);
                    PlatformEffects.Bleed(ref target, 2, false);
                    break;
                case Skill.BloodNeedles:
                case Skill.FuneralThree:
                    PlatformEffects.Bleed(ref target, 2, true);
                    break;
                case Skill.BloodLift:
                case Skill.BloodCleave:
                case Skill.FuneralRain:
                case Skill.FuneralEnd:
                    PlatformEffects.Bleed(ref target, 2, false);
                    break;
                case Skill.BloodThrust:
                case Skill.BloodReturn:
                case Skill.BloodDash:
                case Skill.BloodHeavy:
                case Skill.FuneralOne:
                case Skill.FuneralTwo:
                    PlatformEffects.Bleed(ref target, 1, false);
                    break;
            }
        }
    }
}
