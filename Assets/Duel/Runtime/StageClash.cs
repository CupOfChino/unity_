using UnityEngine;
using Duel.Core;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // A contact borrows only the outgoing pose and blade, never the skill's
        // target FX, audio, damage or movement. One visual clock per simulation.
        int clashBeat,clashAge;
        bool mirrorDuel;
        readonly Fighter[] atSteel=new Fighter[2];
        static readonly string[] valSteel={"finish_cut","rise","thrust_out1","cross_out2"};
        static readonly string[] vergSteel={"edge","high","lunge","reverse"};
        static readonly string[] bloodSteel={"ego-edge","ego-high","ego-lunge","ego-dive"};
        static readonly Skill[] valBlades={Skill.Cut,Skill.Rise,Skill.Point,Skill.Return};
        static readonly string[] bloodBlades={"ego-cleave","ego-moon","ego-thrust","ego-slash"};
        static readonly int[] angles={-48,28,-5,61};
        // Foreground arcs remain below the thin edges and contact sparks.
        static readonly Color SteelFlash=new Color(.74f,.88f,1f);
        const int SteelLayer=6;
        const float SteelScale=2f/3f;

        static Color TraceTint(in Fighter f,bool alternate)
        {
            if(f.IsRien || f.IsNinja)
                return alternate ? new Color(.64f,.49f,1) : new Color(.36f,.79f,1);
            if(f.BloodBloom)
                return alternate ? new Color(1,.24f,.48f) : new Color(.92f,.036f,.075f);
            if(f.Kit.Rig==0)
                return alternate ? new Color(.88f,.35f,1) : new Color(1,.16f,.45f);
            return alternate ? new Color(1,.8f,.24f) : new Color(1,.42f,.065f);
        }
        Color TraceTint(int seat,in Fighter f) => TraceTint(f,seat==1 && mirrorDuel);

        void SetupSteel()
        {
            foreach(string key in bloodBlades)
            {
                var clip=egoClips[key];
                var cells=clips[key]=new Sprite[clip.count];
                System.Array.Copy(egoFrames,clip.first,cells,0,cells.Length);
            }
            ClearSteel();
        }

        void ClearSteel()
        {
            clashBeat=0; clashAge=20; mirrorDuel=false;
            bladeClash=NinjaClash.Off;
            atSteel[0]=atSteel[1]=default;
        }

        void TickSteel(in Match m,in Feedback feedback)
        {
            mirrorDuel=m.P1.Role==m.P2.Role;
            if(feedback.Kind!=Contact.Clash && !feedback.WonClash)
            {
                if(clashAge<20)clashAge++;
                return;
            }
            clashBeat++;
            clashAge=0;
            atSteel[0]=last1;
            atSteel[1]=last2;
            SetNinjaClash(m,feedback);
        }

        // Matching silhouettes get complementary cuts even when both press J.
        int SteelVariant(int seat) => (clashBeat-1+seat*2)&3;
        bool HeldAtSteel(int seat,in Fighter f) =>
            clashAge<5 && f.Mode==Motion.Recoil && atSteel[seat].Attacking;

        Fighter WeaponAtSteel(int seat,in Fighter f)
        {
            var pose=atSteel[seat];
            pose.X=f.X;pose.Y=f.Y;pose.Face=f.Face;
            pose.Age=Mathf.Min(pose.Length-1,pose.Move.Wind+clashAge/2);
            return pose;
        }

        PoseSample ContactPose(int seat,Fighter f)
        {
            if(f.IsNinja)return new PoseSample {sprite=NinjaArt.Get(NinjaPose(WeaponAtSteel(seat,f))),flip=f.Face<0};
            if(f.IsRien)return RienBody(WeaponAtSteel(seat,f),false);
            int v=SteelVariant(seat);
            if(f.BloodBloom)return new PoseSample {sprite=EgoSprite(bloodSteel[v]),flip=f.Face<0};
            return new PoseSample {sprite=ResolvePose(f,(f.Kit.Rig==0?valSteel:vergSteel)[v]),flip=Mirrored(f)};
        }

        void ClashBlades(in Match m,int x,int y)
        {
            SteelSide(0,m.P1,x,y);
            SteelSide(1,m.P2,x,y);
            // The two blades already carry each fighter's colour. Leave a
            // small steel-white contact between them, including on a draw.
            Spawn("spark",x,y,1,440,12,angles[(clashBeat+1)&3],.96f,12,tint:SteelFlash);
            Spawn("flare",x,y,1,248,11,0,.85f,6,tint:SteelFlash);
            if(bladeClash==NinjaClash.Off)
                Spawn("streak",x,y,1,420,13,angles[SteelVariant(0)],.78f,6,tint:SteelFlash);
        }

        void SteelSide(int seat,Fighter f,int x,int y)
        {
            int v=SteelVariant(seat),dir=f.X<x?1:f.X>x?-1:f.Face;
            Color tint=TraceTint(seat,f);
            float tilt=angles[v]*dir;
            // Never replace a continuing super's body or restart its effects.
            if(HeldAtSteel(seat,f))
            {
                if(f.IsRien)
                {
                    var pose=WeaponAtSteel(seat,f);
                    var clip=RienSample(pose,out _);
                    if(clip!=null)
                        rienViews[seat].steel=new RienTrail {clip=clip,face=dir,
                            from=Vector2.Lerp(new Vector2(f.X,f.Y),new Vector2(x,y),1-SteelScale),duration=13};
                }
                else if(!f.IsNinja && f.Kit.Rig==0)
                {
                    int origin=x-dir*Mathf.Min(Mathf.Abs(x-f.X),208);
                    var attack=f;
                    attack.X=Mathf.RoundToInt(Mathf.Lerp(x,origin,SteelScale));
                    bladeY=Mathf.RoundToInt(Mathf.Lerp(f.Y,y-150,.52f));
                    int start=slot;
                    ValStrike(valBlades[v],attack,x,dir,false);
                    bladeY=0;
                    // A shortened attack slice leaves room for the other fighter.
                    for(int i=start;i!=slot;i=(i+1)%particles.Length)
                    {
                        var cut=particles[i];
                        cut.renderer.sortingOrder=SteelLayer;
                        cut.width*=SteelScale;
                        cut.tint.a*=.76f;
                        cut.duration=Mathf.Min(14,cut.duration);
                        Show(cut);
                    }
                }
                else if(!f.IsNinja)
                {
                    // Scorch / Dive, reverse cut, lance and a strip of the aerial sweep.
                    string clip=v==2?"lance":v==3?"bands":"arc";
                    var arc=New(x-dir*138*SteelScale,y,dir,SteelLayer,13);
                    arc.frames=clips[f.BloodBloom?bloodBlades[v]:clip];
                    arc.angle=f.BloodBloom?tilt*.33f:tilt;
                    arc.width=(v==2?810:675)*SteelScale;
                    arc.vertical=v==1 && !f.BloodBloom;
                    arc.stretch=v==3?.78f:1;
                    arc.tint=f.BloodBloom?new Color(1,.72f,.75f,.93f):new Color(1,.93f,.8f,.86f);
                    Show(arc);
                }
                // Separate the departing silhouette from the body through the hit-stop.
                var shade=atSteel[seat];
                shade.X=f.X-dir*47;shade.Y=f.Y;
                if(snapshots[seat].sprite!=null)
                    Echo(seat,shade,snapshots[seat],14,f.IsNinja?.26f:.49f,true);
            }
            if(f.IsNinja)return;
            // A coloured cutting edge on each side meets at the actual blade height.
            // Use the alpha of the existing streak for cold steel too.
            float length=Mathf.Clamp(Mathf.Abs(f.X-x)+310,436,715);
            int repeats=f.IsRien?3:f.Kit.Rig==0?2:1;
            for(int i=0;i<repeats;i++)
            {
                float angle=tilt+(i==0?0:dir*(i==1?7:-12));
                float radians=angle*Mathf.Deg2Rad;
                float span=length*(1-i*.19f);
                float along=-dir*span*.24f;
                var line=New(x+along*Mathf.Cos(radians),y+along*Mathf.Sin(radians),dir,9,11-i,i);
                line.frames=clips["streak"];line.width=span;line.angle=angle;
                line.stretch=i==0?(f.IsRien?.64f:f.Kit.Rig==0?.8f:1.25f):.32f;
                line.renderer.sharedMaterial=silhouette;
                line.tint=i==0?tint:Color.Lerp(tint,Color.white,.54f);
                line.linearFade=true;
                line.dx=along*.56f*Mathf.Cos(radians);line.dy=along*.56f*Mathf.Sin(radians);
                Show(line);
            }
        }

        // Store the actual meeting point before recoil separates the fighters.
        // This is a presentation-only choice. Identical inputs repeat the same cuts.
        enum NinjaClash { Off, Cross, Wheel, Needle, Rising, Breakthrough, Scatter }
        NinjaClash bladeClash;
        int steelX,steelY,steelFace;

        static NinjaClash ClashShape(Skill skill,int result,int beat)
        {
            if(result<0)return NinjaClash.Scatter;
            if(skill==Skill.NRise || skill==Skill.NChase)return NinjaClash.Rising;
            if(result>0)return NinjaClash.Breakthrough;
            if(skill==Skill.NPass || skill==Skill.NWheel || skill==Skill.NVoid)return NinjaClash.Wheel;
            if(skill==Skill.NPoke || skill==Skill.NMark)return NinjaClash.Needle;
            return NinjaClash.Cross+(beat-1)%3;
        }

        void SetNinjaClash(in Match m,in Feedback contact)
        {
            bladeClash=NinjaClash.Off;
            if(!m.P1.IsNinja && !m.P2.IsNinja)return;
            int seat=m.P1.IsNinja && !(m.P2.IsNinja && contact.Source<0)?0:1;
            int result=seat==0?contact.Source:-contact.Source;
            var attacker=atSteel[seat];
            bladeClash=ClashShape(attacker.Skill,result,clashBeat);
            steelFace=attacker.Face;
            steelX=contact.X;
            steelY=contact.Y>0?contact.Y:176+(m.P1.Y+m.P2.Y)/2;
            // Keep the fragments on the same palette as the winning side.
            if(result!=0)
            {
                var sparks=New(steelX,steelY,steelFace*result,12,15);
                sparks.frames=clips["spark"]; sparks.width=520;
                sparks.dx=steelFace*result*245; sparks.dy=88; sparks.angle=steelFace*result*17;
                Shade(sparks,"spark",SteelFlash);
                Show(sparks);
            }
            int sound=bladeClash==NinjaClash.Wheel?20:result<0?16:result>0?15:3;
            Voice.Sound(NinjaArt.Sound(sound),.31f);
        }

        // First nine drawings on ones, then a short stepped fade. The near
        // stroke crosses the blades while the returning arc goes behind the bodies.
        void DrawNinjaClash()
        {
            if(bladeClash==NinjaClash.Off || clashAge>=16)return;
            int frame=clashAge<9?clashAge:8+(clashAge-8)/2;
            int id=2000+((int)bladeClash-1)*100+2*frame;
            float angle=steelFace*((int)bladeClash%2==0?1:-1)*(clashAge-4)*1.6f;
            BladeLayer(id,steelX,steelY,1160,803,angle,.83f,-2,steelFace<0);
            BladeLayer(id+1,steelX,steelY,1160,803,angle,1,14,steelFace<0);
        }

#if UNITY_EDITOR
        public static void VerifySteel()
        {
            var shapes=new System.Collections.Generic.HashSet<NinjaClash> {
                ClashShape(Skill.NJab,0,1),ClashShape(Skill.NPass,0,1),ClashShape(Skill.NPoke,0,1),
                ClashShape(Skill.NRise,1,1),ClashShape(Skill.NVoid,1,1),ClashShape(Skill.NJab,-1,1)
            };
            if(shapes.Count!=6 || ClashShape(Skill.NJab,0,1)==ClashShape(Skill.NJab,0,2))
                throw new System.InvalidOperationException("Ninja clash variants");
            var val=Match.New(Role.Val,Role.Verg);
            var rien=Match.New(Role.Rien,Role.Val);
            var a=TraceTint(val.P1,false); var b=TraceTint(val.P2,false); var c=TraceTint(rien.P1,false);
            if(a==b || b==c || c==a || c==TraceTint(rien.P1,true))
                throw new System.InvalidOperationException("Clash palettes are not distinct");
            var shader=Resources.Load<Shader>("Duel/PoseEcho");
            if(!shader || shader.FindPropertyIndex(LightRamp)<0)
                throw new System.InvalidOperationException("Missing light and dust shader ramp");
            var dust=DustTint(c);
            if(dust.r>=dust.b || dust==c || SteelFlash.r>=SteelFlash.b ||
               DustTint(TraceTint(rien.P2,true))==dust)
                throw new System.InvalidOperationException("Check clash light and mirrored ground colours");
            foreach(string pose in valSteel)
                if(!Resources.Load<Texture2D>("Duel/A/"+pose))throw new System.Exception("Missing Val clash pose "+pose);
            foreach(string pose in vergSteel)
                if(!Resources.Load<Texture2D>("Duel/B/"+pose))throw new System.Exception("Missing Verg clash pose "+pose);
        }
#endif
    }
}
