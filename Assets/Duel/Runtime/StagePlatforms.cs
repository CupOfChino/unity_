using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        readonly SpriteRenderer[] galleries=new SpriteRenderer[2];
        float viewLift;

        // Both balconies share a single baked strip. The playable interval is the
        // bright top lip, not the narrower cornice or the hanging brass inlay.
        void SetupGalleries()
        {
            const int w=Fight.PlatformRight-Fight.PlatformLeft, h=56, top=6;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false)
                {name="Hall cornice",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[w*h];
            Color32 edge=new Color32(28,11,12,255), dark=new Color32(71,29,21,255),
                    brass=new Color32(157,87,43,255), gold=new Color32(232,164,81,255),
                    tip=new Color32(255,227,162,255), ruby=new Color32(207,44,27,255);
            for(int x=0;x<w;x++)
            {
                int side=Mathf.Min(x,w-1-x), center=w/2-1-side;
                for(int y=0;y<h;y++)
                {
                    Color32 c=default;
                    int inset=y<16?0:y-16;
                    if(y<31 && side>=inset)
                    {
                        c=edge;
                        if(y>=1 && y<10 && side>4)c=dark;
                        if(y==2 || y==3 || y==9 || y==26)c=brass;
                        if(y>=5 && y<=8)c=y<=6?tip:gold;
                        if(y>=13 && y<=23 && side>=13)
                        {
                            int line=Mathf.Abs((center+22)%44-22);
                            int bevel=line+Mathf.Abs(y-18)*2;
                            c=bevel==12 || bevel==13 ? brass : bevel<12 ? dark : edge;
                        }
                        if(y==27)c=gold;
                        if(side<13 && y>=10 && y<26)c=side<3?brass:dark;
                        if(side<5 && y<10)c=tip;
                    }
                    // Deep ruby lozenges, flanked by stepped gold wings.
                    int d=Mathf.Min(center,Mathf.Abs(side-33));
                    int z=d+Mathf.Abs(y-19);
                    if(y>=10 && d<92 && Mathf.Abs(y-19)*6+d<92)c=dark;
                    if(y>=10 && d<80 && (y==15 || y==21))c=brass;
                    if(z<22)c=edge;
                    if(z<19)c=brass;
                    if(z<16)c=gold;
                    if(z<13)c=edge;
                    if(z<9)c=y<18?ruby:dark;
                    if(z<4)c=tip;
                    if(center<9 && y>=38 && center+Mathf.Abs(y-43)<7)c=gold;
                    pixels[(h-y-1)*w+x]=c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            var art=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,1f-top/(float)h),1,0,SpriteMeshType.FullRect);
            for(int i=0;i<2;i++)
            {
                var r=galleries[i]=Renderer("Gallery "+i,-126);
                r.sprite=art;
                float mid=(Fight.PlatformLeft+Fight.PlatformRight)*.5f;
                r.transform.position=new Vector3(i==0?mid:Fight.Width-mid,900-Floor+Fight.PlatformHeight,0);
                r.enabled=false;
            }
        }

        void DrawGalleries(in Match m)
        {
            Color tint=Color.Lerp(Color.white,bg.color,.68f);
            if(m.Intro>0)
            {
                var caster=m.IntroSide>0?m.P1:m.P2;
                tint.a=1-CloseUp(m,caster)*(caster.OnPlatform?.52f:1f);
            }
            foreach(var r in galleries)
            {
                r.enabled=m.Platforms;
                r.color=tint;
            }
        }

        // Authoritative feet already include displacement from jumps and hits.
        // Keep the contact shadow at the support surface, never under the sprite in midair.
        static float ShadowHeight(in Fighter f,bool platforms)
        {
            return platforms && f.Y>=Fight.PlatformHeight && Fight.AbovePlatform(f.X)
                ? Fight.PlatformHeight : 0;
        }
    }
}
