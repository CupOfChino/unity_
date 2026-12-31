using System;

namespace Duel.Core
{
    public enum StatusKind
    {
        Future, BloodBarrier, Ammo, Tremor, Burn, AttackLevelUp, DefenseLevelDown,
        BloodShield, Heat, Burst, ShieldLock, Heart, Eye, EyeHot, Bleed, Blind, HotTremor,
        Mask, Wound, RienHeart, Hermes, Breath, Orders, Blessing, Release, Karma, Addiction, Weak, Fragile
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
    public enum EffectSource { Palermo, Road, Silence, Blade }

    public struct TimedLevels
    {
        int palermo, road, silence, blade;
        public int Amount => palermo + road + silence + blade;
        public int Remaining { get; private set; }

        public void Apply(EffectSource source, int amount)
        {
            if (amount <= 0) return;
            switch (source)
            {
                case EffectSource.Blade: blade = Math.Min(6, blade + Math.Min(6, amount)); break;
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
        public int Speed => Kit.Stats.Speed + (IsNinja && Style.Rank==6 ? 3 : 0) + Future + (R.Open ? 2 : 0) + (R.Grin ? 2 : 0) + (Role == Role.Val ? 3 : Role == Role.Verg ? 2 : 0);
        public int AttackLevel => Kit.Stats.AttackLevel + (IsNinja ? Style.Rank : 0) + OffenseUp.Amount + R.Level + (R.Grin ? 3 : 0) + (R.Up>0 ? 3 : 0);
        public int DefenseLevel => Math.Max(0, Kit.Stats.DefenseLevel + (Role == Role.Val ? 6 : 0)
            - DefenseDown.Amount + R.Level - R.Karma/10 - (R.Down>0 ? 3 : 0));
        public bool NeedsAmmo => Kit.Weapon == Weapon.Palermo && Ammo < PlatformEffects.Magazine;
        public bool CanResupply => (IsRien && !R.Ready && EnergyCount>0) || NeedsAmmo ||
            (Kit.BloodShield && Shield == 0 && ShieldLock == 0);
    }

    public static partial class PlatformEffects
    {
        public const int Capacity = (int)StatusKind.Fragile + 1, FutureLimit = 5, Duration = 5 * Fight.Rate, FutureDuration = Duration;
        public const int Magazine = 5, ShieldMax = 600, LockDuration = 8 * Fight.Rate;
        public const int ReloadTime = Fight.Rate * 7 / 10, ResupplyTime = Fight.Rate;
        public const int BloodTearLockDuration = Fight.Rate / 4;
        public const int BurnLimit = 5, BurnInterval = Fight.Rate / 2;
        public const int EyeMax = 30, BleedMax = 5, TremorMax = 10;

        internal static void Init(ref Fighter f)
        {
            if (f.Role == Role.Val) f.Eye = EyeMax;
        }

        internal static int EyeCost(in Fighter f, int cost) =>
            f.Role == Role.Val && !f.EyeHot ? Math.Max(0, cost - 5) : cost;

        internal static void SpendEye(ref Fighter f, int count)
        {
            if (f.Role != Role.Val || f.EyeHot) return;
            f.Eye = Math.Max(0, f.Eye - count);
            f.EyeHot = f.Eye == 0;
            if (f.EyeHot || f.EyeTime == 0) f.EyeTime = Duration;
        }

        internal static void OnHitTaken(ref Fighter f)
        {
            if (f.Role != Role.Val || f.EyeHot || f.EyeGuard > 0) return;
            SpendEye(ref f, 2);
            f.EyeGuard = Fight.Rate;
        }

        public static int Read(in Fighter f, StatusView[] slots)
        {
            var kit = f.Kit;
            int n = 0;
            if (kit.Future) slots[n++] = new StatusView(StatusKind.Future, f.Future, f.AdvantageTime, FutureDuration);
            if (kit.Weapon == Weapon.Palermo) slots[n++] = new StatusView(StatusKind.Ammo, f.Ammo);
            if (f.Role == Role.Val || f.Role == Role.Verg) slots[n++] = new StatusView(StatusKind.Heart, 1);
            if (f.Role == Role.Val)
                slots[n++] = new StatusView(f.EyeHot ? StatusKind.EyeHot : StatusKind.Eye, f.Eye, f.EyeTime, Duration);
            if (kit.Barrier) slots[n++] = new StatusView(StatusKind.BloodBarrier, f.Shield);
            if (kit.BloodShield)
                slots[n++] = f.ShieldLock > 0 ? new StatusView(StatusKind.ShieldLock, 1, f.ShieldLock, LockDuration)
                    : new StatusView(StatusKind.BloodShield, f.Shield);
            var r = f.R;
            if (f.IsRien)
            {
                slots[n++] = new StatusView(r.Open ? StatusKind.Wound : StatusKind.Mask, 1);
                if (r.Open) slots[n++] = new StatusView(StatusKind.RienHeart, 1);
                slots[n++] = new StatusView(StatusKind.Hermes, r.Count);
                if (r.Breath > 0) slots[n++] = new StatusView(StatusKind.Breath, r.Breath, r.Decay, Duration);
                slots[n++] = new StatusView(StatusKind.Orders, r.Done);
                if (r.Level > 0)
                {
                    slots[n++] = new StatusView(StatusKind.Blessing, r.Level);
                    slots[n++] = new StatusView(StatusKind.Release, r.Level);
                }
                if (r.Karma > 0) slots[n++] = new StatusView(StatusKind.Karma, r.Karma);
                if (r.Grin) slots[n++] = new StatusView(StatusKind.Addiction, 1);
            }
            // 武器减益可落在所有角色身上。与平台同名的等级效果只展示一格。
            if (f.OffenseUp.Amount > 0 || r.Up > 0)
                slots[n++] = new StatusView(StatusKind.AttackLevelUp, f.OffenseUp.Amount + (r.Up > 0 ? 3 : 0),
                    Math.Max(f.OffenseUp.Remaining, r.Up), Duration);
            if (f.DefenseDown.Amount > 0 || r.Down > 0)
                slots[n++] = new StatusView(StatusKind.DefenseLevelDown, f.DefenseDown.Amount + (r.Down > 0 ? 3 : 0),
                    Math.Max(f.DefenseDown.Remaining, r.Down), Duration);
            if (r.Weak > 0) slots[n++] = new StatusView(StatusKind.Weak, r.Weak, r.WeakTime, Duration);
            if (r.Fragile > 0) slots[n++] = new StatusView(StatusKind.Fragile, r.Fragile, r.FragileTime, Duration);
            if (f.Burn > 0) slots[n++] = new StatusView(StatusKind.Burn, f.Burn, f.BurnTime, Duration);
            if (f.Tremor > 0)
                slots[n++] = new StatusView(f.HotTremor ? StatusKind.HotTremor : StatusKind.Tremor, f.Tremor, f.TremorTime, Duration);
            if (f.Bleed > 0 || f.Blind > 0)
                slots[n++] = new StatusView(f.Blind > 0 ? StatusKind.Blind : StatusKind.Bleed, f.Bleed + f.Blind, f.BleedTime, Duration);
            return n;
        }

        internal static void Tick(ref Fighter f)
        {
            if (f.AdvantageTime > 0 && --f.AdvantageTime == 0 && --f.Future > 0) f.AdvantageTime = FutureDuration;
            if (f.EyeGuard > 0) f.EyeGuard--;
            if (f.EyeTime > 0 && --f.EyeTime == 0)
            {
                f.Eye = Math.Min(EyeMax, f.Eye + (f.EyeHot ? 10 : 6));
                if (f.Eye == EyeMax) f.EyeHot = false;
                else f.EyeTime = Duration;
            }
            if (f.BleedTime > 0 && --f.BleedTime == 0) f.Bleed = f.Blind = 0;
            if (f.HeatCooldown > 0) f.HeatCooldown--;
            if (f.BloodTearLock > 0) f.BloodTearLock--;
            if (f.ShieldLock > 0) f.ShieldLock--;
            f.OffenseUp.Tick();
            f.DefenseDown.Tick();
            if (f.TremorTime > 0 && --f.TremorTime == 0)
            {
                RemoveTremor(ref f, 1);
                if (f.Tremor > 0) f.TremorTime = Duration;
            }
            if (f.BurnTime > 0)
            {
                // Refreshing lifetime never postpones a pulse. Tick once more on the last frame.
                if (++f.BurnPulse == BurnInterval)
                {
                    f.BurnPulse = 0;
                    f.Hp = Math.Max(0, f.Hp - Absorb(ref f, f.Burn));
                }
                if (--f.BurnTime == 0) f.Burn = f.BurnPulse = 0;
            }
        }

        internal static void Resupply(ref Fighter f, Key held, bool wasLocked)
        {
            // Check after contact. Taking a hit on the final tick interrupts supply.
            if ((held & Key.Special) == 0 || (f.Mode != Motion.Idle && f.Mode != Motion.Walk)
                || !f.CanResupply || (wasLocked && !f.NeedsAmmo))
            {
                f.ResupplyTicks = 0;
                return;
            }
            if (++f.ResupplyTicks < (f.NeedsAmmo ? ReloadTime : ResupplyTime)) return;
            f.ResupplyTicks = 0;
            // A custom card with both abilities reloads first. Shield time never borrows reload progress.
            if (f.NeedsAmmo) f.Ammo = Magazine;
            else f.Shield = ShieldMax;
        }

        internal static void Charge(ref Fighter f)
        {
            if (!f.Kit.Future) return;
            f.Future = Math.Min(f.Future + 1, FutureLimit);
            if (f.AdvantageTime == 0) f.AdvantageTime = FutureDuration;
        }

        // Old content packs can still request the original barrier passive.
        internal static void OnParry(ref Fighter defender)
        {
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
            if (!f.Kit.BloodTears || f.BloodTearLock > 0) return;
            f.BloodTearLock = BloodTearLockDuration;
            // Use current HP before the fee, ignoring shield. Generic cards retain their flat fee.
            bool high = f.Role == Role.Verg && !f.LegacyBlood && f.Hp * 4 > f.MaxHp * 3;
            int cost = (f.MaxHp * (high ? 4 : 3) + 199) / 200;
            // As in PayBloodCost, the cost alone cannot kill the user.
            f.Hp = Math.Max(1, f.Hp - Absorb(ref f, cost));
        }

        internal static void RecoverBlood(ref Fighter f, int actualLifeLost)
        {
            if (!f.Kit.BloodTears || actualLifeLost <= 0) return;
            // Twentieths preserve fractional healing when a hit crosses half health.
            f.HealCarry += actualLifeLost * (f.Hp * 2 < f.MaxHp ? 3 : 2);
            f.Hp = Math.Min(f.MaxHp, f.Hp + f.HealCarry / 20);
            f.HealCarry %= 20;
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
            target.Tremor = Math.Min(TremorMax, target.Tremor + layers);
        }

        // The stain belongs to the stack. A burst and natural decay both
        // remove layers, but only the last layer takes the stain with it.
        static void RemoveTremor(ref Fighter target, int count)
        {
            target.Tremor = Math.Max(0, target.Tremor - count);
            if (target.Tremor != 0) return;
            target.TremorTime = 0;
            target.HotTremor = false;
        }

        internal static void Burst(ref Fighter attacker, ref Fighter target, int count, ref Feedback fx)
        {
            int actual = Math.Min(target.Tremor, count);
            if (actual <= 0) return;
            fx.Bursts = actual;
            fx.BurstLoad = actual * target.Tremor;
            // The entire group reads the same pre-burst stack count and one hot flag.
            if (target.HotTremor)
            {
                fx.HotDamagePerBurst = 3 * target.Tremor;
                target.Hp = Math.Max(0, target.Hp - Absorb(ref target, actual * fx.HotDamagePerBurst));
            }
            RemoveTremor(ref target, actual);
            if (attacker.Kit.Weapon == Weapon.Palermo)
                attacker.OffenseUp.Apply(EffectSource.Palermo, 2 * actual);
        }
    }
}
