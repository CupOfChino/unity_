using System;

namespace Duel.Core
{
    // Rank also gates Blade Ninja branches. Keep its roll and fractional points in the snapshot.
    public struct Style
    {
        public const int Step = 60, MaxRank = 6;
        public int Points, Grace, Pulse, Best;
        Skill lastOpener;
        bool repeated, ninja, halfPoint, halfDecay;
        uint hitRoll;
        internal void BladeSeed(uint seed) { ninja=true; hitRoll=seed; }
        public int Rank => Points / Step;
        public int PowerEfficiency => 100 + 3 * Rank;

        public void Tick()
        {
            if (Pulse > 0) Pulse--;
            if (Grace > 0) Grace--;
            else if (Points > 0 && (!ninja || !(halfDecay = !halfDecay))) Points--;
            if (Points == 0) lastOpener = Skill.None;
        }

        public void Earn(int amount)
        {
            if(ninja)
            {
                int halves=amount*3+(halfPoint?1:0);
                amount=halves/2;
                halfPoint=(halves&1)!=0;
            }
            int old = Rank;
            Points = Math.Min(MaxRank * Step + Step - 1, Points + amount);
            Best = Math.Max(Best, Rank);
            Grace = 135;
            if (Rank > old) Pulse = 14;
        }

        public void Hit(Fighter source)
        {
            if (!source.Chasing)
            {
                repeated = lastOpener == source.Skill;
                lastOpener = source.Skill;
            }
            int gain = 28 + (source.Chasing ? 14 : 0) + (source.Lunging ? 22 : 0);
            if (source.Move.Ender) gain += 52;
            Earn(repeated ? gain / 2 : gain);
        }

        public void Hurt()
        {
            if(ninja)
            {
                hitRoll=unchecked(hitRoll*1664525u+1013904223u);
                if((hitRoll>>30)==0)return;
                halfPoint=false;
            }
            Points = Points * 2 / 3;
            Pulse = 0;
        }
    }

    public partial struct Fighter
    {
        // Snapshot the eye before a dodge. Spending its last layers can never shorten
        // that same dodge or retroactively deny the earned follow-up.
        public int InvulnerableFrames => Role == Role.Val
            ? ((Mode == Motion.Evade ? Foresaw : !EyeHot) ? 13 : 10) : Kit.IFrames;
        public bool Dodging => Mode == Motion.Evade && Age >= (Foresaw ? 0 : 1) && Age <= InvulnerableFrames;
        public bool EarlyCounter => Mode == Motion.Evade && Age >= 11 &&
            (Perfect || (Crossed && !CancelledAttack));
        public bool Staggered => Mode == Motion.Stagger;
        public bool Protected => Protection > 0 || Mode == Motion.Escape;
        public bool CanBeChained => Stunned && !Staggered && !Protected && Hp > 0;

        public bool EscapeReady => EscapeCooldown == 0 && EnergyCount >= Fight.EscapeCost;
        public bool CanEscape(Fighter attacker) => EscapeReady && EscapeWindow(attacker);
        public bool EscapeWindow(Fighter attacker) =>
            Stunned && !Protected && !Staggered && Hp > 0 && attacker.Combo >= 3 &&
            attacker.Attacking && !attacker.IsSuper && (attacker.IsNinja ? attacker.BladeEscape :
            ((attacker.Confirm && !attacker.Move.Ender &&
            attacker.Age <= attacker.LinkEnd) || (attacker.Chasing && !attacker.Spent)));

        public int CancelCost
        {
            get
            {
                if (!Attacking || Move.Ender || IsSuper) return 0;
                if (Age < Move.Wind)
                {
                    // The first half of a heavy wind-up is a feint. Commit before travel.
                    if (ArmorSpent || (RouteKey == Key.K && Age > Move.Wind / 2)) return 0;
                    return 25;
                }
                if (Age < Move.Wind + Move.Active || !Spent) return 0;
                return Confirm ? 30 : 40;
            }
        }
    }

    public static partial class Fight
    {
        public const int StaggerPercent = 20, LoadDelay = 60, LoadDecay = 8;
        public const int EscapeCost = 1, EscapeCooldownFrames = 5 * Rate;

        // Contact only. Blocks, clashes and evasions have their own freeze rules.
        // Read the logical button from the route, even on a chord or a remapped key.
        static int HitStop(in Fighter src)
        {
            if (src.IsNinja) return src.BladeFinale ? 94 : src.Skill==Skill.NCleave ? 7 :
                src.Skill==Skill.NPair || src.Skill==Skill.NStorm ? 1 : src.Skill==Skill.NRain ? 2 : 4;
            if (src.IsSuper) return src.FullRoute ? 18 : src.ManualStep == src.RouteLength - 1 ? 20 : 13;
            if (src.Skill == Skill.Silence) return 14;
            if (src.Skill == Skill.Elephant) return 11;
            if (src.Skill == Skill.Volley || src.Move.Ender) return 9;
            if (src.RouteKey == Key.K) return 7;
            return src.RouteKey == Key.J && src.Move.Force == 1 ? 4 : 5;
        }

        // Whole groups of three toward zero. Round once after all damage factors.
        public static int Damage(FighterStats source, FighterStats target, Move move, int scale = 100, int bonus = 100) =>
            Damage(source.AttackPower, source.AttackLevel - target.DefenseLevel, move, scale, bonus, 10000);

        public static int Damage(in Fighter source, in Fighter target, Move move, int scale = 100, int bonus = 100)
        {
            // The W bonus is part of the adjusted move. Heart affects direct damage only.
            int percent = source.Role == Role.Verg ? 110 : 100;
            if (source.Skill == Skill.BloodBurst && source.ChargeTicks >= 16) percent = percent * 6 / 5;
            int basisPoints = percent * (source.Kit.BloodTears ? 105 : 100);
            if(source.IsRien || target.IsRien)
            {
                // Use exact decimal factors, with the crit applied to final damage before
                // the one whole-HP truncation. No normal combo or last-tap bonus on Furioso.
                if(source.IsRien && source.IsSuper)
                {
                    scale=100;
                    if(bonus==110) bonus=100;
                }
                int level=Math.Max(0,100+(source.AttackLevel-target.DefenseLevel)/3);
                decimal value=(decimal)source.Kit.Stats.AttackPower*move.Multiplier*scale*bonus*level*basisPoints /
                    (Move.MultiplierScale*10000000000m);
                if(source.R.Open)
                    value*=1.10m+((source.MaxHp-source.Hp)*5/source.MaxHp)*.05m;
                if(target.IsRien) value*=(100-target.R.DirectReductionPercent)/100m;
                value*=(1m-.05m*source.R.Weak)*(1m+.05m*target.R.Fragile);
                return (int)(source.IsRien && source.R.Crit ? value*1.2m : value);
            }
            return Damage(source.Kit.Stats.AttackPower, source.AttackLevel - target.DefenseLevel, move, scale, bonus, basisPoints);
        }

        static int Damage(int power, int gap, Move move, int scale, int bonus, int basisPoints)
        {
            int level = Math.Max(0, 100 + gap / 3);
            // Split before multiplying to keep maximum card values in Int64, and
            // carry the remainder so Heart, Blood Tears and charge round only once.
            long total = (long)power * move.Multiplier * scale * bonus * level;
            return (int)((total / 10000 * basisPoints + total % 10000 * basisPoints / 10000) /
                (Move.MultiplierScale * 1000000L));
        }

        public const int DashCost = 8, EvadeCost = 20, StunLimit = 3 * Rate;
        public const int ActionBuffer = 11, GuardWindow = 5;
        // Only fresh dodge presses during ordinary hit stun get the wider window.
        // Hit-stop pauses this countdown just like the rest of the action buffer.
        public const int RecoveryDodgeBuffer = 15;
        public const int NeutralEvadeSpeed = 24, DirectionalEvadeSpeed = 62;
        public const int StaggerTime = 52, StaggerDistance = 1020, SafeTime = 18;
        const int EscapeTime = 16;

        static Key Button(Key keys) => (keys & Key.L) != 0 ? Key.L :
            (keys & Key.K) != 0 ? Key.K : keys & Key.J;

        public const int RestDelay = 12;
        static void RestAfterSpend(ref Fighter f)
        {
            f.RegenDelay = RestDelay;
            f.RegenAge = 0;
        }

        static bool Pay(ref Fighter f, int cost)
        {
            int debit=StaminaCost(f,cost);
            if (f.Stamina < debit) return false;
            if (cost > 0)
            {
                SpendStamina(ref f,cost,debit);
                RestAfterSpend(ref f);
            }
            return true;
        }

        static void Recover(ref Fighter f)
        {
            f.Style.Tick();
            if (f.EscapeCooldown > 0) f.EscapeCooldown--;
            if (f.LoadQuiet > 0) f.LoadQuiet--;
            else if (f.Load > 0 && !f.Staggered)
            {
                f.LoadCarry += LoadDecay;
                f.Load -= f.LoadCarry / Rate;
                f.LoadCarry %= Rate;
            }
            if (f.Protection > 0) f.Protection--;
            if (f.RegenDelay > 0) { f.RegenDelay--; return; }
            // Ramp with time since spending. Held guard cannot bank the acceleration.
            bool guard = f.Mode == Motion.Guard || f.Mode == Motion.Block;
            f.RegenAge = guard ? 0 : Math.Min(Rate, f.RegenAge + 1);
            if (f.Stamina >= 100 || guard && !f.LegacyGuardRegen) return;
            int rate = 30 + f.RegenAge / 2;
            if (f.Mode == Motion.Guard) f.RegenFraction += 6;
            else if (f.Mode == Motion.Idle || f.Mode == Motion.Walk) f.RegenFraction += rate;
            else if (f.Stunned || f.Mode == Motion.Recoil || f.Mode == Motion.Escape ||
                     (f.Attacking && f.Age >= f.Move.Wind + f.Move.Active + 2))
                f.RegenFraction += rate / 2;
            else return;
            f.Stamina += f.RegenFraction / Rate;
            f.RegenFraction %= Rate;
        }

        const int EvasionWindow = 48;

        static bool MeetsBlade(in Fighter other,int x,int y,int width)
        {
            if(other.IsNinja)
                return BladeReach(other,x,y,width,false) || !other.LegacyBladeReach && !other.BladeStorm &&
                    BladeReach(other,x,y,width,true);
            int dx=(x-other.X)*other.Face;
            return dx>=-width && dx<=SteelReach(other)+width && BladeAt(other,y,Math.Max(0,dx),out _,width);
        }

        // Test the live blade before a side swap moves the dodger behind the source.
        // One refund per dodge, including when the blade remains active for several ticks.
        static bool NarrowEscape(ref Fighter f, Fighter other, int facing)
        {
            if (!f.Dodging || f.Protection > 0 || f.Perfect || !other.Active) return false;
            // An actual swing must intersect the body or the exact place it just vacated.
            // Cancel into empty space and crossing a mere wind-up give no perfect reward.
            if(other.GroundSpin || other.UsesHurtWidth || !other.LegacyDimension && other.DimensionCut)
            {
                int width=other.TargetWidth(f);
                if(!MeetsBlade(other,f.X,f.Y,width) && !MeetsBlade(other,f.EvadeOrigin,f.EvadeOriginY,width))return false;
            }
            else
            {
                int reach = other.Move.Reach;
                int distance=Math.Abs(other.X-f.X);
                bool blade = other.Face == -facing && distance <= reach && BladeAt(other,f.Y,distance,out _);
                int toEcho = (f.EvadeOrigin - other.X) * other.Face;
                if (!blade && (toEcho < 0 || toEcho > reach || !BladeAt(other,f.EvadeOriginY,toEcho,out _))) return false;
            }
            f.Perfect = true;
            GainPower(ref f, PerfectPower);
            f.Stamina = Math.Min(100, f.Stamina + 8);
            f.Style.Earn(f.CancelledAttack ? 90 : 32);
            f.Riposte = 34 - f.Age;
            if (f.Kit.Evasion != null && (f.Role != Role.Val || f.Foresaw)) f.RabbitTime = EvasionWindow - f.Age;
            if (f.Foresaw) PlatformEffects.SpendEye(ref f, 6);
            return true;
        }

        static void Evade(ref Fighter f, int dir)
        {
            f.RabbitTime = 0;
            bool cancel = f.Attacking;
            Enter(ref f, Motion.Evade, 20);
            f.Foresaw = f.Role == Role.Val && !f.EyeHot;
            f.CancelledAttack = cancel;
            f.EvadeOrigin = f.X;
            f.EvadeOriginY = f.Y;
            if(f.Airborne) f.AirDodgeUsed=true;
            // Lock the step length on entry. A later buffered direction cannot
            // turn a short retreat already in progress into a long evade.
            f.ShortEvade = !f.LegacyMobility && dir==0;
            f.Direction = dir == 0 ? -f.Face : dir;
            f.DodgeLock = 46;
            f.Buffer = 0;
        }

        static int Impact(Fighter source)
        {
            if(source.IsNinja) return source.Skill==Skill.NPair || source.Skill==Skill.NStorm ? 4 : source.Move.Ender ? 40 : 12;
            if(source.IsRien) return source.R.Impact;
            Skill skill = source.Skill;
            if (skill == Skill.Silence) return 55;
            if (source.Move.Ender) return 50;
            if (skill == Skill.Cut || skill == Skill.Scorch) return 10;
            if (skill == Skill.Point || skill == Skill.Burn) return 20;
            return 15;
        }

        static void AdvanceRecovery(ref Fighter f,bool holdingExecution)
        {
            // Stagger has its own finite timer. A bonus hit ends it immediately.
            bool limit = f.Stunned && !f.Staggered && !holdingExecution && ++f.StunTicks >= StunLimit;
            if (limit || (f.Length > 0 && f.Age >= f.Length))
            {
                if (limit || f.Staggered) f.Protection = SafeTime;
                if (f.Staggered) f.Load = f.LoadCarry = 0;
                Enter(ref f, Motion.Idle);
            }
            if (!f.Stunned) f.StunTicks = 0;
        }

        static void PushAway(ref Fighter f, int direction, int distance)
        {
            ReleaseArc(ref f);
            f.Drift = new Impulse(direction * distance, EscapeTime - 1, 0, f.Drift.Height);
            Enter(ref f, Motion.Escape, EscapeTime);
            f.Face = -direction;
            f.EscapeQueued = false;
            f.Buffer = 0;
            f.RabbitTime = f.TapTime = f.Riposte = f.Combo = f.StunTicks = f.GuardBuffer = 0;
        }

        static Feedback Escape(ref Match m, bool first)
        {
            ref Fighter a = ref m.P1;
            ref Fighter b = ref m.P2;
            int side = a.SideTo(b.X);
            int roomA = side > 0 ? a.X - Left : Right - a.X;
            int roomB = side > 0 ? Right - b.X : b.X - Left;
            int pushA = Math.Min(roomA, 400 + Math.Max(0, 400 - roomB));
            int pushB = Math.Min(roomB, 800 - pushA);
            ref Fighter user = ref (first ? ref a : ref b);
            user.SpendEnergy(EscapeCost);
            user.EscapeCooldown = EscapeCooldownFrames;
            PlatformEffects.OnEscape(ref user);
            PushAway(ref a, -side, pushA);
            PushAway(ref b, side, pushB);
            m.Stop = 6;
            return new Feedback { Kind = Contact.Escape, Source = first ? 1 : -1,
                X = first ? a.X : b.X, Direction = first ? side : -side };
        }
    }
}
