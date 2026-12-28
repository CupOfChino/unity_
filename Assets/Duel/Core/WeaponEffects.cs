using System;

namespace Duel.Core
{
    // Weapon effects attach to real attack segments, independent of the visual timeline.
    static class WeaponEffects
    {
        // Spend only when the attack becomes active. A cancelled wind-up costs no ammo.
        internal static void Swing(ref Fighter f)
        {
            if (f.Kit.Weapon != Weapon.Palermo || f.Ammo == 0) return;
            int spend;
            switch (f.Skill)
            {
                case Skill.Point:
                case Skill.Twin:
                case Skill.Thrust:
                case Skill.Volley:
                    spend = 1; break;
                case Skill.Pierce:
                    spend = f.Prior == Skill.Point ? 1 : 0; break;
                case Skill.Execute:
                    spend = Math.Min(f.Ammo, 5); break;
                default: return;
            }
            f.Ammo -= spend;
            f.ShotAmmo = spend;
        }

        internal static void OnHit(ref Fighter owner, ref Fighter target, ref Feedback fx)
        {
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
            PlatformEffects.Ignite(ref target, burn);
            PlatformEffects.Shake(ref target, tremor);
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
    }
}
