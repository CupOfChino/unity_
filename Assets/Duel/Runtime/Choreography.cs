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
                case Skill.Sweep:   return new Beat("draw","finish_turn","finish_cut","cross_out1","rush");
                case Skill.Return:  return new Beat("cross","dash2","rise","finish_guard","lift");
                case Skill.Sever:   return new Beat("finish_dash","finish_spin","cross_out2","draw","heavy");
                case Skill.Hare:    return new Beat("dash2","rise","finish_spin","finish_low","cut");
                case Skill.Rabbit:  return new Beat("finish_spin","cross","aim","draw","thrust");
                case Skill.Tusk:     return new Beat("draw","thrust_out1","thrust_out2","thrust_out2","cut");
                case Skill.Thrust:   return new Beat("aim","aim_double","aim","thrust_ready","thrust");
                case Skill.Volley:   return new Beat("aim","aim_double","aim","aim","counter");
                case Skill.Elephant: return new Beat("finish_low","rise","cross_out2","draw","heavy");
                case Skill.Round:   return new Beat("thrust_ready","aim","aim_double","aim","thrust");
                case Skill.Twin:    return new Beat("aim","aim_double","aim","thrust_out2","counter");
                case Skill.Bullet:  return new Beat("thrust_out2","aim","aim_double","cross_out2","heavy");
                case Skill.Sentence:return new Beat("finish_back1","finish_back2","rise","finish_turn","cut");
                case Skill.Turn:    return new Beat("finish_low","finish_cut","cross_out1","cross","rush");
                case Skill.Pursuit: return new Beat("dash2","rise","finish_spin","finish_low","lift");
                case Skill.Impale:  return new Beat("finish_low","thrust_ready","thrust_out2","finish_retreat1","thrust");
                case Skill.Execute: return new Beat("finish_retreat1","finish_aim","finish_fire","draw","heavy");
                case Skill.Road:    return new Beat("run","edge","reverse","recoil","cut");
                case Skill.Backcut: return new Beat("run","draw","reverse","pull","rush");
                case Skill.Barrage: return new Beat("pull","sting","thrust","reverse","counter");
                case Skill.Sear:    return new Beat("set","break","high","edge","lift");
                case Skill.Slice:   return new Beat("edge","draw","edge","waist","cut");
                case Skill.Brand:   return new Beat("pull","sting","lunge","thrust","thrust");
                case Skill.Rush:    return new Beat("run","sting","lunge","brace","thrust");
                case Skill.Heel:    return new Beat("brace","wind","heel","boot","kick");
                case Skill.Plunge:  return new Beat("raise","dive","sink","draw","heavy");
                case Skill.Rebuke:  return new Beat("run","draw","edge","recoil","cut");
                case Skill.Reprise: return new Beat("reverse","pull","edge","recoil","cut");
                case Skill.Crush:   return new Beat("raise","dive","sink","brace","heavy");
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
            bool val = f.Kit.Rig==0;
            switch (f.Mode)
            {
                case Motion.Walk: return val ? (f.Direction == f.Face ? "dash1" : "draw") : "run";
                case Motion.Dash: return val ? "dash2" : "run";
                case Motion.Stagger:
                case Motion.Stun: return val ? (f.Hp == 0 ? "fallen" : "hurt") : "damage";
                case Motion.Escape:
                case Motion.Guard:
                case Motion.Block: return val ? "guard" : "brace";
                case Motion.Evade: return val ? "dodge" : "sink";
                case Motion.Broken: return val ? "fallen" : "break";
                case Motion.Recoil: return val ? "hurt" : "recoil";
                case Motion.Attack:
                    var beat = Of(f.Skill);
                    int wind = f.Move.Wind;
                    int age = f.Age;
                    // The mod's first sweep and upright turn are movement, not extra hits.
                    if (f.Skill == Skill.Elephant && age < wind)
                        return age < 2 ? "finish_low" : age < 3 ? "finish_turn" : age < 5 ? "finish_cut" :
                            age < 6 ? "cross" : age < 7 ? "cross_out1" : age < 9 ? "cross_out2" :
                            age < 12 ? "rise" : age < 14 ? "cross" : age < 16 ? "finish_spin" :
                            age < 18 ? "finish_low" : age < 20 ? "finish_turn" : age < 21 ? "cross" : "cross_out1";
                    if (f.Skill == Skill.Impale && age < wind)
                        return age < 3 ? "finish_low" : age < 10 ? "finish_dash" : age < 12 ? "finish_turn" :
                            age < 16 ? "thrust_ready" : "thrust_out1";
                    if (f.Skill == Skill.Execute && age < wind)
                        return age < 2 ? "finish_retreat1" : age < 4 ? "finish_retreat2" :
                            age < 6 ? "finish_stand1" : age < 8 ? "finish_stand2" : age < 10 ? "finish_stand3" :
                            age < 12 ? "finish_kick" : "finish_aim";
                    if (f.Skill == Skill.Elephant && age < wind + 16) return "cross_out2";
                    if (f.Skill == Skill.Volley && age < wind + 4) return age == wind+2 ? "aim_double" : "aim";
                    if (f.Skill == Skill.Sever && age >= wind - 3 && age < wind)
                        return age < wind - 1 ? "cross" : "cross_out1";
                    if (f.Age < wind / 2) return beat.Ready;
                    if (f.Age < wind) return beat.Draw;
                    return f.Age < wind + f.Move.Active + 3 ? beat.Hit : beat.Exit;
                default: return "idle";
            }
        }
    }
}
