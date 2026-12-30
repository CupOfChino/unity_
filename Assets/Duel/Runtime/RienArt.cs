using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Duel.View
{
    // Tools/Pack-RienStage.cjs assembles the art once. Only the index stays in RAM.
    // Bodies and HUD icons are shared by both seats. Evict old transient FX and ink
    // frames first so a long match does not permanently decode the whole archive.
    public static partial class RienArt
    {
        [Serializable] internal struct Key { public float t,v; }
        [Serializable] internal struct Face { public float t; public int file; }
        [Serializable] internal struct Part { public float t,end; public int lane,file; }
        [Serializable] internal struct Layer
        {
            public int index;
            public float t,end,scale;
            public bool hit,dash,ready,core;
        }
        [Serializable] internal class Clip
        {
            public string key;
            public float first,end,rift;
            public Part[] art;
            public Layer[] layers;
        }
        [Serializable] internal struct Phrase
        {
            public int index,prep;
            public float start,end,first,impact;
        }
        [Serializable] internal class Sequence { public int[] seq; }
        [Serializable] internal class Frame
        {
            public string key;
            public float x,y,px,py,ppu;
            public int offset,length;
            [NonSerialized] internal Texture2D tex;
            [NonSerialized] internal Sprite sprite,front;
            [NonSerialized] internal int last;
            [NonSerialized] internal bool body,part;
        }
        [Serializable] internal class Library
        {
            public Frame[] files;
            public Clip[] clips;
            public Face[] un;
            public Key[] @short;
            public Sequence[] fx;
            public int[] regular,aura;
            public Phrase[] finale;
        }

        static readonly Dictionary<string,int> index=new Dictionary<string,int>(StringComparer.Ordinal);
        static readonly LinkedList<Frame> transient=new LinkedList<Frame>();
        static int generation,offset,bytes;
        static Library library;
        static FileStream stream;
        internal static Library Book
        {
            get
            {
                if(library!=null)return library;
                string path=Path.Combine(Application.streamingAssetsPath,"Rien","Stage.bytes");
                stream=File.OpenRead(path);
                try
                {
                    using var reader=new BinaryReader(stream,Encoding.UTF8,true);
                    if(reader.ReadInt32()!=0x31534e52)throw new InvalidDataException("Rien Stage header");
                    int size=reader.ReadInt32();
                    if(size<1 || size>4000000)throw new InvalidDataException("Rien Stage metadata");
                    var data=JsonUtility.FromJson<Library>(Encoding.UTF8.GetString(reader.ReadBytes(size)));
                    offset=size+8;
                    if(data.regular.Length!=54 || data.finale.Length!=108 || data.aura.Length!=109 ||
                        data.un.Length!=13 || data.@short.Length<2)throw new InvalidDataException("Rien timeline");
                    for(int i=0;i<data.files.Length;i++)
                    {
                        var f=data.files[i];
                        if(f.length<=0 || f.offset<0 || offset+(long)f.offset+f.length>stream.Length)
                            throw new InvalidDataException("Rien frame "+f.key);
                        index.Add(f.key,i);
                    }
                    foreach(var clip in data.clips)
                    foreach(var part in clip.art)
                    {
                        var frame=data.files[part.file];
                        frame.part=true;
                        frame.body=part.lane==0;
                    }
                    return library=data;
                }
                catch
                {
                    stream.Dispose(); stream=null; index.Clear();
                    throw;
                }
            }
        }

        public static Texture2D Texture(string key)=>Load(Find(key),false).tex;
        internal static int Find(string key)
        {
            _=Book;
            return index[key];
        }

        static void Drop(UnityEngine.Object obj)
        {
            if(!obj)return;
            if(Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
        static void Unload(Frame f)
        {
            Drop(f.front); Drop(f.sprite); Drop(f.tex);
            f.front=f.sprite=null; f.tex=null;
        }
        internal static void Dispose()
        {
            stream?.Dispose(); stream=null;
            if(library!=null)foreach(var frame in library.files)Unload(frame);
            library=null;
            index.Clear(); transient.Clear();
            bytes=generation=0;
            Drop(petal);Drop(halo);Drop(mist);
            petal=halo=mist=null;
            foreach(var tex in generated)Drop(tex);
            generated.Clear();
        }
        internal static void BeginDraw()
        {
            ++generation;
            if(bytes<64*1024*1024)return;
            var entry=transient.First;
            while(entry!=null && bytes>56*1024*1024)
            {
                var next=entry.Next;
                var f=entry.Value;
                if(f.last+2<generation)
                {
                    bytes-=f.tex.width*f.tex.height*4;
                    Unload(f);
                    transient.Remove(entry);
                }
                entry=next;
            }
        }
        static Frame Load(int id,bool effect)
        {
            var f=Book.files[id];
            f.last=generation;
            if(f.tex)return f;
            stream.Position=offset+f.offset;
            var png=new byte[f.length];
            for(int n=0;n<png.Length;)
            {
                int read=stream.Read(png,n,png.Length-n);
                if(read<=0)throw new EndOfStreamException(f.key);
                n+=read;
            }
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false) {name=f.key};
            if(!ImageConversion.LoadImage(tex,png,true))
            {
                Drop(tex);throw new InvalidDataException(f.key);
            }
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.filterMode=FilterMode.Bilinear;
            f.tex=tex;
            if(effect)
            {
                transient.AddLast(f);
                bytes+=tex.width*tex.height*4;
            }
            return f;
        }
        internal static Sprite Art(int id,bool effect=false)
        {
            var f=Load(id,effect);
            if(f.sprite)return f.sprite;
            var tex=f.tex;
            // The source timeline keeps full-size pixel offsets. Only embedded
            // attack PNGs were downsampled. Body pivots are in source pixels,
            // all other pivots are already at the centre of the stored texture.
            const float poseRatio=.68f, fxRatio=.225f;
            float ratio=f.part?poseRatio:effect?fxRatio:1;
            var pivot=new Vector2(f.px/tex.width,f.py/tex.height)*(f.body?poseRatio:1);
            return f.sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),pivot,f.ppu*ratio,0,SpriteMeshType.FullRect);
        }
        internal static Sprite Aura(int frame,bool front)
        {
            var f=Load(Book.aura[frame],true);
            if(!f.sprite)
            {
                var tex=f.tex;
                var pivot=new Vector2(.5f,.5f);
                float h=tex.height*.5f;
                f.sprite=Sprite.Create(tex,new Rect(0,h,tex.width,h),pivot,1,0,SpriteMeshType.FullRect);
                f.front=Sprite.Create(tex,new Rect(0,0,tex.width,h),pivot,1,0,SpriteMeshType.FullRect);
            }
            return front?f.front:f.sprite;
        }

        // Same facial contour as the partner's RienAura. Keep the hair on the live sprite.
        internal static Sprite Smile()
        {
            var f=Load(Find("smile"),false);
            if(f.sprite)return f.sprite;
            f.sprite=Sprite.Create(f.tex,new Rect(146,f.tex.height-164,36,40),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
            Vector2 P(float x,float y)=>new Vector2(x-146,164-y);
            Vector2[] verts={P(164,144),P(147,145),P(147,137),P(148,132),P(151,128),P(156,126),
                P(163,125),P(168,129),P(174,136),P(178,137),P(180,143),P(178,151),P(173,158),
                P(166,162),P(158,163),P(152,159),P(149,155),P(147,151)};
            var tris=new ushort[(verts.Length-1)*3];
            for(int j=1;j<verts.Length;j++)
            {
                tris[j*3-2]=(ushort)j;
                tris[j*3-1]=(ushort)(j+1==verts.Length?1:j+1);
            }
            f.sprite.OverrideGeometry(verts,tris);
            return f.sprite;
        }

        static readonly List<Texture2D> generated=new List<Texture2D>();
        static Sprite petal,halo,mist;
        internal static Sprite Petal=>petal?petal:petal=Paint(0);
        internal static Sprite Halo=>halo?halo:halo=Paint(1);
        internal static Sprite Mist=>mist?mist:mist=Paint(2);
        static Sprite Paint(int kind)
        {
            var tex=new Texture2D(100,100,TextureFormat.RGBA32,false) {wrapMode=TextureWrapMode.Clamp};
            generated.Add(tex);
            var pixels=new Color32[10000];
            for(int i=0;i<pixels.Length;i++)
            {
                float x=(i%100-49.5f)/50,y=(i/100-49.5f)/50;
                Color c;
                if(kind==0)
                {
                    float r=(x+.08f*y*y)*2.5f/(1+.42f*y);
                    c=Color.Lerp(new Color(.03f,.34f,1),new Color(.75f,1,1),.48f+.5f*y);
                    c.a=Mathf.Clamp01((.91f-y*y-r*r)*8);
                }
                else if(kind==1)
                {
                    float r=Mathf.Abs(Mathf.Sqrt(x*x*15+y*y*1.3f)-1);
                    c=Color.Lerp(new Color(1,.96f,.61f),new Color(1,.64f,.03f),Mathf.Clamp01(r*6));
                    c.a=Mathf.Clamp01((.22f-r)*19)+.14f*Mathf.Clamp01(1-r*2);
                }
                else c=new Color(1,1,1,Mathf.Pow(Mathf.Max(0,1-x*x-y*y),2));
                pixels[i]=c;
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,100,100),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        }
    }
}
