using System.Collections.Generic;
using Duel.Core;
using UnityEngine;

namespace Duel.View
{
    public sealed partial class Stage
    {
        readonly Dictionary<Sprite,Vector2> grips=new Dictionary<Sprite,Vector2>();
        readonly Dictionary<Sprite,Vector2> eyes=new Dictionary<Sprite,Vector2>();
        readonly LinkLight[] linkCues={new LinkLight(),new LinkLight()};
        sealed class LinkLight
        {
            public SpriteRenderer blade,accent;
            public int ticks;
            public Skill next;
            public void Clear()
            {
                ticks=0;
                blade.enabled=accent.enabled=false;
            }
        }

        void SetupLinkCues()
        {
            foreach(var cue in linkCues)
            {
                cue.blade=Renderer("Blade light",18);
                cue.accent=Renderer("Opening accent",19);
                cue.Clear();
            }

            // Atlas poses have their own pivot, unrelated to the normal form's grip.
            void BloodGrip(string key,int x,int y)
            {
                var art=EgoSprite("ego-"+key);
                grips[art]=(new Vector2(x,art.rect.height-y)-art.pivot)*(BodyScale/art.pixelsPerUnit);
            }
            BloodGrip("lunge",481,84);
            BloodGrip("jab-b",454,127);
            BloodGrip("jab",440,126);
            BloodGrip("press",454,125);
            BloodGrip("pierce",454,125);
            BloodGrip("point",440,126);
            BloodGrip("high",280,171);
            BloodGrip("back",145,209);
            BloodGrip("dive",439,370);
            BloodGrip("sink",311,350);
            BloodGrip("edge",124,202);
            BloodGrip("lift",124,202);
            BloodGrip("run",304,229);
        }

        static Vector2 Pin(in Fighter actor,PoseSample pose,Vector2 local)
        {
            if(pose.flip)local.x=-local.x;
            return local+new Vector2(actor.X,actor.Y);
        }

        void LinkCue(int index,in Fighter actor,in Fighter target,Skill link)
        {
            const int life=9;
            var cue=linkCues[index];
            cue.blade.enabled=cue.accent.enabled=false;
            if(actor.IsNinja || actor.IsRien || !actor.Attacking || actor.Transforming) { cue.ticks=0; return; }
            if(link!=Skill.None)
            {
                cue.next=link;
                cue.ticks=life;
            }
            // Keep the accepted tap distinct from an automatic held follow-up.
            // A cancelled link must not linger on an afterimage or the next move.
            if(cue.ticks>0 && !(actor.Chasing && actor.Skill==cue.next && !actor.Spent)
                && Fight.QueuedLink(actor,target)!=cue.next)cue.ticks=0;
            bool manual=cue.ticks>0;
            if(!manual && (actor.Chasing || actor.Spent || actor.Age>=actor.Move.Wind))return;
            var pose=snapshots[index];
            bool val=actor.Kit.Rig==0;
            if(!grips.TryGetValue(pose.sprite,out var local))local=new Vector2(35*(val?-1:1),Height*.45f);
            Vector2 grip=Pin(actor,pose,local);
            int duration=manual?life:actor.Move.Wind;
            int age=manual?life-cue.ticks:actor.Age;
            if(manual)cue.ticks--;
            float t=age/(float)duration;
            float alpha=1-Mathf.SmoothStep(0,1,(t-.58f)/.42f);
            int dir=actor.Face;
            cue.blade.flipX=cue.accent.flipX=dir<0;
            if(val)
            {
                // Cut 885121: the eye leads the scabbard by 5 of 15 source frames.
                // A confirmed input lights both immediately, even inside hit-stop.
                float angle=0;
                if(eyes.TryGetValue(pose.sprite,out var eye))
                {
                    var point=Pin(actor,pose,eye);
                    cue.accent.sprite=clips["eye"][2+(int)(t*7)];
                    Place(cue.accent,point.x,point.y,Height*2.88f,Height*.35f,0,new Color(1,.56f,.55f,alpha));
                    // On the rising pose the hand and eye are nearly level. Keep
                    // the gold streak along the blade rather than over the face.
                    if(Mathf.Abs(point.y-grip.y)<Height*.065f)angle=dir*78;
                    else if(manual)angle=point.x>grip.x?-10:10;
                }
                int lead=manual?0:duration/3;
                if(age<lead || (!manual && actor.Skill==Skill.Hare))return;
                float bladeTime=(age-lead)/(float)(duration-lead);
                cue.blade.sprite=clips["sheath"][(int)(Mathf.Pow(bladeTime,1.3f)*9)];
                float gain=manual?1.26f:1.08f;
                Place(cue.blade,grip.x,grip.y,Height*2.07f*gain,Height*.37f*gain,
                    angle,new Color(1,.94f,.69f,alpha));
            }
            else if(actor.BloodBloom)
            {
                // Reuse the charged blood blade's glint, keeping its atlas aspect ratio.
                var art=cue.blade.sprite=EgoSprite("ego-pinhole",(int)(t*10));
                float width=(manual?1.46f:1.08f)*Height*art.pixelsPerUnit;
                Place(cue.blade,grip.x,grip.y,width,width*art.rect.height/art.rect.width,
                    -4*dir,new Color(1,1,1,alpha));
            }
            else
            {
                // Scorch 885402. The bright centre of the heat sprite lies at 74% of its width.
                float width=Height*(manual?1.14f:.82f);
                cue.blade.sprite=clips["heat"][(int)(t*9)];
                Place(cue.blade,grip.x-dir*.216f*width,grip.y+.105f*width,
                    width,width*.57f,-26*dir,new Color(1,1,1,alpha*(manual?1:.8f)));
                cue.accent.sprite=clips["spark"][1+(int)(t*10)];
                Place(cue.accent,grip.x,grip.y,width*1.13f,width*.72f,-26*dir,new Color(1,1,1,alpha));
            }
        }
    }
}
