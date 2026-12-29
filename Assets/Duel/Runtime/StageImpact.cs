using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // One impulse per strike. Positive y points up in the arena. Use the
        // final facing for cross-throughs so the push follows the actual launch.
        static Vector2 StrikeAxis(Skill move,int face)
        {
            switch(move)
            {
                case Skill.Rise: case Skill.Return: case Skill.Reverse: case Skill.Sear:
                case Skill.BloodLift: case Skill.FuneralThree:
                    return new Vector2(face*.38f,.925f);
                case Skill.Sever: case Skill.Dive: case Skill.Crush: case Skill.Plunge:
                case Skill.BloodHeavy: case Skill.FuneralEnd:
                    return new Vector2(face*.36f,-.93f);
                case Skill.Heel: case Skill.Flow: case Skill.Silence: case Skill.Elephant:
                case Skill.BloodBurst: case Skill.Execute:
                    return new Vector2(face*.96f,.28f);
                default:
                    return new Vector2(face,0);
            }
        }

        Vector2 impact;
        int impactAge,impactLife,kickDelay;

        void ResetImpact()
        {
            impactAge=impactLife=kickDelay=0;
            foreach(var cue in linkCues) cue.Clear();
        }

        void StrikeImpact(in Fighter source,in Fighter target,int stop,int height,in Feedback e)
        {
            // The freeze clock distinguishes light, normal, heavy and finishing
            // contacts. Short taps have very little zoom and a quick release.
            bool kick=source.Skill==Skill.Silence;
            bool heavy=stop>=7;
            float strength=stop<=4 ? 4 : stop<=5 ? 8 : stop<=7 ? 15 : stop<=9 ? 21 : 26;
            if(e.Armored)strength*=.55f;
            if(kick)strength=15;
            shake=0;
            zoom=stop<=4 ? .009f : stop<=5 ? .016f : stop<=7 ? .034f : stop<=9 ? .054f : .07f;
            contrast=stop<=4 ? .17f : stop<=5 ? .25f : stop<=7 ? .37f : .52f;
            var axis=StrikeAxis(source.Skill,source.Face);
            impact=axis*strength;
            impactAge=0;
            impactLife=Mathf.Min(stop+3,12);
            kickDelay=kick ? stop : 0;

            if(axis.y<-.5f && (target.Y==0 || target.OnPlatform))
            {
                // Continue the cut into the floor, under the characters.
                for(int side=-1;side<=1;side+=2)
                    Spawn("dust",target.X+side*82,target.Y+29,side,heavy?470:290,-1,0,.84f,17,2);
            }
            if(kick)
            {
                if(!source.Airborne)Spawn("dust",source.X+source.Face*134,source.Y+34,source.Face,630,-1,0,.88f,17,stop);
                Spawn("streak",target.X+source.Face*152,height,source.Face,870,8,13*source.Face,.72f,9,stop);
            }
        }

        void AdvanceImpact()
        {
            if(impactAge<impactLife)impactAge++;
            // For the delayed launch of the kick, hold the contact still in
            // the middle, then release with the existing launch cue.
            if(kickDelay>0 && --kickDelay==0)
            {
                impact*=1.85f;
                impactAge=0;
                impactLife=11;
                zoom=.06f;
            }
        }

        Vector2 ImpactOffset()
        {
            if(impactAge>=impactLife)return Vector2.zero;
            float t=impactAge/(float)impactLife;
            // One recoil, then settle. Never depend on which frame of the
            // round the strike landed on, or accumulate sway on rapid hits.
            float push=t<.45f ? Mathf.SmoothStep(1,-.32f,t/.45f)
                              : Mathf.SmoothStep(-.32f,0,(t-.45f)/.55f);
            return impact*push;
        }
    }
}
