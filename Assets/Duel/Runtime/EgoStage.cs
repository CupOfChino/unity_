using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        // Source coordinate units. The authored stage uses 148 units for a 474 px body.
        const float EgoUnit=Height/148;
        sealed class EgoView
        {
            public readonly List<SpriteRenderer> layers=new List<SpriteRenderer>();
            public int used, mirror, settle;
            public float hitX,hitHeight;
            public bool stoppedRun,landed;
            public void Clear()
            {
                for(int n=0;n<used;n++)layers[n].enabled=false;
                used=0;
            }
        }
        readonly EgoView[] egoViews={new EgoView(),new EgoView()};

        void ClearEgo()
        {
            foreach(var view in egoViews)
            {
                view.Clear();
                view.landed=false;
                view.mirror=view.settle=0;
            }
        }

        SpriteRenderer EgoRenderer(EgoView view,int order)
        {
            if(view.used==view.layers.Count)view.layers.Add(Renderer("Blood baptism",order));
            var r=view.layers[view.used++];
            r.sortingOrder=order;
            r.enabled=true;
            r.flipX=r.flipY=false;
            r.color=Color.white;
            return r;
        }

        // Capture the attack axis once. Swapping sides must never invert a flying crescent
        // or drag the entire blood sea along with a victim launched at the wall.
        void TrackEgo(int side,Fighter f,Fighter other,Fighter prior)
        {
            var view=egoViews[side];
            if(!f.Transformed)return;
            if(f.Mode!=Motion.Idle || f.Airborne || f.JumpStart>0)view.settle=0;
            else if(prior.Mode==Motion.Walk && prior.Stride>0)
            {
                view.settle=1;
                view.stoppedRun=prior.Running;
            }
            else if(view.settle>0 && f.Age!=prior.Age)view.settle++;
            if(!f.Attacking || !egoParts.TryGetValue(f.Skill,out var part))
            {
                view.mirror=0;
                return;
            }
            if(!prior.Attacking || f.Skill!=prior.Skill || f.Age<prior.Age || view.mirror==0)
            {
                view.landed=false;
                view.mirror=f.Face*part.face;
            }
            if(f.Confirm && !view.landed)
            {
                view.landed=true;
                view.hitX=other.X;
                view.hitHeight=other.Y;
            }
        }

        void DrawEgo(int side,Match match,Fighter f,Fighter other)
        {
            var view=egoViews[side];
            view.Clear();
            DrawReadiness(view,match,f,other.X,body[side]);
            if(match.Intro==0)DrawBlind(view,marks[side],f);
            if(!f.Transformed && !f.Transforming)return;
            var actor=body[side];
            bool intro=match.Intro>0 && match.IntroSide==(side==0?1:-1);
            float progress=intro?1-match.Intro/(float)f.Kit.Ultimate.Intro:0;
            if(f.Transforming)
            {
                float instant=baptism.duration*progress;
                actor.sprite=baptism.Body(instant);
                actor.flipX=f.Face<0;
                actor.sortingOrder=12;
                DrawLayers(view,baptism,instant,baptism.duration,0,f,f.Face,f.X,f.Y,true);
                return;
            }
            if(!f.Attacking || !egoParts.TryGetValue(f.Skill,out var part))
            {
                if(actor.sprite!=EgoSprite("torso"))return;
                if(view.settle>0 && view.settle<=6)
                {
                    string ending=view.stoppedRun?"run_end":"walk_end";
                    actor.sprite=EgoSprite(ending,(view.settle-1)*(egoClips[ending].count-1)/5);
                    return;
                }
                // Torso and animated cloth share a foot anchor. Only stationary poses
                // need this overlay; running frames already contain the moving mantle.
                float seconds=match.Frame/(float)Fight.Rate;
                float phase=Mathf.Repeat(seconds/2.8f,1f);
                float breath=Mathf.SmoothStep(0,.019f,phase<.42f?phase/.42f:(1-phase)/.58f);
                actor.transform.localScale=new Vector3(1,1+breath,1)*BodyScale;
                var mantle=egoClips["mantle"];
                var cape=EgoRenderer(view,actor.sortingOrder+1);
                cape.sprite=EgoSprite("mantle",(int)(seconds*mantle.fps)%mantle.count);
                cape.flipX=actor.flipX;
                cape.color=actor.color;
                cape.transform.SetPositionAndRotation(actor.transform.position,actor.transform.rotation);
                cape.transform.localScale=actor.transform.localScale*(352f/192f);
                return;
            }

            float frame=intro?13*progress:part.Sample(f);
            if(intro)actor.sprite=part.board.Body(frame);
            // Let spent layers fade out even if the player declines the next input.
            if(part.end<part.board.duration && f.Age>f.Move.Wind+6)
                frame+=f.Age-f.Move.Wind-6;
            int direction=intro || view.mirror==0 ? f.Face*part.face : view.mirror;
            float reach=Mathf.Min(f.Move.Reach,360);
            float distance=(other.X-f.X)*f.Face;
            float targetX=f.X+f.Face*Mathf.Clamp(distance,0,reach+96);
            float targetY=f.Y;
            if(!intro && f.Confirm && view.landed)
            {
                targetX=view.hitX;
                targetY=view.hitHeight;
            }
            if(f.Skill==Skill.BloodDash && frame>=10 && frame<16 && distance>0 && distance<725)
            {
                // The two preparatory cuts are projections only. Keep the real hurtbox
                // readable and never let a purely visual pass count as a dodge.
                var image=EgoRenderer(view,4);
                image.sprite=actor.sprite;
                image.flipX=!actor.flipX;
                float x=Mathf.Clamp(other.X+f.Face*206,Fight.Left,Fight.Right);
                image.transform.SetPositionAndRotation(new Vector3(x,900-Floor+f.Y,0),Quaternion.identity);
                image.transform.localScale=actor.transform.localScale;
                image.color=new Color(1,.74f,.76f,.91f);
                actor.color=new Color(1,.39f,.35f,.51f);
            }
            DrawLayers(view,part.board,frame,part.end,part.hit,f,direction,targetX,targetY,false);
        }

        void DrawLayers(EgoView view,EgoBoard board,float frame,int end,int hit,Fighter f,
                        int dir,float targetX,float targetY,bool ritual)
        {
            // Keep the authored feet, opponent and stage origins distinct. Left/right in
            // the source mean attacker/defender, independent of world-space player side.
            float origin=ritual?f.X:targetX-96*dir*EgoUnit;
            int back=-100,front=ritual?14:5;
            foreach(var l in board.layers)
            {
                if(l.start>=end)continue;
                float dt=frame-l.start;
                if(dt<0 || dt>=l.duration)continue;
                bool impact=l.side=="right";
                bool needle=board.id==887408 && l.start>=23 && l.start<=52;
                if(impact && !needle && (!f.Confirm || Mathf.Abs(l.start-hit)>2))continue;
                var c=l.clip;
                int index=Mathf.Min(c.count-1,(int)(dt*c.fps*l.playbackRate/30f));
                var art=egoFrames[c.first+index];
                float t=l.motionTime>0?Mathf.SmoothStep(0,1,dt/l.motionTime):0;
                float x=impact?targetX:l.side=="left"?f.X:origin;
                float y=impact || l.side=="left"?0:-17*EgoUnit;
                // The mod locks the duelists in a fixed tableau while the blood gathers.
                // In real time the first strike separates them. Re-anchor the ball and
                // crossed threads to the sword tip (660,76), foot (200,448), then root
                // the erupting thorns at the opponent's actual landing point.
                bool tether=board.id==887407 && !impact && l.start>=42 && l.start<139;
                if(tether)x=f.X-dir*(460*BodyScale-90*EgoUnit);
                else if(board.id==887407 && !impact && l.start>=139)x=targetX+dir*157*EgoUnit;
                x+=(l.x+l.travelX*t)*dir*EgoUnit;
                y+=(l.y+l.travelY*t)*EgoUnit;
                if(tether)y*=372*BodyScale/(137*EgoUnit);
                // Elevation is a world offset, independent of the local tether scale.
                y+=impact?targetY:f.Y;
                float scale=l.size*EgoUnit*art.pixelsPerUnit/Mathf.Max(art.rect.width,art.rect.height);
                bool veil=l.name=="ego-veil" || l.name=="baptism-dusk" || l.name=="baptism-lighten";
                if(veil)
                {
                    // The side view is wider than the original storyboard canvas.
                    x=cam.transform.position.x;
                    y=cam.transform.position.y-900+Floor;
                    scale=Mathf.Max(scale,cam.orthographicSize*3.6f*art.pixelsPerUnit/(art.rect.width*l.scaleX));
                }
                var r=EgoRenderer(view,veil?-125:l.behind?back++:front++);
                r.sprite=art;
                r.flipX=(dir<0)!=l.flipX;
                r.flipY=l.flipY;
                r.color=new Color(1,1,1,l.opacity);
                r.transform.SetPositionAndRotation(new Vector3(x,900-Floor+y,0),
                    Quaternion.Euler(0,0,dir*(l.angle+l.turn*t)));
                r.transform.localScale=new Vector3(scale*l.scaleX,scale*l.scaleY,1);
            }
        }
    }
}
