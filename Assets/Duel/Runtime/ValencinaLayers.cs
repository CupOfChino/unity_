using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Duel.View
{
    // Read the mod's VSL1 frame rectangles without changing its transparency or anchor system.
    sealed class ValencinaLayers
    {
        internal struct Frame
        {
            public float X,Y,Width,Height;
            public int Offset,Length;
            public Sprite Art;
        }
        internal struct Track
        {
            public int Layer,Group;
            public float Start,Duration,Scale,Pivot;
        }
        readonly Frame[][] layers;
        readonly Dictionary<int,Track[]> skills=new Dictionary<int,Track[]>();
        public Track[] Tracks(int skill) => skills[skill];
        public Frame[] Frames(int layer) => layers[layer];

        static int Count(BinaryReader r,int limit)
        {
            int n=r.ReadInt32();
            if(n<0 || n>limit) throw new InvalidDataException("Bad VSL1 count");
            return n;
        }
        public ValencinaLayers()
        {
            var asset=Resources.Load<TextAsset>("Duel/slashes");
            using var stream=new MemoryStream(asset.bytes,false);
            using var r=new BinaryReader(stream);
            if(r.ReadUInt32()!=0x314c5356) throw new InvalidDataException("Expected VSL1");
            layers=new Frame[Count(r,64)][];
            for(int i=0;i<layers.Length;i++)
            {
                var frames=layers[i]=new Frame[Count(r,240)];
                for(int j=0;j<frames.Length;j++)
                    frames[j]=new Frame { X=r.ReadSingle(),Y=r.ReadSingle(),
                        Width=r.ReadSingle(),Height=r.ReadSingle(),Offset=r.ReadInt32(),Length=Count(r,4194304) };
            }
            var used=new HashSet<int>();
            for(int n=Count(r,64);n>0;n--)
            {
                int id=r.ReadInt32();
                var tracks=new Track[Count(r,256)];
                bool include=id==885121 || id==885124 || id==885125 || id==885128;
                for(int j=0;j<tracks.Length;j++)
                {
                    tracks[j]=new Track { Layer=Count(r,layers.Length-1), Group=Count(r,2),
                        Start=r.ReadSingle(),Duration=r.ReadSingle(),Scale=r.ReadSingle(),Pivot=r.ReadSingle() };
                    if(include) used.Add(tracks[j].Layer);
                }
                if(include) skills.Add(id,tracks);
            }
            // Preload the ten shared layers in these four moves before the first exchange.
            long start=stream.Position;
            foreach(int layer in used)
            {
                var frames=layers[layer];
                for(int j=0;j<frames.Length;j++)
                {
                    ref Frame f=ref frames[j];
                    if(f.Length==0)continue;
                    stream.Position=start+f.Offset;
                    var tex=new Texture2D(2,2,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                    if(!tex.LoadImage(r.ReadBytes(f.Length),true)) throw new InvalidDataException("Bad VSL1 frame");
                    f.Art=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
                }
            }
        }
    }
}
