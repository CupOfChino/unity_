using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        readonly SpriteRenderer[] galleries=new SpriteRenderer[3];
        readonly Sprite[] rooms=new Sprite[4];
        Sprite cornice,roof,forge,bridge;
        int lastArena=-1;
        float viewLift;

        void SetArena(byte id)
        {
            if(lastArena==id)return;
            lastArena=id;
            int room=id<2?0:id;
            if(!rooms[room])rooms[room]=Load(StrategyMenu.Background(id));
            bg.sprite=rooms[room];
            // Keep the floor stable while the camera moves. Allow extra space
            // above high jumps, below the floor and beyond both screen edges.
            float w=bg.sprite.rect.width,h=bg.sprite.rect.height;
            float ground=room==0?h*.5f+216:h*.736f;
            float scale=Mathf.Max((Fight.Width+144f)/w,(Fight.Width*MaxFloor/1600f+56)/ground);
            if(room!=0)scale=Mathf.Max(scale,(Fight.Width*(900-Floor)/1600f+48)/(h-ground));
            bg.transform.position=new Vector3(Fight.Width/2f,900-Floor+(ground-h*.5f)*scale,0);
            bg.transform.localScale=Vector3.one*scale;
            var list=Fight.PlatformsFor(id);
            for(int i=0;i<galleries.Length;i++)
            {
                var r=galleries[i];
                r.enabled=i<list.Count;
                if(!r.enabled)continue;
                var p=list[i];
                int width=p.Right-p.Left;
                if(id==2)r.sprite=roof?roof:roof=Landing(width,true);
                else if(id==3 && p.Height>300)r.sprite=bridge?bridge:bridge=Landing(width,false);
                else if(id==3)r.sprite=forge?forge:forge=Landing(width,false);
                else r.sprite=cornice;
                r.transform.position=new Vector3((p.Left+p.Right)*.5f,900-Floor+p.Height,0);
            }
        }

        // The brightest horizontal line is exactly the playable surface. Roof
        // tiles and iron vents sit below that line and never obscure a fighter.
        static Sprite Landing(int w,bool tile)
        {
            const int h=82,lip=5;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false)
                {name=tile?"Jade eaves":"Iron grating",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[w*h];
            Color32 rim=tile?new Color32(152,240,253,255):new Color32(255,190,83,255);
            Color32 bevel=tile?new Color32(46,129,152,255):new Color32(164,74,28,255);
            Color32 body=tile?new Color32(22,51,77,255):new Color32(51,56,63,255);
            Color32 edge=new Color32(11,19,31,255),bolt=new Color32(234,191,116,255);
            for(int x=0;x<w;x++)
            {
                int side=Mathf.Min(x,w-1-x);
                for(int y=0;y<h;y++)
                {
                    int v=y-lip;
                    Color32 c=default;
                    if(v>=0 && v<38 && side>=(tile?Mathf.Max(0,v-14)*2:Mathf.Max(0,v-23)))
                    {
                        c=v<4?rim:v<9?bevel:v<12||v>=32?edge:body;
                        if(v>=12 && v<30)
                        {
                            int u=side%46;
                            if(tile)
                            {
                                int d=Mathf.Abs(u-23)+Mathf.Abs(v-18)*2;
                                c=d<9?edge:d<13?bevel:body;
                            }
                            else
                            {
                                int slot=(side+v/2)%80;
                                if(slot<28)c=slot<3?bevel:edge;
                                if(slot>=6 && slot<24 && v<18)c=rim;
                                int d=Mathf.Abs(u-26)+Mathf.Abs(v-21);
                                if(d<7)c=d<4?bolt:edge;
                            }
                        }
                        if(v==33||v==34)c=bevel;
                    }
                    int b=Mathf.Abs(side-(tile?69:35));
                    if(tile)
                    {
                        if(v>=34 && v<69 && b<2)c=bolt;
                        if(b+Mathf.Abs(v-49)<11)c=b+Mathf.Abs(v-49)<7?rim:bevel;
                        if(v>=62 && v<74 && b<3+(v-62)/3)c=bevel;
                    }
                    else if(v>=30 && v+side<148 && side>32)
                    {
                        int d=Mathf.Abs(side-34-(v-30));
                        if(d<9)c=d>=6?body:edge;
                    }
                    pixels[(h-1-y)*w+x]=c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,1-lip/(float)h),1,0,SpriteMeshType.FullRect);
        }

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
            cornice=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,1f-top/(float)h),1,0,SpriteMeshType.FullRect);
            for(int i=0;i<galleries.Length;i++)
                galleries[i]=Renderer("Gallery "+i,-126);
            SetArena(0);
        }

        void DrawGalleries(in Match m)
        {
            Color tint=Color.Lerp(Color.white,bg.color,.68f);
            if(m.Intro>0)
            {
                var caster=m.IntroSide>0?m.P1:m.P2;
                tint.a=1-CloseUp(m,caster)*(caster.OnPlatform?.52f:1f);
            }
            foreach(var r in galleries) r.color=tint;
        }

        // Authoritative feet already include displacement from jumps and hits.
        // Keep the contact shadow at the support surface, never under the sprite in midair.
        static float ShadowHeight(in Fighter f,byte arena)
        {
            int h=Fight.PlatformAt(arena,f.X);
            return f.Y>=h?h:0;
        }
    }
}
