using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        readonly Dictionary<(string,bool),Texture2D> portraits=new Dictionary<(string,bool),Texture2D>();
        static string Controller(Strategy s,string fallback) =>
            s?.Portrait=="Dot"?"小 Dot":s?.Portrait=="Cat"?"猫猫":
            s?.Name=="FishVal" || s?.Name=="FishVerg" ? "大肥鱼" : s?.Name??fallback;

        // Bake the seat rim at the same time as the portrait. No per-frame sampling.
        Texture2D Portrait(Strategy strategy,bool firstSeat)
        {
            string id=strategy?.Portrait;
            if(string.IsNullOrEmpty(id)) return null;
            var key=(id,firstSeat);
            if(portraits.TryGetValue(key,out var face))return face;
            var art=Resources.Load<Texture2D>("Duel/Operators/"+id);
            if(art==null || !art.isReadable)
            {
                Debug.LogWarning("Missing or unreadable strategy portrait: "+id);
                return portraits[key]=null;
            }
            float side=Mathf.Min(art.width,art.height);
            // Top-left pixel coordinates. Only the first, idle pose on Dot's sheet.
            Rect crop=id=="Dot"?new Rect(93,43,356,356):
                new Rect((art.width-side)/2,(art.height-side)/2,side,side);
            const int n=192;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n,v=(y+.5f)/n;
                float radius=2*Mathf.Sqrt((u-.5f)*(u-.5f)+(v-.5f)*(v-.5f));
                if(radius>1)continue;
                var color=art.GetPixelBilinear((crop.x+u*crop.width)/art.width,1-(crop.y+(1-v)*crop.height)/art.height);
                Color baseColor=Color.Lerp(Hex(0x18111d),Hex(0x594267),v);
                color=Color.Lerp(baseColor,color,color.a);
                if(radius>.85f)color=Hex(0x160f17);
                if(radius>.885f && radius<.959f)
                    color=Color.Lerp(firstSeat?gold:red,ivory,Mathf.Clamp01((v-u)*.8f));
                color.a=Mathf.Clamp01((1-radius)*n/2);
                pixels[y*n+x]=color;
            }
            face=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Operator "+id,wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,mipMapBias=-.65f};
            face.SetPixels32(pixels);
            face.Apply(true,true);
            return portraits[key]=face;
        }

        bool OperatorBadge(Stage stage,in Fighter f,in Fighter rival,Strategy strategy,bool firstSeat,bool burst)
        {
            var face=Portrait(strategy,firstSeat);
            if(face==null || f.Hp<=0)return false;
            float x=stage.ScreenX(f.X);
            float head=stage.GroundY-(f.Y+316)*stage.Projection;
            float y=head-50;
            float outward=f.X==rival.X?(firstSeat?-1:1):Mathf.Sign(f.X-rival.X);
            // Move aside on high jumps and while the grouped damage numbers rise.
            // Leave room at the wall and never put a disc directly over a face.
            float top=stage.NoticeTime>0 && Mathf.Abs(x-800)<225?262:222;
            float offset=burst?113:Mathf.Clamp01((top+10-y)/32)*74;
            if(offset>0 && (x+outward*offset<35 || x+outward*offset>1565))outward=-outward;
            x=Mathf.Clamp(x+outward*offset,35,1565);
            y=Mathf.Max(y,top);
            var accent=firstSeat?gold:red;
            Gem(x,y+31,14,coal);
            Gem(x,y+31,10,accent);
            Box(x-31,y-31,62,62,Color.white,0,face);
            return true;
        }
    }
}
