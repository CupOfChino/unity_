using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Duel.Core;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // The frame IDs mirror Tools/Pack-BladeNinja.cjs. Every sprite is registered
        // to the authored foot pivot, including the wide through-strike poses.
        static class NinjaArt
        {
            static readonly Dictionary<int,Sprite> frames=new Dictionary<int,Sprite>();
            static readonly Dictionary<int,AudioClip> sounds=new Dictionary<int,AudioClip>();
            // Ground J poses follow the six clash sheets in the pack. Weapon
            // points are in stage units, relative to the foot of a right-facing pose.
            const int FirstJ=2600,LastJ=2699,ChainJ=3800,ChainCount=44;
            const int LongJ=4100,LongCount=110,LongCut=9;
            const int ChainStart=LastJ-FirstJ+1,LongStart=ChainStart+ChainCount;
            static int EdgeIndex(int id)=>id>=LongJ ? id-LongJ+LongStart :
                id>=ChainJ ? id-ChainJ+ChainStart : id-FirstJ;
            static readonly (Vector2 hilt,Vector2 tip)[] edges=new (Vector2,Vector2)[LongStart+LongCount];
            public static bool HasEdge(int pose)=>pose is >=FirstJ and <=LastJ ||
                pose>=ChainJ && pose<ChainJ+ChainCount || pose>=LongJ && pose<LongJ+LongCount;
            public static (Vector2 hilt,Vector2 tip) Edge(int pose) => edges[EdgeIndex(pose)];
            const int SealStart=7300;
            static readonly Vector2[] mouths=new Vector2[11];
            public static bool HasMouth(int pose)=>pose>=SealStart && pose<SealStart+mouths.Length;
            public static Vector2 Mouth(int pose)=>mouths[pose-SealStart];
            public static readonly Sprite[] Dimension=new Sprite[10],Cross=new Sprite[10];
            public static readonly Sprite[] Upper=new Sprite[12],Slam=new Sprite[12],Wheel=new Sprite[12],
                Marks=new Sprite[12],Yoyo=new Sprite[17],Rain=new Sprite[8],StormFlash=new Sprite[6];
            public static readonly Sprite[] AirUp=new Sprite[12],AirDown=new Sprite[12],AirSpin=new Sprite[14],
                Release=new Sprite[13],PairRelease=new Sprite[13],
                Poke=new Sprite[8],Pass=new Sprite[9];
            static readonly int[] counters=new int[5];
            public static int Counter(int beat){Get(0); return counters[Mathf.Clamp(beat,1,5)-1];}
            static readonly int[] stormPoses=new int[5*StormTicks];
            public static int Storm(int index)
            {
                Get(0);
                return stormPoses[index];
            }
            static readonly Sprite[][] cuts=new Sprite[LongCut+6][];
            public static readonly Sprite[] ContactFlash=new Sprite[8];
            static readonly Sprite[][] misses=new Sprite[LongCut+6][];
            static readonly Sprite[] longBlock=new Sprite[10];
            static readonly Sprite[] blockedCleave=new Sprite[10];
            public static Sprite[] Cut(int index,int stop)
            {
                Get(0);
                if(stop==0)return misses[index];
                if(index==LongCut+4 && stop==4)return longBlock;
                return index==4 && stop==4 ? blockedCleave : cuts[index];
            }
            public static Sprite Get(int id)
            {
                if(frames.Count==0 || !frames[0])Load();
                return frames[id];
            }
            public static AudioClip Sound(int id)
            {
                Get(0);
                return sounds[id];
            }
            // The old close-ups extend the steel well past the active stroke.
            // Make the alternate projection once at load. Keep the whole body,
            // hand and guard at their native scale and the same foot pivot.
            const int ShortSteel=5000,SecondSteel=6000;
            static int Projection(int id,bool second=false) => second
                ? (id is 704 or 707 or 708 ? 495 : 0)
                : id switch {
                    704 or 705 => 650,
                    >=1010 and <=1012 or 1014 or 1015 or >=1608 and <=1614 => 610,
                    _ => 0
                };
            public static int ProjectedKey(int id,bool second=false) =>
                Projection(id,second)==0 ? id : id+(second?SecondSteel:ShortSteel);

            static void ProjectSteel(int id,Texture2D tex,int x,int y,bool second)
            {
                int cap=Projection(id,second);
                if(cap==0)return;
                const float pixels=.41f/BodyScale;
                int w=tex.width,h=tex.height;
                var rgba=tex.GetPixels32();
                int pivot=x+Mathf.RoundToInt((id<1000?370:456)*pixels);
                int limit=x+Mathf.RoundToInt(cap*pixels), tip=pivot;
                for(int row=0;row<h;row++)
                    for(int col=w-1;col>tip;col--)
                        if(rgba[row*w+col].a>144){tip=col;break;}
                int key=ProjectedKey(id,second);
                if(tip<=limit){frames.Add(key,frames[id]);return;}
                float ratio=(tip-pivot)/(float)(limit-pivot);
                for(int col=pivot+1;col<w;col++)
                {
                    float u=pivot+(col-pivot)*ratio;
                    int a=(int)u;
                    for(int line=0;line<w*h;line+=w)
                        rgba[line+col]=a+1<w?Color32.Lerp(rgba[line+a],rgba[line+a+1],u-a):default;
                }
                var blade=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                blade.SetPixels32(rgba);
                blade.Apply(false,true);
                frames.Add(key,Sprite.Create(blade,new Rect(0,0,w,h),
                    new Vector2((float)x/w,1-(float)y/h),.41f,0,SpriteMeshType.FullRect));
            }

            // Authored with Tools/BakeBladeSheath.cjs. Each cropped image
            // carries its own foot pivot and scabbard mouth before mirroring.
            static void LoadSheath()
            {
                using var r=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"BladeSheath.bytes")));
                const float ppu=.41f;
                for(int i=0;i<mouths.Length;i++)
                {
                    if(r.ReadInt32()!=SealStart+i)throw new InvalidDataException("Blade sheath pose "+i);
                    int x=r.ReadInt32(),y=r.ReadInt32();
                    mouths[i]=new Vector2(r.ReadInt32(),-r.ReadInt32())*(BodyScale/ppu);
                    var tex=new Texture2D(2,2,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                    if(!tex.LoadImage(r.ReadBytes(r.ReadInt32()),true))throw new InvalidDataException("Blade sheath PNG "+i);
                    frames.Add(SealStart+i,Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),
                        new Vector2((float)x/tex.width,1-(float)y/tex.height),ppu,0,SpriteMeshType.FullRect));
                }
                if(r.ReadInt32()!=-1)throw new InvalidDataException("Blade sheath count");
            }

            static void Load()
            {
                frames.Clear(); sounds.Clear();
                LoadSheath();
                string path=Path.Combine(Application.streamingAssetsPath,"BladeNinja.bytes");
                using var r=new BinaryReader(File.OpenRead(path));
                for(int id=r.ReadInt32();id>=0;id=r.ReadInt32())
                {
                    int x=r.ReadInt32(),y=r.ReadInt32();
                    var tex=new Texture2D(2,2,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                    bool project=Projection(id)!=0 || Projection(id,true)!=0;
                    if(!tex.LoadImage(r.ReadBytes(r.ReadInt32()),!project))throw new InvalidDataException("Blade pose "+id);
                    var pivot=new Vector2((float)x/tex.width,1-(float)y/tex.height);
                    bool pose=id<1800 || id>=FirstJ && id<=LastJ || id>=3700 && id<=3713 ||
                        id>=ChainJ && id<ChainJ+ChainCount || id>=LongJ && id<LongJ+LongCount;
                    frames.Add(id,Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),pivot,
                        pose ? .41f : 1,0,SpriteMeshType.FullRect));
                    if(project)
                    {
                        ProjectSteel(id,tex,x,y,false);
                        ProjectSteel(id,tex,x,y,true);
                        tex.Apply(false,true);
                    }
                }
                for(int id=r.ReadInt32();id>=0;id=r.ReadInt32())
                {
                    var bytes=r.ReadBytes(r.ReadInt32());
                    var samples=new float[bytes.Length/2];
                    for(int j=0;j<samples.Length;j++)samples[j]=BitConverter.ToInt16(bytes,j*2)/32768f;
                    var clip=AudioClip.Create("Blade "+id,samples.Length/2,2,44100,false);
                    clip.SetData(samples,0);
                    sounds.Add(id,clip);
                }
                for(int i=0;i<cuts.Length;i++)
                {
                    int start=i<5 ? 2700+10*i : i<LongCut ? 3900+10*(i-5) : 4300+10*(i-LongCut);
                    bool heavy=i==4 || i==LongCut+4;
                    cuts[i]=new Sprite[10];
                    misses[i]=new Sprite[10];
                    for(int j=0;j<10;j++)
                    {
                        cuts[i][j]=frames[start+j];
                        misses[i][j]=j==0 || !heavy && j>=7 ? cuts[i][j] : frames[start+100+j];
                        if(i==LongCut+4)longBlock[j]=j<=4?cuts[i][j]:frames[4470+j];
                        if(i==4)blockedCleave[j]=j<=4?cuts[i][j]:frames[2900+j];
                    }
                }
                for(int i=0;i<ContactFlash.Length;i++)ContactFlash[i]=frames[2750+i];
                for(int slot=0;slot<edges.Length;slot++)
                {
                    int id=slot<ChainStart ? FirstJ+slot : slot<LongStart ? ChainJ+slot-ChainStart : LongJ+slot-LongStart;
                    if(r.ReadInt32()!=id || !frames.TryGetValue(id,out var key) ||
                        !Mathf.Approximately(key.pixelsPerUnit,.41f))
                        throw new InvalidDataException("Missing Blade ground pose or weapon points: "+id);
                    edges[slot]=(new Vector2(r.ReadSingle(),r.ReadSingle()),
                        new Vector2(r.ReadSingle(),r.ReadSingle()));
                }
                if(r.ReadInt32()!=-1)throw new InvalidDataException("Blade weapon points");
                void Strip(Sprite[] sprites,int first)
                {
                    for(int i=0;i<sprites.Length;i++)sprites[i]=frames[first+i];
                }
                Strip(Dimension,3200); Strip(Cross,3210);
                Strip(Upper,3300); Strip(Slam,3320); Strip(Wheel,3340); Strip(Marks,3360);
                Strip(Yoyo,3380); Strip(Rain,3400); Strip(StormFlash,3420);
                Strip(AirUp,3440); Strip(AirDown,3460); Strip(AirSpin,3480);
                Strip(Release,3600); Strip(PairRelease,3620);
                Strip(Poke,3640); Strip(Pass,3650);
                OrbitBlades.Prepare();
                foreach(int first in new[]{3000,3050,3500,3550,4500,4550,4600,4650})
                    for(int i=0;i<5*(StormTicks-1);i++)
                        if(!frames.ContainsKey(first+i))throw new InvalidDataException("Blade storm cut "+(first+i));
                for(int i=0;i<stormPoses.Length;i++)
                {
                    int id=r.ReadInt32();
                    if(id<2660 || id>LastJ)
                        throw new InvalidDataException("Blade storm key "+i);
                    stormPoses[i]=id;
                }
                for(int i=0;i<counters.Length;i++)
                {
                    int beat=r.ReadInt32();
                    if(beat<1 || beat>5)throw new InvalidDataException("Storm counter "+i);
                    counters[i]=beat;
                }
            }
        }

        const int StormTicks=8;
        readonly int[] previousStormLength=new int[2];
        // The other hand opens from a complementary guard. Keep the end of
        // its return stroke across a fast re-tap, including its moving trail.
        static int StormPose(in Fighter f,int beat,int age) => age>10 || age<0 ? 0 :
            NinjaArt.Storm((Mathf.Clamp(beat,1,5)-1)*StormTicks+Math.Min(age,StormTicks-1))+
                (f.LegacyBladeReach?0:1500);

        const float BrushScale=1.2f*BodyScale/.41f;
        void BrushLayer(int id,int x,int y,int dir,float alpha,float scale,int order)
        {
            var rect=NinjaArt.Get(id).rect;
            BladeLayer(id,x,y,rect.width*scale,rect.height*scale,0,alpha,order,dir<0);
        }
        void StormCut(in Fighter f,int beat,int t,int x,int y,int dir,float opacity,bool shadow=false)
        {
            if(t<0 || t>=StormTicks-1)return;
            // Foot space is mirrored only for facing. The two sides have
            // independently drawn near and far edges, even on the same beat.
            int key=(Mathf.Clamp(beat,1,5)-1)*(StormTicks-1)+t;
            // Long-blade strips were authored in 3/4 space. Only the light
            // scales up here. The rig and the world-space hand stay at 1:1.
            bool longBlade=!f.LegacyBladeReach;
            float scale=longBlade?BrushScale*4/3:BrushScale;
            BrushLayer((longBlade?4600:3500)+(shadow?50:0)+key,x,y,dir,opacity,scale,-3);
            BrushLayer((longBlade?4500:3000)+(shadow?50:0)+key,x,y,dir,opacity,scale,shadow?7:8);
        }

        // Zero denotes an authored attack drawing, not a new recovery key.
        // Keep both the live edge and the turn-through of each stroke. The
        // simulation delays the start of the return for longer follow-throughs.
        static int ReturnPose(in Fighter f)
        {
            if(f.LegacySheath || !f.Attacking || f.BladeFinale)return 0;
            if(f.DimensionCut)
                return f.Age switch {
                    0=>7304, 1=>7305, 2 or 3=>7306, 4 or 5=>7307, 6 or 7=>7308,
                    <=12=>7304, <=15=>7309, _=>7310
                };
            int beat=f.SheathBeat;
            // A few imported tails already hide the weapon or begin an
            // unrelated return. Keep their last open drawing until this
            // move's recovery, so the blade never pops back out on +3.
            if(beat<3 && f.BladeBeat>=4)
            {
                if(f.Skill==Skill.NThird)return 4128;
                if(f.Skill==Skill.NMark)return 4208;
                if(f.BladeBeat>=7 && f.Skill is Skill.NFall or Skill.NPress)
                    return NinjaArt.ProjectedKey(1614);
            }
            if(beat<3)return 0;
            // The punch, arrows and yo-yo already have their blade inside
            // the scabbard. Close the free hand over the hilt without pulling it out.
            if(f.Skill is Skill.NPoke or Skill.NRise or Skill.NChase or Skill.NRain or Skill.NBall)
                return beat switch {3=>7310,4=>7309,_=>7304};
            if(beat==3)return f.Skill is Skill.NDraw or Skill.NAir or Skill.NSpin ? 7300:7301;
            return beat switch {4=>7302,5=>7303,_=>7304};
        }

        static int NinjaPose(in Fighter f)
        {
            if(f.Hp<=0)return 405;
            if(f.Mode==Motion.Recoil)return 103;
            if(f.Stunned)return 201+Math.Min(3,f.Age/4);
            if(f.Mode==Motion.Guard || f.Mode==Motion.Block)return 100+Math.Min(3,f.Age);
            if(f.Mode==Motion.Evade || f.Mode==Motion.Escape)return 300+Math.Min(4,f.Age/4);
            if(!f.Attacking)return f.N.EchoTicks>172?602:0;
            int returning=ReturnPose(f);
            if(returning!=0)return returning;
            int a=f.Age,w=f.Move.Wind;
            bool original=f.LegacyFacing;
            int AirPose(int id,bool second=false) => original?id:NinjaArt.ProjectedKey(id,second);
            int Clip(int start,int contact,int last) => a<=w ? start+(contact-start)*a/w :
                contact+Math.Min(last-contact,(last-contact)*(a-w)/10);
            // Show the three follow-through drawings even when J is linked at +4.
            int Ground(int start,int contact,int last)
            {
                int t=a-w;
                if(t<=0)return start+(contact-start)*a/w;
                if(t<=3)return contact+t;
                return contact+3+((last-contact-3)*Math.Min(t-3,7)+3)/7;
            }
            if(!f.LegacyBladeReach)
            {
                switch(f.Skill)
                {
                    case Skill.NJab:return Ground(4100,4105,4109);
                    case Skill.NDraw:return Ground(4110,4115,4119);
                    case Skill.NThird:return Ground(4120,4125,4129);
                    case Skill.NEnd:return Ground(4130,4137,4143);
                    case Skill.NCleave:return Ground(4144,4153,4159);
                    case Skill.NMark:return Ground(4200,4205,4209);
                }
            }
            switch(f.Skill)
            {
                case Skill.NJab when !f.LegacyGroundSpin:return Ground(3800,3805,3809);
                case Skill.NDraw when !f.LegacyGroundSpin:return Ground(3810,3815,3819);
                case Skill.NThird when !f.LegacyGroundSpin:return Ground(3820,3825,3829);
                case Skill.NEnd when !f.LegacyGroundSpin:return Ground(3830,3837,3843);
                case Skill.NJab:return Ground(2600,2605,2609);
                case Skill.NDraw: case Skill.NMark:return Ground(2610,2615,2619);
                case Skill.NThird:return Ground(2620,2625,2629);
                case Skill.NEnd:return Ground(2630,2637,2643);
                case Skill.NCleave:return Ground(2644,2653,2659);
                case Skill.NPoke:return f.N.IsCharging?1500:Clip(500,503,505);
                case Skill.NRise: case Skill.NChase:
                    if(f.N.IsCharging)return 1500+Math.Min(2,a/10);
                    return (a-w) switch { < -1=>1503,-1=>1504,0=>1505,1=>1506,2 or 3=>1507,
                        _=>1508+Math.Min(4,(a-w-4)/2) };
                case Skill.NAir:
                    return AirPose((a-w) switch { <= -5=>700,-4=>2622,-3=>2624,-2 or -1=>704,0=>705,
                        1=>708,2=>2614,3=>703,_=>706 });
                case Skill.NSpin:
                    // Six windup drawings turn under the blade. The shoulder
                    // opens on impact, and the point clears the head at +3.
                    return a-w>=8 ? 710 : 3706+Math.Max(-6,a-w);
                case Skill.NAirTwo:
                    return AirPose((a-w) switch { <= -4=>706,-3=>2633,-2=>2632,-1=>706,0=>2661,
                        1=>707,2=>704,3=>708,4=>709,_=>710 },true);
                case Skill.NPass:return Clip(1100,1104,1112);
                case Skill.NWheel: case Skill.NVoid:return AirPose(Clip(1000,1010,1018));
                case Skill.NRain:return Clip(1200,1207,1210);
                case Skill.NCross:return Clip(1300,1308,1317);
                case Skill.NStorm: case Skill.NPair:return StormPose(f,f.N.Beats,a);
                case Skill.NSlam: case Skill.NFall: case Skill.NPress:return AirPose(Clip(1600,1608,1618));
                case Skill.NBall:return Clip(800,806,820);
                case Skill.NFinish: case Skill.NExecute:return a<w?1700+Math.Min(6,a*7/w):1725;
                default:return Clip(900,909,924);
            }
        }

        void BladeAudio(in Fighter f,in Fighter last,bool swing,in Match m,int owner)
        {
            if(!f.IsNinja)return;
            if(f.N.EchoTicks>last.N.EchoTicks)Voice.Sound(NinjaArt.Sound(20),.52f);
            if(f.BladeStorm && f.N.StormReturned && !last.N.StormReturned)
                Voice.Sound(NinjaArt.Sound(35+Mathf.Clamp(f.N.Beats-1,0,4)),.36f);
            if(f.BladeFinale)
            {
                if(f.Age==0 && !last.BladeFinale)Voice.Sound(NinjaArt.Sound(13),.48f);
                if(swing)Voice.Sound(NinjaArt.Sound(14),.68f);
                if(m.LegacySever)
                {
                    if(f.Confirm && m.Stop==35)Voice.Sound(NinjaArt.Sound(15),.56f);
                    if(f.Confirm && m.Stop==16)Voice.Sound(NinjaArt.Sound(17),.72f);
                }
                else if(m.SeverSide==owner)
                {
                    if(m.SeverAge==CloseStart)Voice.Sound(NinjaArt.Sound(15),.56f);
                    if(m.SeverAge==Fight.SeverLatch)Voice.Sound(NinjaArt.Sound(16),.70f);
                    if(m.SeverAge==Fight.SeverShatter)Voice.Sound(NinjaArt.Sound(17),.72f);
                }
            }
            else if(swing)
            {
                int id=f.Skill switch {
                    Skill.NRise or Skill.NChase => 11, Skill.NWheel or Skill.NVoid => 6,
                    Skill.NPass => 7, Skill.NRain => 8, Skill.NCross => 9,
                    Skill.NCleave or Skill.NSlam or Skill.NFall or Skill.NPress => 12,
                    Skill.NStorm or Skill.NPair => 30+Mathf.Clamp(f.N.Beats-1,0,4),
                    Skill.NBall => 22, Skill.NDim or Skill.NPerfect or Skill.NPerfect2 or Skill.NPerfect3 => 4,
                    _ => 19
                };
                Voice.Sound(NinjaArt.Sound(id),.42f);
            }
        }

        readonly List<SpriteRenderer> bladeLayers=new List<SpriteRenderer>();
        int bladeUsed;

        void BladeLayer(int id,float x,float y,float width,float height,float angle,float opacity,int order=9,bool flip=false)
        {
            if(opacity<=0 || width<=0 || height<=0)return;
            if(bladeLayers.Count==bladeUsed)bladeLayers.Add(Renderer("刀忍",order));
            var r=bladeLayers[bladeUsed++];
            r.enabled=true; r.sortingOrder=order;
            r.sprite=NinjaArt.Get(id);
            r.color=new Color(1,1,1,Mathf.Clamp01(opacity));
            r.flipX=flip;
            r.transform.SetPositionAndRotation(new Vector3(x,y+900-Floor,0),Quaternion.Euler(0,0,angle));
            r.transform.localScale=new Vector3(width/r.sprite.rect.width,height/r.sprite.rect.height,1);
        }

        void BladeEcho(int pose,float x,float y,int face,float alpha)
        {
            if(alpha<=0)return;
            BladeLayer(pose,x,y,1,1,0,alpha,-1);
            var r=bladeLayers[bladeUsed-1];
            r.transform.localScale=Vector3.one*BodyScale;
            r.color=new Color(.24f,.75f,1,alpha); r.flipX=face<0;
        }

        static int GroundStroke(Skill skill) => skill switch {
            Skill.NJab => 0, Skill.NDraw or Skill.NMark => 1,
            Skill.NThird => 2, Skill.NEnd => 3, Skill.NCleave => 4, _ => -1
        };

        // StageMotion keeps the pose echo short over animated trails.
        static bool HasBladeStrip(Skill skill) => skill switch {
            Skill.NPoke or Skill.NPass or Skill.NAir or Skill.NAirTwo or Skill.NSpin or
            Skill.NRise or Skill.NChase or Skill.NSlam or Skill.NFall or Skill.NPress or
            Skill.NWheel or Skill.NVoid or Skill.NRain or Skill.NCross or Skill.NBall or
            Skill.NDim or Skill.NPerfect or Skill.NPerfect2 or Skill.NPerfect3 => true,
            _ => false
        };

        // Docs/BladeNinja/VFX/Nano/build.cjs projects seven knife strokes onto
        // tilted ellipses. Bake just one shared, tapering stroke in two halves
        // so each pass can move behind the target and back across the torso.
        static class OrbitBlades
        {
            const int Width=448, Half=128, Life=8;
            public static readonly Sprite[] Near=new Sprite[Life], Far=new Sprite[Life];
            public static readonly (int delay,float angle,float radius,float tilt,float offset)[] Cuts={
                (0,49,218,.24f,15), (1,-24,266,.28f,-28), (3,82,254,.37f,22),
                (4,-62,215,.52f,-11), (6,18,254,.39f,-22), (8,-39,285,.38f,21), (10,37,304,.56f,5)
            };

            public static void Prepare()
            {
                if(Near[0])return;
                // One atlas per pose. The two halves meet at their shared equator.
                var rgba=new Color32[Width*Half*2];
                for(int k=0;k<Life;k++)
                {
                    Array.Clear(rgba,0,rgba.Length);
                    float t=(k+1f)/Life;
                    float head=-2.8f+5.55f*(1-Mathf.Pow(1-t,2.2f));
                    float tail=-Mathf.PI+4.95f*Mathf.Pow(t,1.78f);
                    for(int y=0;y<Half*2;y++)
                    for(int x=0;x<Width;x++)
                    {
                        float u=(x+.5f-Width/2)/184, v=(y+.5f-Half)/86;
                        float r=u*u+v*v;
                        if(r<.29f || r>1.95f)continue;
                        float q=(Mathf.Atan2(v,u)-tail)/(head-tail);
                        if(q<=0 || q>=1)continue;
                        // Signed distance along the normal of the ellipse. The
                        // sharp white lip leads a wider, split cobalt wake.
                        float d=(1-Mathf.Sqrt(r))*Mathf.Sqrt(r/(u*u/(184*184)+v*v/(86*86)));
                        float w=6.4f*Mathf.Pow(Mathf.Sin(q*Mathf.PI),.74f)*(.39f+q);
                        float bands=d/Mathf.Max(.2f,w);
                        if(bands< -3.4f || bands>6.8f)continue;
                        var ink=bands switch {
                            >=-.84f and <=.58f => new Color32(239,253,255,255),
                            >=-1.1f and <=1.02f => new Color32(113,222,255,250),
                            >=-1.45f and <=1.55f => new Color32(10,139,255,248),
                            >=2.73f and <=2.97f => new Color32(86,202,255,218),
                            >=-1.72f and <=2.1f => new Color32(13,69,254,188),
                            >=-2.12f and <=3.6f => new Color32(7,55,239,80),
                            _ => new Color32(39,70,251,28)
                        };
                        ink.a=(byte)(ink.a*Mathf.Clamp01(w));
                        rgba[y*Width+x]=ink;
                    }
                    var tex=new Texture2D(Width,2*Half,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                    tex.SetPixels32(rgba);
                    tex.Apply(false,true);
                    Near[k]=Sprite.Create(tex,new Rect(0,0,Width,Half),new Vector2(.5f,1),1,0,SpriteMeshType.FullRect);
                    Far[k]=Sprite.Create(tex,new Rect(0,Half,Width,Half),new Vector2(.5f,0),1,0,SpriteMeshType.FullRect);
                }
            }
        }

        void DimensionCut(in Fighter actor)
        {
            // The particle clock continues in hitstop. PinX/Y are sampled once
            // on the windup. Neither a cancel nor a dodge drags the blades.
            int x=actor.N.PinX, y=actor.N.PinY+Fight.BodyHeight/2, dir=actor.Face;
            int step=(int)actor.Skill-(int)Skill.NPerfect;
            float turn=step switch { 1=>-53, 2=>71, -1=>23, _=>0 };
            float size=step switch { 1=>.96f, 2=>1.08f, -1=>.88f, _=>1 };
            float alpha=actor.Confirm ? 1 : .64f;
            // The central strike and the glass fragments are the existing
            // frame track. The orbiting blades remain independent of the flash.
            var core=New(x,y,dir,7,NinjaArt.Dimension.Length);
            core.frames=NinjaArt.Dimension;
            core.angle=turn*dir;
            core.width=740*size;
            core.tint.a=alpha;
            Show(core);
            for(int i=0;i<OrbitBlades.Cuts.Length;i++)
            {
                var (delay,angle,radius,tilt,offset)=OrbitBlades.Cuts[i];
                float rotation=(turn+angle)*dir;
                float a=rotation*Mathf.Deg2Rad;
                int face=(i+step)%2==0 ? dir : -dir;
                for(int layer=0;layer<2;layer++)
                {
                    bool near=layer==1;
                    var frames=near?OrbitBlades.Near:OrbitBlades.Far;
                    var p=New(x-Mathf.Sin(a)*offset,y+Mathf.Cos(a)*offset,face,near?8:-1,frames.Length,delay);
                    p.frames=frames;
                    p.width=2.23f*radius*size;
                    p.growth=.18f*p.width;
                    p.stretch=tilt*(184f/86);
                    p.angle=rotation;
                    p.tint=near ? new Color(1,1,1,alpha) : new Color(.46f,.62f,1,.84f*alpha);
                    Show(p);
                }
            }
            // Keep the authored single / paired closing cut as a short accent.
            // Only a confirmed hit earns this extra flash.
            if(!actor.Confirm)return;
            bool pair=actor.DimensionPair;
            var end=pair?NinjaArt.PairRelease:NinjaArt.Release;
            var accent=New(x,y,dir,9,end.Length,4);
            accent.frames=end;
            accent.angle=dir*turn;
            accent.texelScale=.68f*size;
            accent.tint.a=pair?.88f:.70f;
            Show(accent);
        }

        void BladeCut(in Fighter actor,in Fighter target,int stop)
        {
            // The editor bakes these at three texels per four stage units.
            void Trail(Sprite[] strip,int x,int y,int face,float alpha=1,int age=0)
            {
                var p=New(x,y,face,8,strip.Length,-age);
                p.frames=strip;
                p.texelScale=4f/3f;
                p.tint.a=alpha;
                Show(p);
            }
            if(actor.Skill==Skill.NRain)
            {
                // Continue all seven lanes after cancelling into the cross.
                for(int i=-3;i<=3;i++)
                    Trail(NinjaArt.Rain,actor.N.PinX+i*66,actor.N.PinY,1,1,2-Math.Abs(i)*2);
                return;
            }
            bool wheel=actor.Skill==Skill.NWheel || actor.Skill==Skill.NVoid;
            if(wheel && actor.Confirm)
                Trail(NinjaArt.Marks,target.X,target.Y+138,actor.Face);
            var move=actor.Skill;
            // The four held keys share the contact pose. On a miss the hand
            // moves immediately, so start on the last of those keys.
            int skip=Mathf.Clamp(4-stop,0,4);
            bool crossed=actor.N.MarkLife>0 && actor.Confirm && !actor.N.EchoOnly;
            int origin=actor.N.OtherX;
            bool FromFoot(int x,int y,int face,float alpha,bool shade=false)
            {
                switch(move)
                {
                    case Skill.NRise: case Skill.NChase:
                        Trail(NinjaArt.Upper,x,y,face,alpha,skip);break;
                    case Skill.NPoke:
                        Trail(NinjaArt.Poke,x+face*220,y+166,face,alpha);break;
                    case Skill.NPass:
                        // Anchor the streak between the real pre-step foot
                        // and the outgoing hand. A miss never teleports.
                        int start=crossed && !shade ? origin : x;
                        var p=New((start+x+face*316)*.5f,y+109,face,8,NinjaArt.Pass.Length);
                        p.frames=NinjaArt.Pass;
                        p.width=Math.Abs(x-start)+630;
                        p.stretch=1240/p.width;
                        p.tint.a=alpha;
                        Show(p);
                        break;
                    case Skill.NSpin:
                        Trail(NinjaArt.AirSpin,x,y,face,alpha,skip);break;
                    case Skill.NAir: case Skill.NAirTwo:
                        Trail(move==Skill.NAir?NinjaArt.AirUp:NinjaArt.AirDown,x,y,face,alpha,skip);break;
                    case Skill.NSlam: case Skill.NFall: case Skill.NPress:
                        Trail(NinjaArt.Slam,x+face*156,y+196,face,alpha);break;
                    case Skill.NWheel: case Skill.NVoid:
                        Trail(NinjaArt.Wheel,x+face*111,y+121,face,alpha);break;
                    case Skill.NBall:
                        Trail(NinjaArt.Yoyo,x+face*161,y+251,face,alpha);break;
                    default:return false;
                }
                return true;
            }
            if(FromFoot(actor.X,actor.Y,actor.Face,1))
            {
                if(actor.N.EchoTicks>0)
                    FromFoot(actor.N.EchoX,actor.N.EchoY,target.X>actor.N.EchoX?1:-1,
                        Mathf.Min(.38f,actor.N.EchoTicks/25f),true);
                return;
            }
            if(move>=Skill.NDim && move<=Skill.NPerfect3)
            {
                DimensionCut(actor);
                return;
            }
            if(move==Skill.NCross)
            {
                int x=actor.Confirm?target.X:actor.X+actor.Face*243;
                int y=actor.Confirm?target.Y:actor.Y;
                var p=New(x,y+138,actor.Face,8,NinjaArt.Cross.Length);
                p.frames=NinjaArt.Cross;
                p.width=680;
                Show(p);
                return;
            }
            int stroke=GroundStroke(actor.Skill);
            if(stroke<0)return;
            if(!actor.LegacyBladeReach)stroke=actor.Skill==Skill.NMark?14:9+stroke;
            else if(!actor.LegacyGroundSpin && stroke<4 && actor.Skill!=Skill.NMark)stroke+=5;
            var frames=NinjaArt.Cut(stroke,stop);
            void Paint(int x,int y,int face,float alpha)
            {
                var p=New(x,y,face,8,frames.Length);
                p.frames=frames;
                // Two texels per stage pixel versus 6 * .4 for a body frame.
                p.texelScale=BrushScale;
                p.tint.a=alpha;
                Show(p);
            }
            Paint(actor.X,actor.Y,actor.Face,1);
            if(actor.N.EchoTicks>0)
                Paint(actor.N.EchoX,actor.N.EchoY,target.X>actor.N.EchoX?1:-1,
                    Mathf.Min(.62f,actor.N.EchoTicks/25f));
        }

        // Contact is independent of the tip trail. Intersect the target with
        // the actual edge, including the mirrored blade when only W lands.
        Vector2 BladePoint(in Fighter src,in Fighter dst,int height,out int dir)
        {
            bool returning=src.BladeStorm && src.N.StormReturned;
            bool echo=src.N.EchoOnly || returning;
            dir=echo ? (dst.X>=src.N.EchoX?1:-1) :
                src.GroundSpin ? (dst.X>=src.X?1:-1) : src.Face;
            int x=echo?src.N.EchoX:src.X, y=echo?src.N.EchoY:src.Y;
            Vector2 point=new Vector2(dst.X,height);
            // The delayed mark detonates on the target after the blade has returned.
            if(src.Hp>0 && src.Attacking && (src.Age==src.Move.Wind || returning) && !src.N.CleaveLift)
            {
                int pose=returning ? StormPose(src,NinjaArt.Counter(src.N.Beats),src.Age-Fight.StormDelay) : NinjaPose(src);
                if(!NinjaArt.HasEdge(pose))return point;
                var (guard,tip)=NinjaArt.Edge(pose);
                var edge=Vector2.Lerp(guard,tip,Mathf.InverseLerp(guard.x,tip.x,(dst.X-x)*dir));
                float half=src.LegacyBladeReach?58:dst.HurtHalfWidth;
                point.x=Mathf.Clamp(x+dir*edge.x,dst.X-half,dst.X+half);
                point.y=Mathf.Clamp(y+edge.y,dst.Y+36,dst.Y+Fight.BodyHeight-20);
            }
            return point;
        }

        void BladeContact(in Fighter src,in Fighter dst,int height)
        {
            var flash=src.BladeStorm?NinjaArt.StormFlash:NinjaArt.ContactFlash;
            bool returning=src.BladeStorm && src.N.StormReturned;
            bool echo=src.N.EchoOnly || returning;
            Vector2 point=BladePoint(src,dst,height,out int dir);
            var axis=StrikeAxis(src,dir);
            var p=New(point.x,point.y,dir,10,flash.Length);
            p.frames=flash;
            p.angle=src.N.CleaveLift?90:Mathf.Atan2(axis.y,axis.x*dir)*Mathf.Rad2Deg*dir;
            p.width=src.N.CleaveLift?438:src.Skill==Skill.NCleave?342:src.Skill==Skill.NEnd?291:210;
            if(!src.LegacyBladeReach && GroundStroke(src.Skill)>=0)p.width*=4f/3f;
            if(src.BladeStorm)
            {
                int beat=returning?NinjaArt.Counter(src.N.Beats):src.N.Beats;
                // The middle return blooms once, then the hand and eye
                // become legible again before the diagonal.
                float peak=src.N.Beats switch { 1=>522, 2=>635, 3=>785, 4=>694, _=>496 };
                p.width=returning?peak*1.17f:peak;
                p.angle=dir*(beat switch { 1=>-68, 2=>13, 3=>59, 4=>-41, _=>21 });
            }
            if(echo)p.tint.a=returning?.93f:.72f;
            Show(p);
        }

        void GroundBlade(Skill skill,int pose,int t,float x,float y,int side,float opacity)
        {
            // Trace the live tip through the four windup keys. The contact
            // strip takes over at t=0, including the rear half of the arc.
            if(pose>=4121 && pose<=4124 && t<0)
                BrushLayer(4460+pose-4121,(int)x,(int)y,side,opacity,BrushScale,8);
            if(pose>=3821 && pose<=3824 && t<0)
                BrushLayer(4050+pose-3821,(int)x,(int)y,side,opacity,BrushScale,8);
            // A small glint stays on the guard before the weapon fully extends.
            if(t< -2 || t>=0 || skill==Skill.NJab || opacity<=0 || !NinjaArt.HasEdge(pose))return;
            var (hilt,tip)=NinjaArt.Edge(pose);
            Vector2 glint=Vector2.Lerp(hilt,tip,.17f);
            float size=skill==Skill.NCleave?156:skill==Skill.NEnd?115:83;
            BladeLayer(1802,x+side*glint.x,y+glint.y,size,size,0,(t== -1?.89f:.43f)*opacity,9);
        }

        void DrawBlade(int seat,in Match m,in Fighter f,in Fighter dst)
        {
            if(!f.IsNinja)return;
            float x=f.X,y=f.Y+144;
            int side=f.Face;
            bool live=f.Attacking && f.Hp>0;
            bool ground=live && GroundStroke(f.Skill)>=0;
            int t=live ? f.Age-f.Move.Wind : 0;
            if(f.N.EchoTicks>0 && f.Hp>0 && m.SeverSide==0)
            {
                int dir=dst.X>f.N.EchoX?1:-1;
                float opacity=Mathf.Min(.73f,f.N.EchoTicks/25f);
                int echoPose=live && !f.BladeFinale?NinjaPose(f):0;
                if(live && f.BladeStorm)
                {
                    int age=f.Age-Fight.StormDelay,beat=f.N.Beats;
                    if(age<0){beat--;age+=previousStormLength[seat];}
                    if(!NinjaArt.HasMouth(echoPose))
                        echoPose=beat>0 ? StormPose(f,NinjaArt.Counter(beat),age) : 0;
                    if(beat>0)StormCut(f,beat,age-f.Move.Wind,f.N.EchoX,f.N.EchoY,dir,opacity,true);
                }
                BladeEcho(echoPose,f.N.EchoX,f.N.EchoY,dir,opacity);
                if(live && NinjaArt.HasMouth(echoPose))
                    MouthFlash(f,echoPose,f.N.EchoX,f.N.EchoY,dir,opacity);
                BladeLayer(1802,f.N.EchoX,f.N.EchoY+118,438,416,0,opacity*.44f,-2);
                if(ground)GroundBlade(f.Skill,echoPose,t,f.N.EchoX,f.N.EchoY,dir,opacity);
            }
            if(!live)return;
            if(f.BladeFinale)
            {
                if(t<0)SheathLight(x+side*97,y-78,side,(float)f.Age/f.Move.Wind);
                if(m.SeverSide==(seat==0?1:-1)) SeverScene(seat,side,m.SeverAge);
                else if(m.LegacySever && f.Confirm && t==0)
                {
                    int elapsed=94-m.Stop;
                    body[seat].sprite=NinjaArt.Get(1707+Mathf.Clamp(elapsed*19/94,0,18));
                    DrawSever(elapsed);
                }
                return;
            }
            if(f.N.IsCharging || f.Skill==Skill.NRise && t<0)
            {
                SheathLight(x+side*96,y-68,side,f.ChargeTicks/30f);
                return;
            }
            if(f.N.MarkLife>0 || f.Skill==Skill.NCross)
            {
                int dir=f.N.OtherX<dst.X?1:-1;
                BladeEcho(f.N.MarkLife>0?1106:NinjaPose(f),f.N.OtherX,f.Y,dir,.64f);
            }
            if(!f.LegacySheath)
            {
                int pose=ReturnPose(f);
                if(NinjaArt.HasMouth(pose))MouthFlash(f,pose,f.X,f.Y,side,1);
            }
            else if(f.N.Sheathing)
            {
                int peak=!f.LegacyFacing && f.Skill<Skill.NPerfect ? 6 : 8;
                int delta=Math.Abs(f.BladeBeat-peak);
                if(delta<=4)SheathLight(x+side*96,y-72,side,1-delta*.21f);
            }
            if(f.LegacySheath && !f.LegacyFacing && f.Skill>=Skill.NPerfect && f.Skill<=Skill.NPerfect3 && f.Age<=1)
                SheathLight(x+side*96,y-72,side,1);
            if(f.Skill>=Skill.NDim && f.Skill<=Skill.NPerfect3 && t is -2 or -1)
            {
                // The cut forms at the captured point, even when the victim dodges away.
                float a=t== -2 ? .58f : .94f;
                BladeLayer(1800,f.N.PinX,f.N.PinY+Fight.BodyHeight/2,330*a,122,41*side,a);
                BladeLayer(1802,f.N.PinX,f.N.PinY+Fight.BodyHeight/2,126*a,126*a,0,a);
            }
            if(f.Skill==Skill.NRain && t<0)
            {
                int age=Mathf.Clamp(t+2,0,1);
                BladeLayer(3400+age,f.N.PinX,f.N.PinY,224,928,0,1,8);
            }
            if(f.Skill==Skill.NSpin && t>=-6 && t<0)
            {
                int order=t< -2 ? -3 : 8;
                BrushLayer(3500+t,f.X,f.Y,side,1,4f/3f,order);
                if(f.N.EchoTicks>0)
                    BrushLayer(3500+t,f.N.EchoX,f.N.EchoY,dst.X>f.N.EchoX?1:-1,.36f,4f/3f,order);
            }
            if(t is -2 or -1 && f.Skill is Skill.NAir or Skill.NAirTwo)
            {
                int id=(f.Skill==Skill.NAir?3454:3474)+t;
                BrushLayer(id,f.X,f.Y,side,1,4f/3f,8);
                if(f.N.EchoTicks>0)
                    BrushLayer(id,f.N.EchoX,f.N.EchoY,dst.X>f.N.EchoX?1:-1,.36f,4f/3f,7);
            }
            if(f.BladeStorm)
            {
                StormCut(f,f.N.Beats,t,f.X,f.Y,side,1);
                return;
            }
            if(ground)GroundBlade(f.Skill,NinjaPose(f),t,x,f.Y,side,1);
        }

        void MouthFlash(in Fighter f,int pose,int footX,int footY,int dir,float opacity)
        {
            // No fake flash for an ordinary return. The short glint crests
            // once at closure, before any hitstop on the distant target.
            float light=f.DimensionCut ? f.Age switch {0=>1,1=>.68f,2=>.12f,_=>0} :
                f.N.Sheathing ? f.SheathBeat switch {4=>.16f,5=>.39f,_=>0} : 0;
            if(light<=0)return;
            Vector2 lip=NinjaArt.Mouth(pose);
            float x=footX+dir*lip.x, y=footY+lip.y;
            float a=light*opacity, size=78+128*light;
            BladeLayer(1802,x,y,size,size,0,a,11);
            BladeLayer(1800,x,y,110+290*light,137,dir*12,a,12);
            if(light>.5f)BladeLayer(1800,x,y,197*light,101,dir*102,a,12);
        }

        void SheathLight(float x,float y,int side,float power)
        {
            float size=110+145*power;
            BladeLayer(1802,x,y,size,size,0,.55f+power*.4f);
            BladeLayer(1803,x,y,size*.61f,size*.61f,0,power);
            if(power>=.4f)BladeLayer(1803,x,y,size,size,0,power*.76f);
            if(power>.86f)BladeLayer(1800,x,y,490,178,side*12,power);
        }

        // The clock belongs to Fight. Rendering at 30 or 144 Hz never advances it.
        const int CloseStart=Fight.SeverLatch-48;
        // Use the locked hit's first half-second. Neither the windup nor
        // the instant of shattering depends on the title's animation.
        public const int BladeTitleFrames=33;
        const int FirstFault=BladeTitleFrames-7;

        // Each pre-cut is also an actual fault in the scene at the instant of impact.
        static Vector4 Fault(float angle,float offset)
        {
            float a=angle*Mathf.Deg2Rad;
            return new Vector4(-Mathf.Sin(a),Mathf.Cos(a),offset,angle);
        }
        static readonly Vector4[] faults={
            Fault( 22,-.09f),Fault(-41,.075f),Fault( 58,-.19f),Fault( -8,.19f),
            Fault(-64,-.22f),Fault( 12,.044f),Fault(-25,-.13f),Fault(76,.11f),
            Fault( 42,.2f),Fault(-74,.275f),Fault( -5,-.212f),Fault(36,-.032f)
        };
        void SeverScene(int seat,int side,int tick)
        {
            float x=cam.transform.position.x,y=cam.transform.position.y-(900-Floor);
            float w=cam.orthographicSize*32/9;
            if(tick>=Fight.SeverShatter)
            {
                // Stay upright through the break, then lower the sheathed sword.
                int after=tick-Fight.SeverShatter;
                body[seat].sprite=NinjaArt.Get(after<8?1720:1721+(after-8)/3);
                float t=(tick-Fight.SeverShatter)/(float)(Fight.SeverDuration-Fight.SeverShatter);
                for(int i=0;i<40;i++)
                {
                    float spin=i*137.51f;
                    float a=spin*Mathf.Deg2Rad;
                    float r=.035f+(i*23%37)*.009f+t*(.19f+.013f*(i%19));
                    float size=(.009f+.006f*(i%7))*w;
                    BladeLayer(9031+i%3,x+w*r*Mathf.Cos(a),y+w*(.63f*r*Mathf.Sin(a)-t*t*.26f),
                        size,size*.56f,spin+((i&1)==0?1:-1)*t*238,1-t*t,18);
                }
                BladeLayer(1802,x,y,w*1.6f,w*.79f,0,.33f-2.25f*t,19);
                return;
            }

            // The original vanish beat leaves only the cuts on stage. Never
            // pre-play the old closed-grip animation before the blade goes in.
            float visible=Mathf.Clamp01(1-tick/4f);
            body[seat].sprite=NinjaArt.Get(1706);
            body[seat].color=new Color(.58f,.83f,1,visible);
            var shade=shadow[seat].color;
            shade.a*=visible;
            shadow[seat].color=shade;
            if(tick<CloseStart)
            {
                bg.color=new Color(.08f,.18f,.32f);
                if(tick<BladeTitleFrames)
                    BladeLayer(9030,x,y,w*1.01f,w*.5682f,0,
                        1-Mathf.SmoothStep(0,1,(tick-FirstFault)/7f),15,side<0);
                BladeLayer(1802,x,y,w*1.45f,w*.8f,0,.66f-tick*.11f,18);
                // The katana glint becomes the first fault as the title leaves.
                for(int i=0;i<faults.Length;i++)
                {
                    int age=tick-FirstFault-2*i;
                    if(age<0)break;
                    Vector4 v=faults[i];
                    float px=x+w*v.x*v.z,py=y+w*v.y*v.z;
                    if(age<6)
                    {
                        float slide=(age/5f-.5f)*w*side;
                        BladeLayer(1800,px+slide*v.y,py-slide*v.x,w*.84f,w*.13f,v.w,1,17);
                    }
                    BladeLayer(1800,px,py,w*1.5f,w*.032f,v.w,age<7?.96f:.47f,16);
                }
                return;
            }

            // Both hands, blade and scabbard were baked together at 5 px/unit.
            // The lens follows the grip down. Reframe at the wall, mirror at 2P.
            int frame=Mathf.Min(24,(tick-CloseStart)/2);
            float follow=Mathf.SmoothStep(0,1,(tick-CloseStart)/48f);
            float s=w/Mathf.Lerp(222,136,follow);
            float foot=y-s*Mathf.Lerp(53,40,follow);
            var rect=NinjaArt.Get(9000+frame).rect;
            BladeLayer(9030,x,y,w*1.01f,w*.5682f,0,1,30,side<0);
            BladeLayer(9000+frame,x,foot,s*rect.width/5,s*rect.height/5,0,1,31,side<0);
            float joint=x+side*21*s, lip=foot+26.7f*s;
            int click=tick-Fight.SeverLatch;
            float flash=click<0 ? .14f+.17f*follow : 1-click*.12f;
            BladeLayer(1802,joint,lip,32*s,29*s,0,flash,32);
            BladeLayer(1800,joint,lip,(click<0?30:124)*s,10*s,0,flash,33);
            if(click>=0)
            {
                BladeLayer(1800,joint,lip,46*s,8*s,90,flash,33);
                BladeLayer(1803,joint,lip,(10+click*3)*s,(10+click*3)*s,0,flash*.57f,33);
            }
        }

        void DrawSever(int tick)
        {
            float x=cam.transform.position.x,y=cam.transform.position.y-(900-Floor);
            float w=cam.orthographicSize*32/9;
            bg.color=Color.Lerp(new Color(.045f,.095f,.21f),Color.white,Mathf.Clamp01((tick-74)/20f));
            if(tick<5)BladeLayer(1802,x,y,w*2,w,0,1-tick/5f,18);
            for(int i=0;i<25;i++)
            {
                int age=tick-i*2;
                if(age<0)break;
                float angle=(i*71+22)%172-86;
                float px=x+w*((i*23%31)-15)/47f,py=y+w*((i*13%19)-9)/47f;
                float fade=Mathf.Clamp01((86-tick)/14f);
                if(age<6)
                {
                    float sweep=(age/5f-.5f)*w;
                    BladeLayer(1800,px+sweep*Mathf.Cos(angle*Mathf.Deg2Rad),
                        py+sweep*Mathf.Sin(angle*Mathf.Deg2Rad),w*.84f,540,angle,1,17);
                }
                BladeLayer(1800,px,py,w*1.9f,tick>=74?360:90,angle,fade*(age<7?1:.68f),16);
                if(tick>=72)
                {
                    float s=(tick-72)/22f;
                    BladeLayer(1800,px+(i%5-2)*s*246,py-s*s*570,114,205,angle+210*s,1-s,18);
                }
            }
            if(tick>=72)BladeLayer(1802,x,y,w*2.4f,w*1.6f,0,Mathf.Clamp01((83-tick)/11f),19);
        }
    }
}
