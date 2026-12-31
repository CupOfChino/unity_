using System;
using System.IO;
using Duel.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // The SHN2 capture is premultiplied, bottom-up RGBAHalf. Both fighters use
        // the same two textures. Never load the 60 MiB movie as a managed byte[].
        sealed class HeartLight : IDisposable
        {
            const int Count=180, Fade=10, Loop=67, Fps=30;
            const int BackW=148, BackH=218, FrontW=62, FrontH=144;
            const int BackBytes=BackW*BackH*8, FrameBytes=BackBytes+FrontW*FrontH*8;
            // Preset companions use .35 at the foot, with 550 body pixels per unit.
            const float Scale=BodyScale*550f*.35f/48f;
            const string ShaderPath="Duel/Ego/Heart/Shin";
            readonly SpriteRenderer[] rear=new SpriteRenderer[2], sparks=new SpriteRenderer[2];
            readonly byte[] raw=new byte[FrameBytes];
            readonly ushort[] pixels=new ushort[FrameBytes/2];
            readonly ushort[] linear;
            readonly Material material;
            readonly Sprite back,front;
            readonly FileStream stream;
            int previous=-1,lead;
            float waitingFrom;

            static FileStream Open()
            {
                var path=Path.Combine(Application.streamingAssetsPath,"ShinNative.bytes");
                var file=File.OpenRead(path);
                try
                {
                    if(!BitConverter.IsLittleEndian || file.Length!=4L+(Count+Fade)*FrameBytes ||
                       file.ReadByte()!='S' || file.ReadByte()!='H' || file.ReadByte()!='N' || file.ReadByte()!='2')
                        throw new InvalidDataException("Invalid SHN2 heart light: "+path);
                    return file;
                }
                catch { file.Dispose(); throw; }
            }

            static int FrameAt(int ticks)
            {
                int n=ticks*Fps/Fight.Rate;
                if(n>=Count) n=Loop+(n-Count)%(Count-Loop);
                // The last ten sustained frames use the extra baked crossfade.
                return n>=Count-Fade?n+Fade:n;
            }

            static Sprite Plane(int w,int h,int x,int y)
            {
                var tex=new Texture2D(w,h,TextureFormat.RGBAHalf,false,true)
                    {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                return Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f-x/(float)w,.5f-y/(float)h),
                                     1,0,SpriteMeshType.FullRect);
            }

            public HeartLight(Stage stage)
            {
                var shader=Resources.Load<Shader>(ShaderPath);
                if(!shader || !shader.isSupported || !SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf))
                    throw new NotSupportedException("Shin requires the premultiplied shader and RGBAHalf");
                stream=Open();
                try
                {
                    if(QualitySettings.activeColorSpace==ColorSpace.Linear)
                    {
                        // Convert captured RGB before bilinear filtering. Alpha is coverage.
                        linear=new ushort[0x4c01]; // capture range 0..16, including HDR
                        for(ushort i=0;i<linear.Length;i++)
                            linear[i]=Mathf.FloatToHalf(Mathf.GammaToLinearSpace(Mathf.HalfToFloat(i)));
                    }
                    material=new Material(shader);
                    back=Plane(BackW,BackH,0,107);
                    front=Plane(FrontW,FrontH,2,81);
                    for(int i=0;i<2;i++)
                    {
                        rear[i]=stage.Renderer("Shin back "+(i+1),0);
                        sparks[i]=stage.Renderer("Shin sparks "+(i+1),0);
                        rear[i].sharedMaterial=sparks[i].sharedMaterial=material;
                        rear[i].sprite=back;
                        sparks[i].sprite=front;
                    }
                }
                catch { Dispose(); throw; }
            }

            void Upload(int frame)
            {
                if(frame==previous)return;
                long offset=4L+frame*FrameBytes;
                if(stream.Position!=offset)stream.Position=offset;
                for(int done=0;done<raw.Length;)
                {
                    int n=stream.Read(raw,done,raw.Length-done);
                    if(n==0)throw new EndOfStreamException("Truncated SHN2 frame");
                    done+=n;
                }
                Buffer.BlockCopy(raw,0,pixels,0,FrameBytes);
                if(linear!=null)
                    for(int i=0;i<pixels.Length;i+=4)
                    {
                        pixels[i]=linear[pixels[i]];
                        pixels[i+1]=linear[pixels[i+1]];
                        pixels[i+2]=linear[pixels[i+2]];
                    }
                back.texture.SetPixelData(pixels,0,0);
                front.texture.SetPixelData(pixels,0,BackBytes/2);
                back.texture.Apply(false,false);
                front.texture.Apply(false,false);
                previous=frame;
            }

            // The arena already breathes before the first input. Keep its phase on F3,
            // then use only recorded ticks so a pause, seek or dropped draw cannot drift.
            public void Reset(bool replay)
            {
                if(!replay)lead=0;
                waitingFrom=replay?float.PositiveInfinity:-1;
            }

            public void Draw(in Match m,float time,SpriteRenderer[] actors)
            {
                if(m.Frame==0 && !float.IsPositiveInfinity(waitingFrom))
                {
                    if(waitingFrom<0)waitingFrom=time;
                    lead=Mathf.FloorToInt((time-waitingFrom)*Fight.Rate);
                }
                Upload(FrameAt(lead+m.Frame));
                if(m.Unmask>0)
                {
                    for(int i=0;i<2;i++)rear[i].enabled=sparks[i].enabled=false;
                    return;
                }
                Show(0,m.P1,actors[0],m.Intro>0);
                Show(1,m.P2,actors[1],m.Intro>0);
            }

            void Show(int i,in Fighter f,SpriteRenderer actor,bool intro)
            {
                var a=rear[i];
                var b=sparks[i];
                a.enabled=b.enabled=f.Hp>0 && (f.Role==Role.Val || f.Role==Role.Verg || f.IsRien && f.R.Open);
                if(!a.enabled)return;
                a.sortingOrder=actor.sortingOrder-1;
                b.sortingOrder=actor.sortingOrder+2;
                a.flipX=b.flipX=f.Face<0;
                float opacity=intro?.18f:f.Attacking||f.Stunned?.48f:f.Charged?.68f:f.Shield>0?.85f:1f;
                var tint=new Color(1,1,1,opacity*actor.color.a);
                Place(a,f.X,f.Y,BackW*Scale,BackH*Scale,0,tint);
                Place(b,f.X,f.Y,FrontW*Scale,FrontH*Scale,0,tint);
            }

            static void Release(Object item)
            {
                if(!item)return;
                if(Application.isPlaying)Object.Destroy(item);
                else Object.DestroyImmediate(item);
            }

            public void Dispose()
            {
                stream?.Dispose();
                for(int i=0;i<2;i++)
                {
                    if(rear[i])rear[i].enabled=false;
                    if(sparks[i])sparks[i].enabled=false;
                }
                if(back){Release(back.texture);Release(back);}
                if(front){Release(front.texture);Release(front);}
                Release(material);
            }

#if UNITY_EDITOR
            public static void Verify()
            {
                using var file=Open();
                var shader=Resources.Load<Shader>(ShaderPath);
                if(shader==null || UnityEditor.ShaderUtil.ShaderHasError(shader) ||
                   FrameAt(0)!=0 || FrameAt(339)!=169 || FrameAt(340)!=180 ||
                   FrameAt(359)!=189 || FrameAt(360)!=67 || FrameAt(586)!=67)
                    throw new InvalidDataException("Invalid heart shader or loop");
            }
#endif
        }

        HeartLight heart;
#if UNITY_EDITOR
        public static void VerifyHeart() => HeartLight.Verify();
#endif
        public void DisposeHeart()
        {
            heart?.Dispose();
            heart=null;
            DisposeRien();
            foreach(var mat in hitMaterials)if(mat)UnityEngine.Object.Destroy(mat);
        }
    }
}
