using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        readonly Dictionary<Sprite,Vector2> grips=new Dictionary<Sprite,Vector2>();
        readonly LinkLight[] linkCues={new LinkLight(),new LinkLight()};
        sealed class LinkLight
        {
            public SpriteRenderer core,near,far;
            public int ticks,face;
            public float x,y;
            public Skill next;
            public void Clear()
            {
                ticks=0;
                core.enabled=near.enabled=far.enabled=false;
            }
        }

        // A narrow white glint with a cool edge stays distinct from both
        // fighters' warm hit sparks. Share one texture and six renderers.
        void SetupLinkCues()
        {
            const int size=160;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=Mathf.Abs((x+.5f)*2/size-1),v=Mathf.Abs((y+.5f)*2/size-1);
                float radius=Mathf.Sqrt(u*u+v*v);
                float spike=Mathf.Max(u,v)+Mathf.Min(u,v)*(4+radius*32);
                float light=Mathf.Clamp01((1-spike)*4);
                float glow=Mathf.Exp(-radius*5);
                Color tint=Color.Lerp(new Color(.035f,.88f,1),Color.white,Mathf.Clamp01(light*1.2f-radius*.86f));
                tint.a=Mathf.Clamp01(light+glow*1.45f);
                tex.SetPixel(x,y,tint);
            }
            tex.Apply(false,true);
            var art=Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            foreach(var cue in linkCues)
            {
                cue.core=Renderer("Link glint",19);
                cue.near=Renderer("Link ray",18);
                cue.far=Renderer("Link ray",18);
                cue.core.sprite=cue.near.sprite=cue.far.sprite=art;
                cue.Clear();
            }
        }

        void LinkCue(int index,in Fighter actor,in Fighter target,Skill link)
        {
            const int life=10;
            var cue=linkCues[index];
            if(link!=Skill.None)
            {
                // Pin the flash to the pose at the press, including a mirrored
                // sweep. New costumes can omit the grip and use the belt line.
                var pose=snapshots[index];
                if(grips.TryGetValue(pose.sprite,out var grip))
                {
                    if(pose.flip)grip.x=-grip.x;
                }
                else grip=new Vector2(35*actor.Face,Height*.45f);
                cue.x=actor.X+grip.x;
                cue.y=actor.Drift.Height+grip.y;
                cue.face=actor.Face;
                cue.next=link;
                cue.ticks=life;
            }
            if(cue.ticks==0)return;
            bool started=actor.Chasing && actor.Skill==cue.next && !actor.Spent;
            if(!actor.Attacking || !started && Fight.QueuedLink(actor,target)!=cue.next)
            {
                cue.Clear();
                return;
            }

            // Fold two slivers into the hilt, then let the highlight trail off
            // in place as the fighter leaves it behind on the next attack.
            float t=1-(cue.ticks-1f)/(life-1);
            float gather=Mathf.Clamp01(1-t*1.75f);
            float alpha=1-Mathf.SmoothStep(0,1,(t-.36f)/.64f);
            float span=1+.38f*Mathf.Sin(t*Mathf.PI)-t*.56f;
            Place(cue.core,cue.x,cue.y,198*span,134*span,cue.face*10,new Color(1,1,1,alpha));
            float dx=cue.face*124*gather*gather,dy=52*gather*gather;
            var edge=new Color(.44f,1,1,gather);
            Place(cue.near,cue.x-dx,cue.y-dy,113,36,23*cue.face,edge);
            Place(cue.far,cue.x+dx,cue.y+dy,113,36,23*cue.face,edge);
            if(--cue.ticks==0)cue.Clear();
        }
    }
}
