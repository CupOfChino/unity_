using System;
using System.Collections.Generic;
using UnityEngine;
using Duel.Core;

namespace Duel.View
{
    public sealed partial class Stage
    {
        [Serializable] class Rig { public Pose[] poses; }
        [Serializable] class Pose { public string key; public int x, y, gripX, gripY, eyeX, eyeY; }
        public const int Floor = 642;
        const int MaxFloor = 754, TopMargin = 213;
        const float BodyScale = 0.66f;
        readonly Camera cam;
        readonly Transform parent;
        readonly Dictionary<string,Sprite>[] poses = { new Dictionary<string,Sprite>(), new Dictionary<string,Sprite>() };
        readonly Dictionary<string,Sprite[]> clips = new Dictionary<string,Sprite[]>();
        readonly Dictionary<string,AudioClip> sounds = new Dictionary<string,AudioClip>();
        readonly AudioSource audio;
        public readonly VoiceDirector Voice;
        readonly SpriteRenderer bg;
        float contrast;
        readonly SpriteRenderer[] body = new SpriteRenderer[2], shadow = new SpriteRenderer[2];
        int slot, launch;
        float shake, zoom, viewX, viewWidth;
        internal bool PlayerFocus { get; set; }
        public float Projection => 450f/cam.orthographicSize;
        public float ScreenX(float worldX) => 800+(worldX-cam.transform.position.x)*Projection;
        public float GroundY => 450+(cam.transform.position.y-(900-Floor))*Projection;
        public string Notice { get; private set; }
        public int NoticeTime { get; private set; }

        public Stage(Camera camera, Transform root)
        {
            cam = camera;
            parent = root;
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            Voice=new VoiceDirector(root,audio);
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.rotation = Quaternion.identity;
            // Fully layered blood rain has both scenery and two ranks of moving blades.
            bg = Renderer("Hall", -128);
            var rig = JsonUtility.FromJson<Rig>(Resources.Load<TextAsset>("Duel/rig").text);
            foreach (Pose p in rig.poses)
            {
                var art=Load(p.key,p.x,p.y);
                poses[p.key[0]=='A'?0:1].Add(p.key.Substring(2),art);
                if(p.gripX!=0 || p.gripY!=0)
                    grips[art]=new Vector2(p.gripX-p.x,p.y-p.gripY)*BodyScale;
                if(p.eyeX!=0 || p.eyeY!=0)
                    eyes[art]=new Vector2(p.eyeX-p.x,p.y-p.eyeY)*BodyScale;
            }

            var shade = new Texture2D(128,32,TextureFormat.RGBA32,false) {wrapMode = TextureWrapMode.Clamp};
            for (int y=0;y<32;y++)
            for (int x=0;x<128;x++)
            {
                float d = new Vector2((x-63.5f)/64,(y-15.5f)/16).sqrMagnitude;
                shade.SetPixel(x,y,new Color(0,0,0,.9f*Mathf.Pow(Mathf.Clamp01(1-d),2)));
            }
            shade.Apply();
            var contact = Sprite.Create(shade,new Rect(0,0,128,32),new Vector2(.5f,.5f),1);
            for(int i=0;i<2;i++)
            {
                body[i]=Renderer("Fighter "+(i+1),1);
                shadow[i]=Renderer("Shadow "+(i+1),-3);
                shadow[i].sprite=contact;
                shadow[i].transform.localScale=new Vector3(2.55f,1.48f,1);
            }
            SetupGalleries();
            SetupEffects();
            SetupMotion();
            SetupCostumes();
            SetupEgo();
            SetupSteel();
            try { heart=new HeartLight(this); }
            catch(Exception e) { Debug.LogWarning("[Duel] Cannot open heart light: "+e.Message); }
            SetupEchoes();
            SetupMarks();
            SetupLinkCues();
            sounds.Add("tremor",Resources.Load<AudioClip>("Duel/tremor_burst"));
            foreach (var key in new[]{"lift","cut","thrust","kick","rush","counter","heavy","impact","launch"})
                sounds.Add(key,Resources.Load<AudioClip>("Duel/Sound/"+key));
        }

        SpriteRenderer Renderer(string name,int order)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent,false);
            r.sortingOrder=order;
            return r;
        }
        static Sprite Load(string key, int x=-1, int y=-1)
        {
            var tex = Resources.Load<Texture2D>("Duel/"+key);
            if (tex == null) throw new InvalidOperationException("Missing sprite "+key);
            var pivot = x < 0 ? new Vector2(.5f,.5f) : new Vector2(x/(float)tex.width,1-y/(float)tex.height);
            return Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),pivot,1,0,SpriteMeshType.FullRect);
        }
        void Clip(string id,int count)
        {
            var frames=new Sprite[count];
            for(int n=0;n<count;n++) frames[n]=Load("Fx/"+id+"-"+n);
            clips.Add(id,frames);
        }
        public void Reset(bool replay=false)
        {
            rift?.Clear();
            heart?.Reset(replay);
            NoticeTime=launch=0; zoom=shake=viewWidth=viewLift=contrast=0;
            last1=last2=default;
            snapshots[0]=snapshots[1]=default;
            foreach(var p in particles) { p.duration=0; p.renderer.enabled=false; }
            doubles[0].Reset(); doubles[1].Reset();
            flashTicks[0]=flashTicks[1]=0;
            ClearMarks();
            ClearSteel();
            ResetImpact();
            ClearEgo();
            audio.Stop(); Voice.Reset(); ResetRienAudio();
            foreach(var view in rienViews)view.Reset();
            foreach(var layer in bladeLayers)layer.enabled=false;
        }

        public void Tick(Match m, Feedback e)
        {
            // Compare snapshots before Movement updates last1 and last2.
            bool blocked=e.Kind==Contact.Block || e.Kind==Contact.Parry;
            bool hit=e.Kind==Contact.Hit || e.Kind==Contact.Break;
            var prior=blocked ? (e.Source>0?last1:last2) : (e.Source>0?last2:last1);
            var striker=e.Source>0?m.P1:m.P2;
            bool stoppedByGuard=blocked && !striker.DefendedLink && !(striker.IsRien && striker.IsSuper);
            bool denied=prior.IsSuper && !prior.Spent && (stoppedByGuard || (hit && !e.Armored));
            if(m.SeverAge==0 && prior.IsSuper && !prior.Spent && !(m.SeverSide>0?m.P2:m.P1).IsSuper)
                denied=true;
            if(denied) Voice.Interrupt();
            Voice.Tick(m,e);
            TickRienAudio(m,e);
            BladeAudio(m.P1,last1,e.Swing1,m,1);
            BladeAudio(m.P2,last2,e.Swing2,m,-1);
            TickHitFlash(m,e,hit);
            // Keep the triggering hit, then freeze the arena for the mask cut.
            if(m.Unmask>0 && m.Unmask<Rien.UnmaskFrames)return;
            if(e.Bursts>0) Voice.Sound(sounds["tremor"],.65f*(1f+.125f*Math.Min(4,e.Bursts-1)));
            if(m.Intro>0)
            {
                ResetImpact();
                var actor=m.IntroSide>0?m.P1:m.P2;
                if(!actor.IsRien && m.Intro==actor.Kit.Ultimate.Intro) Voice.Sound(sounds["counter"],.43f);
                return;
            }
            if (NoticeTime>0) NoticeTime--;
            if (launch>0 && --launch==0) Voice.Sound(sounds["launch"],.55f);
            AdvanceEffects(m);
            FinishReload(last1,m.P1,snapshots[0]);
            FinishReload(last2,m.P2,snapshots[1]);
            AdvanceImpact();
            UpdateMarks(m,e);
            TrackEgo(0,m.P1,m.P2,last1);
            TrackEgo(1,m.P2,m.P1,last2);
            contrast*=.86f;
            if(m.P1.IsRien) AdvanceRien(rienViews[0],m.P1,last1,m.P2);
            else if(!m.P1.IsNinja) { Winding(m.P1,1); Fuse(m.P1,m.P2,last1); }
            if(m.P2.IsRien) AdvanceRien(rienViews[1],m.P2,last2,m.P1);
            else if(!m.P2.IsNinja) { Winding(m.P2,2); Fuse(m.P2,m.P1,last2); }
            TickSteel(m,e);
            if(e.Kind==Contact.Clash || e.WonClash)
                ClashBlades(m,e.WonClash?(m.P1.X+m.P2.X)/2:e.X,e.Y>0?e.Y:176+(m.P1.Y+m.P2.Y)/2);
            bool touching=Math.Abs(m.P1.X-m.P2.X)<=Fight.Gap+2 && Math.Abs(m.P1.Y-m.P2.Y)<Height;
            bool bind=m.Stop>0 && m.P1.Mode==Motion.Recoil && m.P2.Mode==Motion.Recoil;
            BreakableEcho(0,m.P1,last1,(e.PerfectDodges&1)!=0,e.Kind==Contact.Escape && e.Source>0);
            BreakableEcho(1,m.P2,last2,(e.PerfectDodges&2)!=0,e.Kind==Contact.Escape && e.Source<0);
            Movement(0,m.P1,ref last1,m.Frame,bind,touching);
            Movement(1,m.P2,ref last2,m.Frame,bind,touching);
            LinkCue(0,m.P1,m.P2,e.Link1);
            LinkCue(1,m.P2,m.P1,e.Link2);
            if(e.Cancels!=0)
            {
                Notice=e.Cancels==1?"闪避取消":e.Cancels==2?"对手  ·  闪避取消":"双方  ·  闪避取消";
                NoticeTime=30;
                Voice.Sound(sounds["rush"],.32f);
            }
            if(e.Pass!=0)
            {
                Notice=e.Pass==2?"交 错":e.Pass>0?"闪身  ·  绕背":"对手  ·  绕背";
                var passed=e.Pass>0?m.P1:m.P2;
                if(e.Pass!=2 && passed.Role==Role.Val && passed.RabbitTime>0 && !passed.Perfect)
                    Notice=(e.Pass>0?"":"对手  ·  ")+"闪避成功  ·  解兔可用";
                NoticeTime=25;
                Voice.Sound(sounds["rush"],.34f);
            }
            if(e.PerfectDodges!=0)
            {
                bool first=(e.PerfectDodges&1)!=0;
                var dodger=first?m.P1:m.P2;
                Notice=(first?"":"对手  ·  ")+(dodger.CancelledAttack?"完美取消  ·  碎影":"完美闪避  ·  碎影");
                NoticeTime=36;
                contrast=.86f; shake=8; zoom=.068f;
                Voice.Sound(sounds["counter"],.46f);
                Voice.Sound(sounds["cut"],.29f);
            }
            shake*=.77f; zoom*=.86f;
            if(e.Kind!=Contact.Clash && e.Kind!=Contact.Parry)
            {
                if (e.Swing1 && m.P1.IsNinja) BladeCut(m.P1,m.P2,m.Stop);
                if (e.Swing2 && m.P2.IsNinja) BladeCut(m.P2,m.P1,m.Stop);
                if (e.Swing1 && !m.P1.IsRien && !m.P1.IsNinja) Swing(e.Move1,m.P1,m.P2,e,1);
                if (e.Swing2 && !m.P2.IsRien && !m.P2.IsNinja) Swing(e.Move2,m.P2,m.P1,e,2);
            }
            StepDust(0,m.P1); StepDust(1,m.P2);
            if(e.Kind==Contact.None) return;
            if(e.Kind==Contact.Escape)
            {
                var actor=e.Source>0?m.P1:m.P2;
                int center=actor.Y+145;
                Color escapeTint=TraceTint(e.Source>0?0:1,actor);
                Notice=e.Source>0?"解控  ·  震退":"对手  ·  解控";
                NoticeTime=42;
                contrast=.85f; shake=17; zoom=.072f;
                Spawn("flare",e.X,center,1,260,-1,0,.6f,8,tint:escapeTint);
                for(int dir=-1;dir<=1;dir+=2)
                {
                    Spawn("ink",e.X+dir*148,center,dir,480,-2,dir*13,.69f,15);
                    Spawn("spark",e.X,center,dir,540,6,dir*33,.72f,14,tint:escapeTint);
                    Spawn("streak",e.X+dir*210,center,dir,935,7,dir*5,.63f,11,tint:escapeTint);
                    if(!actor.Airborne)Spawn("dust",e.X+dir*370,actor.Y+38,dir,680,-1,0,.95f,23,6,tint:escapeTint);
                }
                Voice.Sound(sounds["heavy"],.52f);
                Voice.Sound(sounds["counter"],.36f);
                return;
            }
            bool steel=e.Kind==Contact.Clash || e.Kind==Contact.Parry;
            bool hard=m.Stop>=8;
            Fighter source=e.Source>0?m.P1:m.P2;
            var victim=e.Source>0?m.P2:m.P1;
            int height=e.Y>0?e.Y:steel?176+(source.Y+victim.Y)/2:victim.Y+(m.Stop==14?183:151);
            if(hit) StrikeImpact(source,victim,m.Stop,height,e);
            else
            {
                contrast=hard?.53f:steel?.42f:.25f;
                shake=hard?14:steel?11:5;
                zoom=hard?.055f:steel?.035f:.016f;
            }
            int sourceSeat=e.Source>0?0:1;
            Color accent=blocked ? TraceTint(1-sourceSeat,victim) : TraceTint(sourceSeat,source);
            bool bladeHit=hit && source.IsNinja && (source.BladeStorm || GroundStroke(source.Skill)>=0);
            if(blocked) GuardSparks(source,victim,e,height,accent);
            else if(e.Kind!=Contact.Clash && !bladeHit)
            {
                Spawn("spark",e.X,height,e.Direction,300,9,tint:accent);
                if(hard)Spawn("flare",e.X,height,1,210,8,tint:accent);
            }
            if(e.Armored)
            {
                Spawn("flare",e.X,height,1,270,8,tint:accent);
                Spawn("spark",e.X,height,-e.Direction,400,7,20,.85f,11,tint:accent);
            }
            if(e.HotBurst && e.Bursts>0)
            {
                Spawn("heat",victim.X,height,e.Direction,790,-1,0,.95f,19);
                Spawn("flare",victim.X,height,e.Direction,360,8,0,.82f,10);
                Spawn("spark",victim.X,height,e.Direction,610,7,48,.99f,17);
            }
            if(source.IsSuper && source.FullRoute && source.Confirm)
            {
                zoom=.36f; contrast=.75f;
                if(!source.ScytheEnd)Spawn("streak",e.X,height,e.Direction,1750,9,3,.85f,14,tint:accent);
            }
            if(victim.Staggered && !bladeHit)
            {
                Spawn("spark",e.X,height,e.Direction,705,7,12,.92f,19,tint:accent);
                Spawn("flare",e.X,height,1,535,8,0,.88f,12,tint:accent);
            }
            if(e.StaggerHit || (source.Confirm && source.Move.Ender && source.Style.Rank>=4))
            {
                zoom+=.024f;
                if(!bladeHit)
                {
                    Spawn("spark",e.X,height,-e.Direction,900,8,55,.83f,23,tint:accent);
                    if(!source.ScytheEnd)Spawn("streak",e.X,height,e.Direction,1300,9,-15,.88f,12,tint:accent);
                }
            }
            if(e.Kind==Contact.Parry)
            {
                Spawn("streak",e.X,height,1,920,7,-12,.68f,12,tint:accent);
                Spawn("streak",e.X,height,-1,605,8,58,.63f,10,tint:accent);
                Spawn("spark",e.X,height,-1,840,9,80,.92f,21,tint:accent);
                if(victim.Role==Role.Val)
                    Native(val.Tracks(885121)[3],e.X,height-152,victim.Face,.73f,0,.9f);
            }
            if (steel) Voice.Sound(sounds["heavy"],.54f);
            else if(m.Stop!=14 && (!source.IsRien || e.Kind==Contact.Block)) Voice.Sound(sounds["impact"],e.Kind==Contact.Block?.16f:.31f);
            switch(e.Kind)
            {
                case Contact.Clash: Notice = e.Source==0 ? "拼   刀" : e.Source>0 ? "拼刀  ·  我方占优" : "拼刀  ·  对手占优"; break;
                case Contact.Parry:
                    Notice=e.Source>0?"对手  ·  完美格挡":e.GuardDelta>0?"完美格挡  ·  体力 +"+e.GuardDelta:"完美格挡";
                    break;
                case Contact.Break: Notice="破   防"; break;
                case Contact.Block:
                    Notice=e.Source>0?"对手  ·  格挡":e.GuardDelta<0?"格挡  ·  体力 "+e.GuardDelta:"格挡  ·  体力耗尽";
                    break;
                default: Notice=e.WonClash?(e.Source>0?"拼刀  ·  我方破招":"拼刀  ·  对手破招"):
                    e.Armored && victim.OpeningArmor>0?MoveBook.Title(victim.Manual)+"  ·  霸体承击":
                    e.Armored?(e.Source>0?"对手  ·  韧性承击":"我方  ·  韧性承击"):
                    e.StaggerHit?"混乱追击  ·  伤害 +25%":
                    source.FullRoute?MoveBook.Title(source.Manual)+"  ·  完整终结":null; break;
            }
            if(denied)
                Notice=(blocked?"挡下":"打断")+MoveBook.Title(prior.Manual)+"  ·  能量已耗尽";
            NoticeTime=denied?42:Notice==null?0:29;
        }

        void StepDust(int seat,in Fighter f)
        {
            if(!f.Airborne && f.Age==1 && (f.Mode==Motion.Dash && f.Stride>0 || f.Mode==Motion.Evade || f.Attacking && f.Move.Travel>120))
                Spawn("dust",f.X,f.Y+50,f.Face,280,-1,tint:TraceTint(seat,f));
        }

        public static bool Crossing(in Match m) =>
            !m.LegacyPushbox && m.Intro==0 && m.Unmask==0 && m.SeverSide==0 && !m.Knockout &&
            Math.Abs(m.P1.X-m.P2.X)<228 && Math.Abs(m.P1.Y-m.P2.Y)<Fight.BodyHeight;

        public void Draw(Match m, float time)
        {
            rift?.Clear();
            SetArena(m.Arena);
            var ambient=m.Arena==2?new Color(.60f,.66f,.72f):
                m.Arena==3?new Color(.68f,.67f,.68f):Color.white;
            bg.color=Color.Lerp(ambient,new Color(.24f,.22f,.29f),contrast);
            float ratio=Screen.width/(float)Screen.height/(16f/9);
            cam.rect=ratio>1?new Rect((1-1/ratio)*.5f,0,1/ratio,1):new Rect(0,(1-ratio)*.5f,1,ratio);
            float cx=(m.P1.X+m.P2.X)*.5f;
            int distance=Math.Abs(m.P1.X-m.P2.X);
            // Keep the hall floor fixed for ordinary hit arcs. A full jump from a
            // balcony needs additional headroom above the ordinary camera envelope.
            float high=Mathf.Max(m.P1.Y,m.P2.Y);
            float headroom=(high+Height+8)*1600/(MaxFloor-TopMargin);
            float spread=Mathf.Max(0,distance-480);
            float width=PlayerFocus ? 2520+spread*.42f : 3240+spread*.2f;
            width=Mathf.Min(Fight.Width,Mathf.Max(width,Mathf.Max(distance+500,headroom)));
            float dt=Application.isPlaying && Time.captureFramerate==0 ? Time.unscaledDeltaTime : 1f/Fight.Rate;
            bool firstView=viewWidth==0;
            float blend=firstView ? 1 : 1-Mathf.Exp(-dt*11);
            viewWidth=Mathf.Lerp(viewWidth,width,blend);
            viewLift=Mathf.Lerp(viewLift,Mathf.Clamp((high-140)*.145f,0,MaxFloor-Floor),blend);
            var finisher=m.P1.IsSuper?m.P1:m.P2;
            float punch=finisher.IsSuper && finisher.FullRoute && !finisher.Spent
                ? Mathf.SmoothStep(0,.39f,finisher.Age/(float)finisher.Move.Wind) : 0;
            if(finisher.Skill==Skill.FuneralRain && finisher.Attacking)
                punch=Mathf.SmoothStep(0,.26f,finisher.Age/36f);
            if(finisher.Skill==Skill.FuneralEnd && finisher.Attacking && !finisher.Spent)
                punch=Mathf.Lerp(.26f,.39f,finisher.Age/(float)finisher.Move.Wind);
            float minimum=Mathf.Min(Fight.Width,Mathf.Max(distance+404,headroom));
            float actual=Mathf.Clamp(viewWidth/(1+zoom+punch),minimum,Fight.Width);
            // Bias by signed separation, never facing. Crossing the opponent
            // therefore passes through zero without switching camera shoulders.
            bool follow=PlayerFocus && m.Intro==0 && m.Unmask==0 && punch==0 &&
                !m.P1.BladeFinale && !m.P2.BladeFinale;
            float bias=follow ? Mathf.SmoothStep(.12f,0,Mathf.InverseLerp(1000,2400,distance)) : 0;
            if(m.P2.Chasing || m.P2.Lunging || m.P2.Dodging) bias*=.5f;
            float goal=cx+(m.P1.X-m.P2.X)*bias;
            // Constrain the goal before damping, so a wall cannot store up
            // camera motion. Only visibility can override the pan speed limit.
            float margin=(actual-distance)*.5f-202;
            float left=Mathf.Max(actual*.5f,cx-margin);
            float right=Mathf.Min(Fight.Width-actual*.5f,cx+margin);
            goal=Mathf.Clamp(goal,left,right);
            viewX=firstView ? goal : Mathf.MoveTowards(viewX,Mathf.Lerp(viewX,goal,blend),dt*2300);
            viewX=Mathf.Clamp(viewX,left,right);
            cam.orthographicSize=actual*9f/32;
            // Impacts from either side move the image, never the tracking state.
            var offset=ImpactOffset()*(follow?1.16f:1f);
            float imageX=viewX+offset.x+shake*Mathf.Sin(m.Frame*7.3f);
            float imageY=Floor+viewLift+(offset.y+shake*.6f*Mathf.Cos(m.Frame*5.4f))*Projection;
            imageX=Mathf.Clamp(imageX,cx-margin-22,cx+margin+22);
            imageY=Mathf.Max(imageY,Mathf.Min(MaxFloor,TopMargin+(high+Height)*Projection));
            cam.transform.position=new Vector3(imageX,900-Floor+(imageY-450)/Projection,-10);
            bool bind=m.Stop>0 && m.P1.Mode==Motion.Recoil && m.P2.Mode==Motion.Recoil;
            bool touching=distance<=Fight.Gap+2 && Math.Abs(m.P1.Y-m.P2.Y)<Height;
            RienArt.BeginDraw();
            DrawGalleries(m);
            DrawActor(0,m.P1,time,bind,touching,m.Arena);
            DrawActor(1,m.P2,time+1.7f,bind,touching,m.Arena);
            bladeUsed=0;
            DrawBlade(0,m,m.P1,m.P2);
            DrawBlade(1,m,m.P2,m.P1);
            DrawNinjaClash();
            for(int j=bladeUsed;j<bladeLayers.Count;j++)bladeLayers[j].enabled=false;
            DrawEgo(0,m,m.P1,m.P2);
            DrawEgo(1,m,m.P2,m.P1);
            if(m.Intro>0) Focus(m);
            DrawRien(0,m,m.P1,m.P2);
            DrawRien(1,m,m.P2,m.P1);
            if(m.SeverSide!=0)
            {
                int victim=m.SeverSide>0?1:0;
                if(m.SeverAge<Fight.SeverShatter) body[victim].color=Color.white;
                else
                {
                    rift??=new RiftLayers(parent);
                    rift.Shatter(this,victim,m.SeverAge-Fight.SeverShatter);
                }
            }
            if(m.Unmask>0) DrawUnmask(m);
            if(Crossing(m))
            {
                // Use fixed seat order on ties, never horizontal order. Otherwise
                // the closer sprite visibly pops in front as the fighters swap.
                int front=body[0].sortingOrder>=body[1].sortingOrder?0:1;
                body[front].sortingOrder=Mathf.Max(body[front].sortingOrder,body[1-front].sortingOrder+1);
                rift??=new RiftLayers(parent);
                float strength=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(90,228,distance));
                rift.Overlap(body[front],body[1-front],strength,1/Projection);
            }
            // After the cut-in has assigned final body opacity and depth.
            if(heart!=null)
            {
                try { heart.Draw(m,time,body); }
                catch(Exception e)
                {
                    heart.Dispose(); heart=null;
                    Debug.LogWarning("[Duel] Stopped heart light: "+e.Message);
                }
            }
        }
        void DrawActor(int i,Fighter f,float t,bool bind,bool touching,byte arena)
        {
            var r=body[i];
            var pose=Appearance(i,f,bind,touching);
            r.sprite=pose.sprite;
            r.flipX=pose.flip;
            r.sortingOrder=f.Attacking?3:f.Stunned?0:1;
            float breath=f.Mode==Motion.Idle && !f.Airborne ? Mathf.Sin(t*3)*.007f:0;
            float lift=f.Y;
            r.transform.SetPositionAndRotation(new Vector3(f.X,900-Floor+lift,0),
                Quaternion.Euler(0,0,Lean(f)));
            r.transform.localScale=new Vector3(1-breath*.4f,1+breath,1)*BodyScale;
            r.color=f.Mode==Motion.Escape && escaping[i] ? new Color(1,1,1,EscapeOpacity(f.Age)) :
                f.Mode==Motion.Evade && f.Invincible?new Color(.8f,.85f,1,.52f):Color.white;
            DrawHitFlash(i,r);
            // Blink the authored sprite itself. Preserve its colours and never cover it in white.
            if(f.Protection>0 && f.Hp>0)
            {
                float phase=(f.Protection-1)%9/8f;
                float opacity=.55f+.45f*(1-Mathf.Cos(phase*Mathf.PI*2))*.5f;
                r.color=new Color(1,1,1,opacity);
            }
            float surface=ShadowHeight(f,arena);
            shadow[i].transform.position=new Vector3(f.X,900-Floor+surface-2,0);
            float size=1-Mathf.Min(.46f,(lift-surface)*.0013f);
            shadow[i].transform.localScale=new Vector3(2.55f*size,1.48f*size,1);
            shadow[i].color=new Color(1,1,1,size);
        }
    }
}
