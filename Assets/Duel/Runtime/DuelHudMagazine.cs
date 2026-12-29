using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class DuelHud
    {
        const float CylinderSpace=96;
        readonly Texture2D drum=Metal(0), socket=Metal(1), shell=Metal(2);

        // A fixed, bevelled drum and two reusable chamber faces. Generate the small
        // radial textures once per HUD, independent of the canvas render resolution.
        static Texture2D Metal(int part)
        {
            int size=part==0?192:52;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=(2*x+1f)/size-1, v=(2*y+1f)/size-1;
                float r=Mathf.Sqrt(u*u+v*v);
                if(r>=1) continue;
                float light=.5f+.35f*(v-u);
                var metal=Color.Lerp(Hex(0x774721),Hex(0xffdfa2),light);
                var dark=Color.Lerp(Hex(0x161317),Hex(0x493831),light);
                Color c;
                if(part==0)
                {
                    float spokes=Mathf.Cos(PlatformEffects.Magazine*Mathf.Atan2(u,v));
                    c=r>.965f?Hex(0x100d12):r>.926f?metal:r>.89f?Hex(0x1b1415):
                        r>.86f && spokes<-.45f?metal:r>.805f && spokes<-.65f?Hex(0x140e12):
                        r>.31f?dark:r>.28f?metal:Hex(0x110f13);
                }
                else if(part==1)
                    c=r>.90f?metal:r>.77f?Hex(0x302426):Hex(0x080609);
                else
                    c=r>.84f?Hex(0xffdda0):r>.75f?Hex(0x9a5420):
                        r>.39f?Color.Lerp(Hex(0xe88d24),Hex(0xffefb6),light):
                        r>.29f?Hex(0x7e4316):Hex(0xffedbf);
                c.a=Mathf.Clamp01((1-r)*size*.5f);
                pixels[y*size+x]=c;
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }

        void Cylinder(in Fighter f,bool left,StatusPanel panel)
        {
            const int capacity=PlatformEffects.Magazine;
            const float cy=155;
            float cx=left?106:1494;
            float load=f.NeedsAmmo?Mathf.Clamp01(f.ResupplyTicks/(float)PlatformEffects.ReloadTime):0;
            float turn=Mathf.SmoothStep(0,360,load);
            // A spent chamber rolls out of the twelve o'clock position. During a
            // reload amber previews are dim until the game actually grants the rounds.
            if(panel.ShotFrames>0) turn+=Mathf.SmoothStep(0,360f/capacity,panel.ShotFrames/8f);
            if(!left) turn=-turn;
            Box(cx-47,cy-47,94,94,Color.white,-turn,drum);
            for(int i=0;i<capacity;i++)
            {
                float angle=(turn+(left?1:-1)*360f*i/capacity)*Mathf.Deg2Rad;
                float x=cx+Mathf.Sin(angle)*26, y=cy-Mathf.Cos(angle)*26;
                Box(x-13,y-13,26,26,Color.white,0,socket);
                float fill=i<f.Ammo?1:.68f*Mathf.Clamp01(load*(capacity-f.Ammo)-(i-f.Ammo));
                if(fill>0) Box(x-10,y-10,20,20,new Color(1,1,1,fill),0,shell);
            }
            Label(cx-14,cy-1,28,panel.Entries[(int)StatusKind.Ammo].Value,19,
                load>0?mint:f.Ammo>0?gold:red,bold:true);
            if((pointer-new Vector2(cx,cy)).sqrMagnitude<=47*47)
            {
                hovered=StatusKind.Ammo;
                hoverFirst=left;
            }
        }
    }
}
