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
            s?.Portrait=="Fish" ? "大肥鱼" : s?.Name??fallback;

        Texture2D SelectionPortrait(StrategyMenu m,int seat)
        {
            var bot=m.Bots[seat];
            bool dummy=m.Current==StrategyMenu.Mode.Training && seat==1;
            if(!dummy && Portrait(bot,seat==0) is Texture2D face)return face;
            string id=dummy?"dummy":bot==null?"player":bot==Strategies.Practice?"practice":
                bot==Strategies.Dragon?"dragon":"cpu";
            var key=("@"+id,seat==0);
            if(portraits.TryGetValue(key,out var cached))return cached;
            return portraits[key]=MakeFace(null,id,seat==0);
        }

        // Unit disc coordinates, positive y points up. Keep fallback symbols
        // distinct from the three actual fighter portraits at small sizes.
        static bool OperatorSymbol(string id,float x,float y)
        {
            x=Mathf.Abs(x);
            switch(id)
            {
                case "player":
                    return x*x+(y-.23f)*(y-.23f)<.081f ||
                        y<-.11f && x*x+2*(y+.59f)*(y+.59f)<.42f;
                case "cpu":
                    if(y>.31f)return x<.034f && y<.56f || x*x+(y-.57f)*(y-.57f)<.008f;
                    if(x>.47f)return x<.59f && Mathf.Abs(y+.05f)<.16f;
                    return Mathf.Abs(y+.06f)<.37f && x+Mathf.Abs(y+.06f)<.75f &&
                        !(Mathf.Abs(x-.2f)<.077f && Mathf.Abs(y-.01f)<.108f) &&
                        !(x<.16f && Mathf.Abs(y+.245f)<.035f);
                case "dummy":
                    float r=Mathf.Sqrt(x*x+y*y);
                    return r<.135f || Mathf.Abs(r-.325f)<.052f || Mathf.Abs(r-.555f)<.048f ||
                        x<.035f && Mathf.Abs(y)>.435f || Mathf.Abs(y)<.035f && x>.435f;
                case "practice":
                    float u=(x-y)*.7071f,v=(x+y)*.7071f;
                    return Mathf.Abs(u)<.083f && v>-.29f && v+Mathf.Abs(u)<.72f ||
                        Mathf.Abs(u)<.24f && Mathf.Abs(v+.3f)<.045f ||
                        Mathf.Abs(u)<.06f && v<-.29f && v>-.61f ||
                        Mathf.Abs(v)<.085f && u<.29f && u-Mathf.Abs(v)>-.72f ||
                        Mathf.Abs(v)<.24f && Mathf.Abs(u-.3f)<.045f ||
                        Mathf.Abs(v)<.06f && u>.29f && u<.61f;
                default:return false;
            }
        }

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
            return portraits[key]=MakeFace(art,id,firstSeat);
        }

        Texture2D MakeFace(Texture2D art,string id,bool firstSeat)
        {
            float side=art?Mathf.Min(art.width,art.height):0;
            // Top-left pixel coordinates. Only the first, idle pose on Dot's sheet.
            Rect crop=!art?default:id=="Dot"?new Rect(93,43,356,356):
                new Rect((art.width-side)/2,(art.height-side)/2,side,side);
            const int n=192;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n,v=(y+.5f)/n;
                float radius=2*Mathf.Sqrt((u-.5f)*(u-.5f)+(v-.5f)*(v-.5f));
                if(radius>1)continue;
                Color color;
                if(art)
                {
                    var sample=art.GetPixelBilinear((crop.x+u*crop.width)/art.width,1-(crop.y+(1-v)*crop.height)/art.height);
                    var background=Color.Lerp(Hex(0x18111d),Hex(0x594267),v);
                    color=Color.Lerp(background,sample,sample.a);
                }
                else
                {
                    Color ink=firstSeat?p1Ink:p2Ink;
                    color=OperatorSymbol(id,2*u-1,2*v-1)?Color.Lerp(ink,ivory,.3f+v*.65f):
                        Color.Lerp(Hex(0x130f18),ink,.05f+.18f*v);
                }
                if(radius>.85f)color=Hex(0x160f17);
                if(radius>.885f && radius<.959f)
                    color=Color.Lerp(firstSeat?gold:red,ivory,Mathf.Clamp01((v-u)*.8f));
                color.a=Mathf.Clamp01((1-radius)*n/2);
                pixels[y*n+x]=color;
            }
            var face=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Operator "+id,wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,mipMapBias=-.65f};
            face.SetPixels32(pixels);
            face.Apply(true,true);
            return face;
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
