using Duel.Core;

namespace Duel.View
{
    // Animation is chosen from the authoritative tick. Freeze, replay and paused stepping
    // all use the same pose. Four poses per strike: anticipation / wind-up / contact / recovery.
    public readonly struct Beat
    {
        public readonly string Ready, Draw, Hit, Exit, Sound;
        public Beat(string ready, string draw, string hit, string exit, string sound)
        {
            Ready = ready; Draw = draw; Hit = hit; Exit = exit; Sound = sound;
        }

        public static Beat Of(Skill skill)
        {
            switch (skill)
            {
                case Skill.Cut:     return new Beat("draw","cross","finish_cut","cross_out1","cut");
                case Skill.Rise:    return new Beat("finish_low","finish_guard","rise","rise_end","lift");
                case Skill.Point:   return new Beat("thrust_ready","aim","thrust_out1","finish_guard","thrust");
                case Skill.Pierce:  return new Beat("draw","aim_double","thrust_out2","finish_low","counter");
                case Skill.Sweep:   return new Beat("dash2","cross","cross_out1","cross_out2","rush");
                case Skill.Return:  return new Beat("finish_turn","finish_dash","finish_spin","finish_guard","cut");
                case Skill.Sever:   return new Beat("finish_guard","finish_spin","finish_cut","finish_low","heavy");
                case Skill.Tusk:     return new Beat("thrust_ready","aim","thrust_out1","aim_double","thrust");
                case Skill.Volley:   return new Beat("aim","aim_double","thrust_out2","cross","counter");
                case Skill.Orbit:    return new Beat("cross_out1","finish_turn","finish_spin","finish_guard","lift");
                case Skill.Elephant: return new Beat("finish_guard","finish_dash","finish_cut","finish_low","heavy");
                case Skill.Scorch:  return new Beat("set","draw","edge","waist","cut");
                case Skill.Reverse: return new Beat("waist","reverse","high","pull","lift");
                case Skill.Burn:    return new Beat("pull","sting","lunge","thrust","thrust");
                case Skill.Flow:    return new Beat("set","wind","heel","brace","kick");
                case Skill.Silence: return new Beat("wind","heel","boot","set","impact");
                case Skill.Dive:    return new Beat("raise","high","dive","sink","heavy");
                case Skill.Gouge:   return new Beat("pull","thrust","stab","waist","counter");
                default: return default;
            }
        }

        public static string PoseOf(Fighter f)
        {
            bool val = f.Role == Role.Val;
            switch (f.Mode)
            {
                case Motion.Walk: return val ? (f.Direction == f.Face ? "dash1" : "draw") : "run";
                case Motion.Dash: return val ? "dash2" : "run";
                case Motion.Stagger: return val ? "hurt" : "recoil";
                case Motion.Escape:
                case Motion.Guard:
                case Motion.Block: return val ? "guard" : "brace";
                case Motion.Evade: return val ? "dodge" : "sink";
                case Motion.Broken: return val ? "fallen" : "break";
                case Motion.Recoil:
                case Motion.Stun: return val ? (f.Hp == 0 ? "fallen" : "hurt") : "recoil";
                case Motion.Attack:
                    var beat = Of(f.Skill);
                    int wind = f.Move.Wind;
                    if (f.Age < wind / 2) return beat.Ready;
                    if (f.Age < wind) return beat.Draw;
                    return f.Age < wind + f.Move.Active + 3 ? beat.Hit : beat.Exit;
                default: return "idle";
            }
        }
    }
}
