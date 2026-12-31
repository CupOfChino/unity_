using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // One impulse per strike. Positive y points up in the arena. Use the
        // final facing for cross-throughs so the push follows the actual launch.
        static Vector2 StrikeAxis(in Fighter source,int face)
        {
            var move=source.Skill;
            if(!source.LegacyGroundSpin)
            {
                if(move==Skill.NJab)return new Vector2(face*.76f,-.65f);
                if(move==Skill.NDraw)return new Vector2(face*.72f,.69f);
                if(move==Skill.NThird)return new Vector2(face*.53f,source.Face==face?-.85f:.85f);
                if(move==Skill.NEnd)return new Vector2(face*.58f,-.81f);
            }
            switch(move)
            {
                case Skill.NDraw: return new Vector2(face*.68f,-.73f);
                case Skill.NThird: return new Vector2(face*.79f,.61f);
                case Skill.NCleave: return new Vector2(face*.37f,-.93f);
                case Skill.NEnd: return new Vector2(face*.86f,-.51f);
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

        // Each direct impact starts one pulse on the struck actor, including hits
        // absorbed by armour. Do not infer a hit from stun age, HP loss or chip.
        static readonly int HitWash=Shader.PropertyToID("_HitWash");
        const int FlashDuration=6;
        readonly int[] flashTicks=new int[2];
        readonly float[] flashPeaks=new float[2];
        readonly Material[] hitMaterials=new Material[2];

        void TickHitFlash(in Match m,in Feedback e,bool hit)
        {
            for(int i=0;i<2;i++)if(flashTicks[i]>0)flashTicks[i]--;
            if(!hit || e.Source==0)return;
            int seat=e.Source>0?1:0;
            flashTicks[seat]=FlashDuration;
            flashPeaks[seat]=e.ShieldDamage>0 && e.HpDamage==0 ? .24f : m.Stop>=7 ? .59f : .48f;
        }

        void DrawHitFlash(int seat,SpriteRenderer actor)
        {
            int ticks=flashTicks[seat];
            if(ticks==0)
            {
                if(actor.sharedMaterial!=regular)actor.sharedMaterial=regular;
                return;
            }
            // Blend into the sprite's own RGB so dark clothing also lights up.
            // Opacity, costume, overlap and the body silhouette remain unchanged.
            var mat=hitMaterials[seat];
            if(!mat)hitMaterials[seat]=mat=new Material(silhouette);
            float intensity=flashPeaks[seat]*Mathf.SmoothStep(0,1,Mathf.Clamp01(ticks/5f));
            mat.SetVector(HitWash,new Vector4(1,.023f,.012f,intensity));
            actor.sharedMaterial=mat;
        }

        void GuardSparks(in Fighter source,in Fighter victim,in Feedback e,int height,Color accent)
        {
            bool perfect=e.Kind==Contact.Parry;
            int dir=e.Direction;
            var point=new Vector2(e.X,height);
            if(source.IsNinja && source.Attacking && (source.BladeStorm || GroundStroke(source.Skill)>=0))
                point=BladePoint(source,victim,height,out dir);
            // Deflections fan away from the blocking edge. Keep a little of
            // the defender's accent under a shared gold or ice-white core.
            var core=perfect ? SteelFlash : new Color(1,.68f,.22f);
            var sparks=Color.Lerp(accent,core,.72f);
            Spawn("flare",point.x,point.y,1,perfect?445:282,10,0,.92f,8,tint:core);
            Spawn("spark",point.x,point.y,dir,perfect?760:584,12,dir*16,1,14,tint:sparks);
            Spawn("spark",point.x,point.y,-dir,perfect?600:430,11,-dir*46,.93f,10,tint:core);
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
            Color accent=TraceTint(e.Source>0?0:1,source);
            // A fast link keeps its four simulation stop frames. Weight belongs
            // to the image only, and is applied just once on confirmed contact.
            int weight=source.Skill switch {
                Skill.NJab => 5, Skill.NDraw => 5, Skill.NThird => 7, Skill.NEnd => 8, Skill.NCleave => 9, _ => stop
            };
            bool heavy=weight>=7;
            float strength=weight<=4 ? 4 : weight<=5 ? 8 : weight<=7 ? 15 : weight<=9 ? 21 : 26;
            if(e.Armored)strength*=.55f;
            if(kick)strength=15;
            shake=0;
            zoom=weight<=4 ? .009f : weight<=5 ? .016f : weight<=7 ? .034f : weight<=9 ? .054f : .07f;
            contrast=weight<=4 ? .17f : weight<=5 ? .25f : weight<=7 ? .37f : .52f;
            var axis=StrikeAxis(source,source.GroundSpin && e.Direction!=0?e.Direction:source.Face);
            impact=axis*strength;
            impactAge=0;
            impactLife=Mathf.Min(stop+3,12);
            kickDelay=kick ? stop : 0;

            if(source.IsNinja && (source.BladeStorm || GroundStroke(source.Skill)>=0))BladeContact(source,target,height);
            if(axis.y<-.5f && source.Skill!=Skill.NDraw && (target.Y==0 || target.OnPlatform))
            {
                // Continue the cut into the floor, under the characters.
                for(int side=-1;side<=1;side+=2)
                    Spawn("dust",target.X+side*82,target.Y+29,side,heavy?470:290,-1,0,.84f,17,2,tint:accent);
            }
            if(kick)
            {
                if(!source.Airborne)Spawn("dust",source.X+source.Face*134,source.Y+34,source.Face,630,-1,0,.88f,17,stop,tint:accent);
                Spawn("streak",target.X+source.Face*152,height,source.Face,870,8,13*source.Face,.72f,9,stop,tint:accent);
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
