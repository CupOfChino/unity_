using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // Two reusable meshes. Store the outgoing attack pose, including its pivot and
        // facing. Every triangular fragment keeps the source UVs and its own trajectory.
        sealed class SplitPose
        {
            const int Columns=7, Rows=8, Count=Columns*Rows*6;
            readonly Mesh mesh;
            readonly MeshRenderer view;
            readonly Material material;
            readonly Vector3[] points=new Vector3[Count];
            readonly Vector2[] uv=new Vector2[Count];
            readonly List<Vector4> motion=new List<Vector4>(Count), shard=new List<Vector4>(Count);
            readonly Vector2[,] grid=new Vector2[Columns+1,Rows+1];
            int tick, index;
            bool split;
            public float X, Y;

            public SplitPose(Transform root,Shader shader)
            {
                var obj=new GameObject("Fleeting pose");
                obj.transform.SetParent(root,false);
                mesh=new Mesh {name="Echo fragments"};
                mesh.MarkDynamic();
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                view=obj.AddComponent<MeshRenderer>();
                material=new Material(shader);
                view.sharedMaterial=material;
                view.enabled=false;
                var triangles=new int[Count];
                for(int i=0;i<Count;i++)triangles[i]=i;
                mesh.vertices=points;
                mesh.triangles=triangles;
            }
            public void Reset() { view.enabled=false; split=false; }

            public void Capture(Fighter f,Sprite sprite,bool flip,Color tint)
            {
                if(sprite==null) { Reset(); return; }
                X=f.X; Y=f.Y;
                view.transform.localPosition=new Vector3(X,900-Floor+Y,0);
                view.transform.localRotation=Quaternion.Euler(0,0,Lean(f));
                material.mainTexture=sprite.texture;
                var area=sprite.rect;
                var pivot=sprite.pivot;
                float unit=BodyScale/sprite.pixelsPerUnit;
                float texWidth=sprite.texture.width,texHeight=sprite.texture.height;
                material.SetColor("_Tint",tint);
                var rng=new System.Random(457);
                float Next()=>(float)rng.NextDouble();
                for(int x=0;x<=Columns;x++)
                for(int y=0;y<=Rows;y++)
                    grid[x,y]=new Vector2((x+(x==0 || x==Columns?0:(Next()-.5f)*.59f))/Columns,
                        (y+(y==0 || y==Rows?0:(Next()-.5f)*.59f))/Rows);
                Vector2 Pixel(Vector2 tex)
                {
                    var p=Vector2.Scale(area.size,tex)-pivot;
                    if(flip)p.x=-p.x;
                    return p*unit;
                }
                void Triangle(Vector2 a,Vector2 b,Vector2 c)
                {
                    Vector2 center=Pixel((a+b+c)/3);
                    float side=center.y-146-center.x*.38f*f.Face>=0?1:-1;
                    var velocity=new Vector4(center.x,center.y,
                        center.x*.56f-f.Face*(60+Next()*244)+(Next()-.5f)*118,
                        85+side*(65+Next()*165)+Next()*145);
                    float spin=(Next()-.5f)*10;
                    for(int n=0;n<3;n++)
                    {
                        var tex=n==0?a:n==1?b:c;
                        // The rendered frame may occupy one tile in a large atlas.
                        uv[index]=new Vector2((area.x+tex.x*area.width)/texWidth,(area.y+tex.y*area.height)/texHeight);
                        points[index++]=Pixel(tex);
                        motion.Add(velocity);
                        shard.Add(new Vector4(n==0?1:0,n==1?1:0,spin,0));
                    }
                }
                index=0; motion.Clear(); shard.Clear();
                for(int x=0;x<Columns;x++)
                for(int y=0;y<Rows;y++)
                {
                    var a=grid[x,y]; var b=grid[x+1,y]; var c=grid[x+1,y+1]; var d=grid[x,y+1];
                    if(Next()<.5f) { Triangle(a,b,c); Triangle(a,c,d); }
                    else { Triangle(a,b,d); Triangle(b,c,d); }
                }
                mesh.vertices=points;
                mesh.uv=uv;
                mesh.SetUVs(1,motion); mesh.SetUVs(2,shard);
                mesh.bounds=new Bounds(Vector3.zero,new Vector3(2300,1700,10));
                tick=0; split=false;
                view.enabled=true;
                view.sortingOrder=-1;
                material.SetFloat("_Burst",0);
                material.SetFloat("_Fade",.84f);
            }
            public void Tick(bool strike)
            {
                if(!view.enabled)return;
                if(strike)
                {
                    split=true; tick=0; view.sortingOrder=11;
                }
                if(split)
                {
                    float t=tick<3?.009f:(tick-2)/22f;
                    material.SetFloat("_Burst",t);
                    material.SetFloat("_Fade",Mathf.Clamp01((1-t)*1.82f));
                }
                else material.SetFloat("_Fade",.84f*Mathf.Clamp01((21-tick)/10f));
                if(++tick>=(split?24:21)) Reset();
            }
        }

        readonly SplitPose[] doubles=new SplitPose[2];
        void SetupEchoes()
        {
            var shader=Resources.Load<Shader>("Duel/SplitEcho");
            doubles[0]=new SplitPose(parent,shader);
            doubles[1]=new SplitPose(parent,shader);
        }
        readonly bool[] escaping=new bool[2];
        // Break the victim's old pose, then bring the real body back in two pulses.
        // The attacker's simultaneous pushback does not spend their escape.
        static float EscapeOpacity(int age)
        {
            float t=Mathf.Clamp01(age/15f);
            return Mathf.Lerp(.37f,1,t)+.43f*(1-t)*Mathf.Pow(Mathf.Sin(t*Mathf.PI*2),2);
        }
        void BreakableEcho(int side,Fighter f,Fighter prior,bool perfect,bool escape)
        {
            var echo=doubles[side];
            if(f.Mode!=Motion.Escape)escaping[side]=false;
            if(escape)escaping[side]=true;
            if(escape || f.Mode==Motion.Evade && prior.Mode!=Motion.Evade)
            {
                var pose=snapshots[side];
                echo.Capture(prior,pose.sprite??ResolvePose(f,"idle"),pose.sprite==null?Mirrored(prior):pose.flip,TraceTint(side,prior));
            }
            echo.Tick(perfect || escape);
            if(!perfect)return;
            float x=echo.X,y=echo.Y+152;
            int direction=f.Direction;
            Color accent=TraceTint(side,f);
            Spawn("streak",x,y,-direction,1180,13,20*direction,.94f,11,tint:accent);
            Spawn("streak",x,y,direction,820,12,20*direction,.72f,14,2,tint:accent);
            Spawn("spark",x,y,-direction,484,10,22*direction,.73f,14,tint:accent);
            if(!f.Airborne)Spawn("dust",x,echo.Y+38,-direction,425,-2,0,.83f,18,2,tint:accent);
        }
    }
}
