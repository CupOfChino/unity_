using System;
using System.Collections.Generic;
using UnityEngine;
using Duel.Core;

namespace Duel.View
{
    public sealed class Stage
    {
        [Serializable] class Rig { public Pose[] poses; }
        [Serializable] class Pose { public string key; public int x, y; }
        sealed class Particle
        {
            public SpriteRenderer renderer;
            public Sprite[] frames;
            public int tick, duration;
        }

        public const int Floor = 668;
        const float BodyScale = 0.735f;
        readonly Camera cam;
        readonly Transform parent;
        readonly Dictionary<string,Sprite>[] poses = { new Dictionary<string,Sprite>(), new Dictionary<string,Sprite>() };
        readonly Dictionary<string,Sprite[]> clips = new Dictionary<string,Sprite[]>();
        readonly Dictionary<string,AudioClip> sounds = new Dictionary<string,AudioClip>();
        readonly AudioSource audio;
        readonly Particle[] particles = new Particle[24];
        readonly SpriteRenderer[] body = new SpriteRenderer[2], shadow = new SpriteRenderer[2];
        int slot, launch;
        float shake, zoom, viewX, viewWidth;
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
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.rotation = Quaternion.identity;
            var bg = Renderer("Hall", -10);
            bg.sprite = Load("Hall");
            // Place the hall once in world space. Panning reveals more of the same continuous floor.
            float roomScale=(Fight.Width+144f)/bg.sprite.rect.width;
            bg.transform.position = new Vector3(Fight.Width/2f,900-Floor+216*roomScale,0);
            bg.transform.localScale = Vector3.one * roomScale;
            var rig = JsonUtility.FromJson<Rig>(Resources.Load<TextAsset>("Duel/rig").text);
            foreach (Pose p in rig.poses)
                poses[p.key[0]=='A'?0:1].Add(p.key.Substring(2),Load(p.key,p.x,p.y));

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
            for(int i=0;i<particles.Length;i++)
                particles[i]=new Particle {renderer=Renderer("Effects "+i,5)};
            Clip("arc",16); Clip("dust",17); Clip("flare",12); Clip("kick",12);
            Clip("lance",13); Clip("spark",15); Clip("streak",12); Clip("trail",10);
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
        void Spawn(string id, int x,int height,int face,float width,int order=6,float rotation=0)
        {
            var p = particles[slot++ % particles.Length];
            p.frames=clips[id]; p.tick=0; p.duration=p.frames.Length*2;
            var r=p.renderer;
            r.enabled=true; r.sprite=p.frames[0]; r.sortingOrder=order;
            r.flipX=face<0; r.color=Color.white;
            r.transform.position=new Vector3(x,900-Floor+height,0);
            r.transform.rotation=Quaternion.Euler(0,0,rotation);
            r.transform.localScale=Vector3.one*(width/r.sprite.rect.width);
        }

        public void Reset()
        {
            NoticeTime=launch=0; zoom=shake=viewWidth=0;
            foreach(var p in particles) { p.duration=0; p.renderer.enabled=false; }
            audio.Stop();
        }

        void Swing(Skill skill,Fighter f,Feedback e)
        {
            Beat b = Beat.Of(skill);
            bool swapped = skill == Skill.Sweep && f.Confirm && e.Direction != f.Face;
            int dir = swapped ? e.Direction : f.Face;
            int center = swapped ? e.X : f.X + dir * (skill==Skill.Silence?172:130);
            bool kick = b.Fx=="kick";
            if (skill==Skill.Rise) Spawn("arc",center,202,dir,365,5,dir*75);
            else if (skill==Skill.Scorch) Spawn("spark",center,165,dir,245);
            else Spawn(b.Fx,center,kick?202:143,dir,kick?215:398);
            if (kick && f.Confirm) launch=14;
            audio.PlayOneShot(sounds[b.Sound],.52f);
        }

        public void Tick(Match m, Feedback e)
        {
            if (NoticeTime>0) NoticeTime--;
            if (launch>0 && --launch==0) audio.PlayOneShot(sounds["launch"],.55f);
            foreach(var p in particles)
            {
                if(p.duration==0) continue;
                if(++p.tick>=p.duration) { p.duration=0; p.renderer.enabled=false; continue; }
                p.renderer.sprite=p.frames[p.tick/2];
                p.renderer.color=new Color(1,1,1,Mathf.Min(1,(p.duration-p.tick)/9f));
            }
            shake*=.77f; zoom*=.86f;
            if(e.Kind!=Contact.Clash && e.Kind!=Contact.Parry)
            {
                if (e.Swing1) Swing(e.Move1,m.P1,e);
                if (e.Swing2) Swing(e.Move2,m.P2,e);
            }
            StepDust(m.P1); StepDust(m.P2);
            if(e.Kind==Contact.None) return;
            bool steel=e.Kind==Contact.Clash || e.Kind==Contact.Parry;
            bool hard=m.Stop>=8;
            shake=hard?11:steel?8:4;
            zoom=hard?.055f:steel?.035f:.016f;
            int height=steel?213:m.Stop==14?202:162;
            Spawn("spark",e.X,height,e.Direction,steel?530:300,9);
            if (steel || hard) Spawn("flare",e.X,height,1,steel?405:210,8);
            if (steel) Spawn("streak",e.X,height,1,375,7,-12);
            if (steel) audio.PlayOneShot(sounds["heavy"],.54f);
            else if(m.Stop!=14) audio.PlayOneShot(sounds["impact"],e.Kind==Contact.Block?.16f:.31f);
            switch(e.Kind)
            {
                case Contact.Clash: Notice = e.Source==0 ? "拼   刀" : e.Source>0 ? "拼刀  ·  我方占优" : "拼刀  ·  对手占优"; break;
                case Contact.Parry: Notice="完美格挡"; break;
                case Contact.Break: Notice="破   防"; break;
                case Contact.Block: Notice="格   挡"; break;
                default: Notice=null; break;
            }
            NoticeTime=Notice==null?0:29;
        }

        void StepDust(Fighter f)
        {
            if(f.Age==1 && (f.Mode==Motion.Dash || f.Mode==Motion.Evade || f.Attacking && f.Move.Travel>120))
                Spawn("dust",f.X,50,f.Face,280,-1);
        }

        public void Draw(Match m, float time)
        {
            float ratio=Screen.width/(float)Screen.height/(16f/9);
            cam.rect=ratio>1?new Rect((1-1/ratio)*.5f,0,1/ratio,1):new Rect(0,(1-ratio)*.5f,1,ratio);
            float cx=(m.P1.X+m.P2.X)*.5f;
            int distance=Math.Abs(m.P1.X-m.P2.X);
            float width=Mathf.Max(2160+Mathf.Max(0,distance-580)*.32f,distance+400);
            float blend=viewWidth==0 ? 1 : 1-Mathf.Exp(-Time.unscaledDeltaTime*11);
            viewWidth=Mathf.Lerp(viewWidth,width,blend);
            viewX=Mathf.Lerp(viewX,cx,blend);
            float actual=Mathf.Clamp(viewWidth/(1+zoom),distance+360,Fight.Width);
            // Bound tracking lag by the actual room and both fighter positions.
            float margin=(actual-distance)*.5f-180;
            viewX=Mathf.Clamp(viewX,cx-margin,cx+margin);
            viewX=Mathf.Clamp(viewX,actual*.5f,Fight.Width-actual*.5f);
            cam.orthographicSize=actual*9f/32;
            cam.transform.position=new Vector3(viewX+shake*Mathf.Sin(m.Frame*7.3f),
                900-Floor+(Floor-450)/Projection+shake*.6f*Mathf.Cos(m.Frame*5.4f),-10);
            bool bind=m.Stop>0 && m.P1.Mode==Motion.Recoil && m.P2.Mode==Motion.Recoil;
            bool touching=distance<=Fight.Gap+2;
            DrawActor(0,m.P1,time,bind,touching);
            DrawActor(1,m.P2,time+1.7f,bind,touching);
        }
        void DrawActor(int i,Fighter f,float t,bool bind,bool touching)
        {
            var r=body[i];
            string pose=bind?(f.Role==Role.Val?"guard":"edge"):Beat.PoseOf(f);
            bool pressing=touching && f.Mode==Motion.Walk && f.Direction==f.Face;
            if(pressing) pose=f.Role==Role.Val?"draw":"set";
            r.sprite=poses[(int)f.Role][pose];
            r.flipX=f.Role==Role.Val ? f.Face>0 : f.Face<0;
            r.sortingOrder=f.Attacking?3:f.Stunned?0:1;
            float bob=f.Mode==Motion.Walk && !pressing?Mathf.Abs(Mathf.Sin(t*15))*5:0;
            float breath=f.Mode==Motion.Idle?Mathf.Sin(t*3)*.007f:0;
            r.transform.position=new Vector3(f.X,900-Floor+bob,0);
            r.transform.localScale=new Vector3(1-breath*.4f,1+breath,1)*BodyScale;
            r.color=f.Invincible?new Color(.8f,.85f,1,.52f):f.Stunned && f.Age<3?new Color(1,.63f,.58f):Color.white;
            shadow[i].transform.position=new Vector3(f.X,900-Floor-2,0);
        }
    }
}
