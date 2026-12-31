using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // The partner's cut is authored at 40 Hz, including the compressed S3-3 tail.
        // The source clock is also used by the grip pose, core stroke and sound cues.
        const float CutAngle=34.8f;
        RiftLayers rift;
        Sprite rienBlade,rienGlint;
        static float EaseCut(float t)=>Mathf.SmoothStep(0,1,t);
        void DrawRift(int seat,in Fighter f,RienArt.Clip clip,float time)
        {
            float flash=(time-clip.rift)*40;
            if(flash< -8)return;
            var view=rienViews[seat];
            int side=f.Face;
            if(!rienGlint)rienGlint=Load("RienGlint");
            if(flash<0)
            {
                // Raised hand in the untrimmed pose, relative to the foot.
                var grip=new Vector2(f.X-side*42*RienUnit/200,f.Y+408*RienUnit/200);
                float t=1+flash/8,fade=1-.32f*EaseCut((t-.72f)/.28f);
                Ray(view,rienGlint,9,grip,side*8,side,
                    (46+232*EaseCut(t/.63f))*RienUnit/81,190*fade*RienUnit/81,
                    (.28f+.72f*EaseCut(t/.32f))*fade);
                Ray(view,rienGlint,9,grip,side*8+90,side,
                    (24+158*EaseCut((t-.10f)/.55f))*RienUnit/81,162*fade*RienUnit/81,
                    EaseCut(t/.38f)*fade);
                return;
            }
            float age=flash-1;
            if(age>24)age=24+(age-24)*24/Mathf.Clamp((clip.end-clip.rift)*40-25,1,24);
            float remaining=1-EaseCut((age-24)/24);
            if(remaining<=0)return;
            var center=f.Confirm?view.cutCenter:new Vector2(f.X+side*Height*.88f,f.Y+Height*.52f);
            float degrees=side*CutAngle;
            var axis=(Vector2)(Quaternion.Euler(0,0,degrees)*Vector3.right);
            float amount=EaseCut(age/12)*remaining;
            if(f.Confirm && amount>0)
            {
                rift??=new RiftLayers(parent);
                rift.Split(this,1-seat,center,axis,side,amount);
            }
            // A miss still swings the scythe. Never stick the beam to an evading target.
            if(!rienBlade)rienBlade=Load("RienBlade");
            float h=Height*1.25f,burst=EaseCut(age/2);
            float width=.78f+burst*(7.6f-2.65f*EaseCut((age-2)/8));
            Ray(view,rienBlade,4,center,degrees,side,5.4f*h,width*remaining*2*h/3,
                (.59f+.21f*burst)*remaining);
            if(age<=0 || age>=11)return;
            float u=age/11;
            var shine=center+(axis*(side*(2*u-1)*1.92f)+Vector2.Perpendicular(axis)*.052f)*h;
            Ray(view,rienGlint,5,shine,degrees,side,1.5f*h,3.7f*2*h/3,Mathf.Sin(u*Mathf.PI));
        }

        void Ray(RienView view,Sprite art,int order,Vector2 at,float angle,int side,float length,float breadth,float alpha)
        {
            float unit=1/art.rect.width;
            view.Place(this,art,order,at.x,at.y,side<0,length*unit,breadth*unit,angle,new Color(1,1,1,alpha));
        }

        // Reproject the live hall, platforms and victim in world space. The camera
        // can track or shake without moving the seam. No backbuffer copy, overlay
        // camera, UI capture or frozen double of a fighter who has already moved.
        sealed class RiftLayers
        {
            readonly Mesh quad;
            readonly Material material;
            readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
            readonly SpriteRenderer[] sources=new SpriteRenderer[6];
            readonly MeshRenderer[] parts=new MeshRenderer[6];
            int count;

            public RiftLayers(Transform root)
            {
                material=new Material(Resources.Load<Shader>("Duel/RienRift"));
                material.SetVectorArray("_Faults",faults);
                quad=new Mesh{name="Rien cut surface"};
                quad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),
                    new Vector3(.5f,.5f),new Vector3(-.5f,.5f)};
                quad.triangles=new[]{0,1,2,0,2,3};
                for(int i=0;i<parts.Length;i++)
                {
                    var obj=new GameObject("Rien cut layer");
                    obj.transform.SetParent(root,false);
                    obj.AddComponent<MeshFilter>().sharedMesh=quad;
                    var part=parts[i]=obj.AddComponent<MeshRenderer>();
                    part.sharedMaterial=material;
                    part.enabled=false;
                }
            }

            public void Clear()
            {
                while(count>0)
                {
                    int i=--count;
                    if(sources[i])sources[i].forceRenderingOff=false;
                    if(parts[i])parts[i].enabled=false;
                }
            }

            public void Split(Stage stage,int victim,Vector2 center,Vector2 axis,int side,float amount)
            {
                if(count!=0)return;
                material.SetVector("_Cut",new Vector4(center.x,center.y+900-Floor,axis.x,axis.y));
                material.SetVector("_Shift",new Vector4(Height,side*.46f*amount,.065f*amount,0));
                Layers(stage,victim);
            }

            public void Shatter(Stage stage,int victim,int age)
            {
                if(count!=0)return;
                var center=stage.cam.transform.position;
                float t=age/(float)(Fight.SeverDuration-Fight.SeverShatter);
                float travel=Mathf.Lerp(.18f,1,t);
                float fade=1-EaseCut((t-.36f)/.64f);
                material.SetVector("_Cut",new Vector4(center.x,center.y,0,0));
                material.SetVector("_Shift",new Vector4(stage.cam.orthographicSize*32/9,travel,fade,1));
                Layers(stage,victim);
            }

            void Layers(Stage stage,int victim)
            {
                Draw(stage.bg);
                foreach(var gallery in stage.galleries) Draw(gallery);
                Draw(stage.shadow[victim]);
                Draw(stage.body[victim]);
            }

            // When the two bodies cross, only the covered pixels of the front
            // sprite become translucent. Uncovered art and effects stay intact.
            public void Overlap(SpriteRenderer front,SpriteRenderer back,float strength,float pixel)
            {
                if(count!=0 || !front.sprite || !back.sprite || !front.enabled || !back.enabled ||
                   !front.bounds.Intersects(back.bounds) || back.color.a<=.05f || front.color.a<=.05f)return;
                material.SetVector("_Shift",new Vector4(pixel*2.4f,strength*back.color.a,0,-1));
                props.SetTexture("_Below",back.sprite.texture);
                BindSprite(back,"_BelowUV","_BelowRect");
                Draw(front);
            }

            void BindSprite(SpriteRenderer src,string matrix,string region)
            {
                var sprite=src.sprite;
                var rect=sprite.rect;
                var tex=sprite.texture;
                var pos=rect.position+sprite.pivot;
                float ppu=sprite.pixelsPerUnit;
                var uv=Matrix4x4.TRS(new Vector3(pos.x/tex.width,pos.y/tex.height,0),Quaternion.identity,
                    new Vector3((src.flipX?-ppu:ppu)/tex.width,(src.flipY?-ppu:ppu)/tex.height,1));
                props.SetMatrix(matrix,uv*src.transform.worldToLocalMatrix);
                props.SetVector(region,new Vector4(rect.xMin/tex.width,rect.yMin/tex.height,
                    rect.xMax/tex.width,rect.yMax/tex.height));
            }

            void Draw(SpriteRenderer src)
            {
                if(!src.enabled || src.forceRenderingOff || !src.sprite)return;
                BindSprite(src,"_ToUV","_Rect");
                props.SetTexture("_MainTex",src.sprite.texture);
                props.SetColor("_Tint",src.color);
                var mat=src.sharedMaterial;
                props.SetVector(HitWash,mat && mat.HasProperty(HitWash)?mat.GetVector(HitWash):Vector4.zero);
                var part=parts[count];
                var bounds=src.bounds;
                part.transform.position=bounds.center;
                part.transform.localScale=new Vector3(bounds.size.x+Height,bounds.size.y+Height,1);
                part.sortingOrder=src.sortingOrder;
                part.SetPropertyBlock(props);
                part.enabled=true;
                sources[count++]=src;
                src.forceRenderingOff=true;
            }

            public void Dispose()
            {
                Clear();
                foreach(var part in parts)if(part)Object.Destroy(part.gameObject);
                Object.Destroy(quad);
                Object.Destroy(material);
            }
        }
    }
}
