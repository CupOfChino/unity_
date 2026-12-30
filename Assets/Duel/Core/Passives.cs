using System;
using System.Collections.Generic;

namespace Duel.Core
{
    public static partial class PlatformEffects
    {
        // A move is immutable. Reuse the same variant for a given template and timing
        // so copying a match or replaying its inputs also preserves value equality.
        static readonly Dictionary<(Move, int, int), Move> variants = new Dictionary<(Move, int, int), Move>();

        internal static Move Faster(Move template, int frames, int bonus, int minimum = 4)
        {
            int wind = Math.Min(template.Wind, Math.Max(minimum, template.Wind - frames));
            int multiplier = Math.Min(100 * Move.MultiplierScale, template.Multiplier + bonus);
            if (wind == template.Wind && multiplier == template.Multiplier) return template;
            var key = (template, wind, multiplier);
            lock (variants)
            {
                if (variants.TryGetValue(key, out var prior)) return prior;
                var move = new Move(template.Name, wind, template.Active, template.Total - template.Wind + wind,
                    template.Reach, template.Travel, multiplier, template.Force, template.Knockback,
                    template.Lift, template.Flight, template.Light, template.Heavy, template.Special,
                    Math.Min(template.CrossAt, wind - 1), template.LightArmor, template.BaseInterruptLevel, template.ResistanceCap);
                variants.Add(key, move);
                return move;
            }
        }

        internal static void Prepare(ref Fighter f, bool boost)
        {
            f.AdjustedMove = null;
            f.Boosted = false;
            f.ShotAmmo = 0;
            if (!f.Chasing && !f.IsSuper && f.Future >= 3)
                f.AdjustedMove = Faster(f.Move, f.Future >= FutureLimit ? 2 : 1, 0);
            if (boost) Boost(ref f);
        }

        internal static bool Boost(ref Fighter f)
        {
            if (!f.Attacking || f.Boosted || f.Kit.Weapon != Weapon.Palermo || f.Ammo <= 0) return false;
            bool firearm = f.Skill == Skill.Point || f.Skill == Skill.Twin || f.Skill == Skill.Thrust ||
                f.Skill == Skill.Volley || f.Skill == Skill.Execute || (f.Skill == Skill.Pierce && f.Prior == Skill.Point);
            // Add 10 or 30 percentage points to this segment before damage scaling.
            int bonus = Move.MultiplierScale * (firearm ? 30 : 10) / 100;
            f.AdjustedMove = Faster(f.Move, firearm ? 3 : 2, bonus);
            f.Ammo--;
            f.ShotAmmo = 1;
            f.Boosted = true;
            return true;
        }

        // Blind blood upgrades the existing stack in place. It does not add a second
        // stack, double the conversion hit, or revert to ordinary bleeding on refresh.
        internal static void Bleed(ref Fighter target, int layers, bool blind)
        {
            int total = Math.Min(BleedMax, target.Bleed + target.Blind + layers);
            if (blind || target.Blind > 0)
            {
                target.Blind = total;
                target.Bleed = 0;
            }
            else target.Bleed = total;
            target.BleedTime = Duration;
        }

        internal static void TriggerBleed(ref Fighter f, ref Feedback fx, int victim)
        {
            if (f.BloodBloom || f.Hp<=0) return;
            if (f.Blind>0) fx.BlindHits |= victim;
            f.Hp = Math.Max(0, f.Hp - (f.Blind > 0 ? 3 * f.Blind : 2 * f.Bleed));
        }
    }
}
