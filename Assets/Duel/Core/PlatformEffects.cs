using System;

namespace Duel.Core
{
    public enum StatusKind
    {
        Future, BloodBarrier, Ammo, Tremor, Burn, AttackLevelUp, DefenseLevelDown,
        BloodShield, Heat, Burst, ShieldLock
    }

    public readonly struct StatusView
    {
        public readonly StatusKind Kind;
        public readonly int Amount, Remaining, Duration;
        public StatusView(StatusKind kind, int amount, int remaining = 0, int duration = 0)
        {
            Kind = kind; Amount = amount; Remaining = remaining; Duration = duration;
        }
    }

    // Keep contributions separate, but refresh the duration of the combined status.
    // Value fields only: copying a match for a strategy or replay never shares a timer.
    public enum EffectSource { Palermo, Road, Silence }

    public struct TimedLevels
    {
        int palermo, road, silence;
        public int Amount => palermo + road + silence;
        public int Remaining { get; private set; }

        public void Apply(EffectSource source, int amount)
        {
            if (amount <= 0) return;
            switch (source)
            {
                case EffectSource.Palermo: palermo = Math.Min(6, palermo + Math.Min(6, amount)); break;
                case EffectSource.Road: road = Math.Min(3, road + Math.Min(3, amount)); break;
                case EffectSource.Silence: silence = Math.Min(3, silence + Math.Min(3, amount)); break;
                default: throw new ArgumentOutOfRangeException(nameof(source));
            }
            Remaining = PlatformEffects.Duration;
        }

        internal void Tick()
        {
            if (Remaining > 0 && --Remaining == 0) this = default;
        }
    }

    public partial struct Fighter
    {
        public int AttackLevel => Kit.Stats.AttackLevel + OffenseUp.Amount;
        public int DefenseLevel => Math.Max(0, Kit.Stats.DefenseLevel - DefenseDown.Amount);
        public bool NeedsAmmo => Kit.Weapon == Weapon.Palermo && Ammo < PlatformEffects.Magazine;
        public bool CanResupply => NeedsAmmo ||
            (Kit.BloodShield && Shield == 0 && ShieldLock == 0);
    }

    public static class PlatformEffects
    {
        public const int Capacity = 8, FutureLimit = 3, Duration = 5 * Fight.Rate, FutureDuration = Duration;
        public const int Magazine = 10, ShieldMax = 300, LockDuration = 10 * Fight.Rate;
        public const int ResupplyTime = Fight.Rate, BurnLimit = 5;

        public static int Read(in Fighter f, StatusView[] slots)
        {
            var kit = f.Kit;
            int n = 0;
            if (kit.Future) slots[n++] = new StatusView(StatusKind.Future, f.Future, f.AdvantageTime, FutureDuration);
            if (kit.Weapon == Weapon.Palermo) slots[n++] = new StatusView(StatusKind.Ammo, f.Ammo);
            if (kit.Barrier) slots[n++] = new StatusView(StatusKind.BloodBarrier, f.Shield);
            if (kit.BloodShield)
                slots[n++] = f.ShieldLock > 0 ? new StatusView(StatusKind.ShieldLock, 1, f.ShieldLock, LockDuration)
                    : new StatusView(StatusKind.BloodShield, f.Shield);
            if (f.OffenseUp.Amount > 0)
                slots[n++] = new StatusView(StatusKind.AttackLevelUp, f.OffenseUp.Amount, f.OffenseUp.Remaining, Duration);
            if (f.DefenseDown.Amount > 0)
                slots[n++] = new StatusView(StatusKind.DefenseLevelDown, f.DefenseDown.Amount, f.DefenseDown.Remaining, Duration);
            if (f.Burn > 0) slots[n++] = new StatusView(StatusKind.Burn, f.Burn, f.BurnTime, Duration);
            if (f.Tremor > 0) slots[n++] = new StatusView(StatusKind.Tremor, f.Tremor, f.TremorTime, Duration);
            return n;
        }

        internal static void Tick(ref Fighter f)
        {
            if (f.AdvantageTime > 0 && --f.AdvantageTime == 0) f.Future = 0;
            if (f.HeatCooldown > 0) f.HeatCooldown--;
            if (f.ShieldLock > 0) f.ShieldLock--;
            f.OffenseUp.Tick();
            f.DefenseDown.Tick();
            if (f.TremorTime > 0 && --f.TremorTime == 0 && --f.Tremor > 0) f.TremorTime = Duration;
            if (f.BurnTime > 0)
            {
                // Refreshing lifetime never postpones a pulse. Tick once more on the last frame.
                if (++f.BurnPulse == Fight.Rate)
                {
                    f.BurnPulse = 0;
                    f.Hp = Math.Max(0, f.Hp - Absorb(ref f, f.Burn));
                }
                if (--f.BurnTime == 0) f.Burn = f.BurnPulse = 0;
            }
        }

        internal static void Resupply(ref Fighter f, Key held, bool wasLocked)
        {
            // Evaluate after contact. Block and perfect guard interrupt even on the final tick.
            if ((held & Key.Guard) == 0 || f.Mode != Motion.Guard || !f.CanResupply || (wasLocked && !f.NeedsAmmo))
            {
                f.ResupplyTicks = 0;
                return;
            }
            if (++f.ResupplyTicks < ResupplyTime) return;
            f.ResupplyTicks = 0;
            // A custom card with both abilities reloads first. Shield time never borrows reload progress.
            if (f.NeedsAmmo) f.Ammo = Magazine;
            else f.Shield = ShieldMax;
        }

        internal static void Charge(ref Fighter f)
        {
            if (!f.Kit.Future) return;
            f.Future = Math.Min(f.Future + 1, FutureLimit);
            f.AdvantageTime = FutureDuration;
        }

        // Old content packs can still request the original barrier passive.
        internal static void OnParry(ref Fighter defender)
        {
            Charge(ref defender);
            if (defender.Kit.Barrier) defender.Shield = Math.Max(defender.Shield, 40);
        }
        internal static void OnEscape(ref Fighter user)
        {
            if (user.Kit.Barrier) user.Shield = Math.Max(user.Shield, 60);
        }

        internal static int Absorb(ref Fighter target, int damage)
        {
            int blocked = Math.Min(target.Shield, damage);
            target.Shield -= blocked;
            if (blocked > 0 && target.Shield == 0 && target.Kit.BloodShield)
            {
                target.ShieldLock = LockDuration;
                target.ResupplyTicks = 0;
            }
            return damage - blocked;
        }

        internal static void OnOpener(ref Fighter f)
        {
            if (!f.Kit.BloodTears) return;
            int cost = (f.MaxHp + 99) / 100; // 1% per opener, rounded up.
            // As in PayBloodCost, the cost alone cannot kill the user.
            f.Hp = Math.Max(1, f.Hp - Absorb(ref f, cost));
        }

        internal static void RecoverBlood(ref Fighter f, int actualLifeLost)
        {
            if (!f.Kit.BloodTears || actualLifeLost <= 0) return;
            f.HealCarry += actualLifeLost;
            f.Hp = Math.Min(f.MaxHp, f.Hp + f.HealCarry / 10);
            f.HealCarry %= 10;
        }

        internal static void Ignite(ref Fighter target, int layers)
        {
            if (layers <= 0) return;
            target.Burn = Math.Min(BurnLimit, target.Burn + layers);
            target.BurnTime = Duration;
        }

        internal static void Shake(ref Fighter target, int layers)
        {
            if (layers <= 0) return;
            if (target.Tremor == 0) target.TremorTime = Duration;
            target.Tremor += layers;
        }

        internal static void Burst(ref Fighter attacker, ref Fighter target, int count, ref Feedback fx)
        {
            int actual = Math.Min(target.Tremor, count);
            if (actual <= 0) return;
            fx.Bursts = actual;
            fx.BurstLoad = actual * target.Tremor;
            target.Tremor -= actual;
            if (target.Tremor == 0) target.TremorTime = 0;
            if (attacker.Kit.Weapon == Weapon.Palermo)
                attacker.OffenseUp.Apply(EffectSource.Palermo, 2 * actual);
        }
    }
}
