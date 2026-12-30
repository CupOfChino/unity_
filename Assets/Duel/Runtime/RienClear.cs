using System;
using UnityEngine;

namespace Duel.View
{
    public static partial class RienArt
    {
        // Partner's RienDisplay dot matrix. Reuse one point-filtered readout per
        // seat, with a deterministic scramble keyed to the level and replay tick.
        static readonly Texture2D[] readouts=new Texture2D[2];
        static readonly int[] readoutKey={-1,-1};
        static readonly Color32[] signPixels=new Color32[176*40];

        internal static Texture2D ClearSign(int seat,int level,int phase)
        {
            var tex=readouts[seat];
            if(!tex)
            {
                tex=readouts[seat]=new Texture2D(176,40,TextureFormat.RGBA32,false)
                    {name="Rien CLEAR",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                generated.Add(tex);
                readoutKey[seat]=-1;
            }
            int key=level*23+phase;
            if(key==readoutKey[seat])return tex;
            Raster(level*73+seat,phase,signPixels);
            tex.SetPixels32(signPixels);
            tex.Apply(false);
            readoutKey[seat]=key;
            return tex;
        }

        const string Codebook="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ*+-_!?/#%=:."+Lowercase;
        const string Lowercase="acensuvxz";
        static readonly ulong[] Glyphs={
            0x0E11131519110EUL,0x040C040404040EUL,0x0E11010204081FUL,0x1E01010E01011EUL,0x02060A121F0202UL,
            0x1F101E0101110EUL,0x0608101E11110EUL,0x1F010204080808UL,0x0E11110E11110EUL,0x0E11110F01020CUL,
            0x0E11111F111111UL,0x1E11111E11111EUL,0x0F10101010100FUL,0x1E11111111111EUL,0x1F10101E10101FUL,
            0x1F10101E101010UL,0x0F10101711110FUL,0x1111111F111111UL,0x0E04040404040EUL,0x0702020202120CUL,
            0x11121418141211UL,0x1010101010101FUL,0x111B1515111111UL,0x11191513111111UL,0x0E11111111110EUL,
            0x1E11111E101010UL,0x0E11111115120DUL,0x1E11111E141211UL,0x0F10100E01011EUL,0x1F040404040404UL,
            0x1111111111110EUL,0x11111111110A04UL,0x1111111515150AUL,0x11110A040A1111UL,0x11110A04040404UL,0x1F01020408101FUL,
            0x0004150E150400UL,0x0004041F040400UL,0x0000001F000000UL,0x0000000000001FUL,0x04040404040004UL,0x0E110102040004UL,
            0x01010204081010UL,0x0A0A1F0A1F0A0AUL,0x19190204081313UL,0x00001F001F0000UL,0x00040000000400UL,0x00000000000004UL,
            0x00000E010F110FUL,0x00000F1010100FUL,0x00000E111F100EUL,
            0x00001E11111111UL,0x00000F100E011EUL,0x0000111111110FUL,
            0x00001111110A04UL,0x0000110A040A11UL,0x00001F0204081FUL
        };

        static void Raster(int seed,int phase,Color32[] pixels)
        {
            const int w=176, height=40;
            for(int k=0;k<pixels.Length;k++)pixels[k]=new Color32(10,20,34,126);
            for(int i=0;i<7;i++){
                int glyph=phase>=10+i*2 ? Codebook.IndexOf("_CLEAR_"[i]) :
                    new System.Random(seed*127+37*i+phase*547).Next(Codebook.Length);
                for(int row=0;row<7;row++){
                    int bits=(int)(Glyphs[glyph]>>(8*(6-row)))&255;
                    for(int col=0;col<5;col++)if((bits&(16>>col))!=0){
                        int cx=6+i*24+col*4,cy=height-10-row*4;
                        for(int dy=-4;dy<=7;dy++)for(int dx=-4;dx<=7;dx++){
                            int at=(cy+dy)*w+cx+dx;
                            int u=Math.Max(0,Math.Max(-dx,dx-3)),v=Math.Max(0,Math.Max(-dy,dy-3));
                            int d=u*u+v*v;
                            if(d==0)pixels[at]=new Color32(171,246,255,255);
                            else if(d<=16){
                                int a=162-9*d;
                                if(a>pixels[at].b)pixels[at]=new Color32(20,(byte)(a*.52f),(byte)a,(byte)(126+a*.50f));
                            }
                        }
                    }
                }
            }
        }
    }
}
