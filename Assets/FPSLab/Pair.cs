using UnityEngine;

namespace Prototype.FPS
{
    // Geometry and timings for the input experiment. Replace with animated rigs in production.
    public sealed partial class Arena
    {
        sealed class Limb
        {
            public Transform root, palm, upper, lower, gaze;
            public Transform[] fingers;
        }
        Limb grasp, hunger;
        Fighter held, watched;
        float holdTime, closing, leftRest, rightRest, swipe, shove;
        bool waitRelease, introduced;
        float mimic, quiet, anticipation;
        int taken;
        bool predicted;
        Vector3 swipePoint;
        // Last three confirmed outcomes only. H human, L with grasp, P with hunger,
        // R hunger alone, D both alone, T reclaim. Nothing here issues combat commands.
        char latest, previous, older, pending, gesture;
        float pendingTime, reactionTime, restTime, forceBack;
        bool jealous, midClick;
        bool IsOpen(Fighter f) => f!=null && f.hp>0 && (f.stun>0 || f.counter>0);
        void Remember(char result)
        {
            older=previous; previous=latest; latest=result;
            if(result=='D' || result=='R') taken++;
            if(result=='T')
            {
                forceBack=jealous ? .25f : .11f;
                jealous=false;
                pending='T';
                pendingTime=8;
            }
            else if(previous==latest && older!=latest)
            {
                pending=result;
                pendingTime=8;
                if(result=='D') jealous=true;
            }
        }
        void Reaction(float dt,bool safe)
        {
            restTime-=dt; pendingTime-=dt; forceBack-=dt;
            if(pendingTime<=0) pending='-';
            if(!safe) { reactionTime=0; return; }
            reactionTime-=dt;
            if(quiet<.4f || reactionTime>0 || restTime>0 || mimic>0 || anticipation>0 ||
                pending=='-' || pendingTime<=0) return;
            gesture=pending;
            pending='-';
            restTime=12;
            reactionTime=1.15f;
        }

        Limb LimbProxy(bool left)
        {
            var a=new Limb();
            a.root=Group(left?"Grasp":"Hunger",Vector3.zero).transform;
            a.palm=new GameObject("Palm").transform;
            a.palm.SetParent(a.root,false);
            string baseInk=left?Ink:Chalk;
            a.upper=Shape("Upper",Vector3.zero,Vector3.one,baseInk,false,a.root,true).transform;
            a.lower=Shape("Lower",Vector3.zero,Vector3.one,baseInk,false,a.root,true).transform;
            Shape("Palm",Vector3.zero,left?V(.29f,.22f,.19f):V(.15f,.16f,.12f),baseInk,false,a.palm,true);
            a.gaze=Shape("Gaze",V(0,.018f,left?-.099f:-.062f),V(.059f,.025f,.02f),
                left?Ochre:Red,false,a.palm,true).transform;
            int n=left?4:7;
            a.fingers=new Transform[n];
            for(int i=0;i<n;i++)
            {
                float t=(float)i/(n-1)-.5f;
                a.fingers[i]=Shape("Digit",V(t*(left ? .24f:.14f),.1f,0),
                    left?V(.075f,.22f,.08f):V(.022f,.26f,.035f),
                    left?Ink:(i%2==0?Chalk:Rose),false,a.palm,true).transform;
            }
            return a;
        }
        void CreatePair() { grasp=LimbProxy(true); hunger=LimbProxy(false); }
        void ResetPair()
        {
            held=watched=null;
            waitRelease=introduced=jealous=midClick=false;
            pendingTime=reactionTime=restTime=forceBack=0;
            latest=previous=older=pending=gesture='-';
            mimic=quiet=anticipation=0;
            taken=0; predicted=false;
            holdTime=closing=leftRest=rightRest=swipe=shove=0;
            grasp.root.gameObject.SetActive(false);
            hunger.root.gameObject.SetActive(false);
        }
        void Drop()
        {
            held=null;
            closing=0;
            leftRest=.46f;
            runner.ClearToggle();
            waitRelease=runner.Grip;
        }
        bool Reachable(Fighter f,float range)
        {
            Vector3 p=f.Pos+Vector3.up*1.1f;
            return f.hp>0 && Vector3.Distance(p,runner.Sight.origin)<=range &&
                !Physics.Linecast(runner.Sight.origin,p,1,QueryTriggerInteraction.Ignore);
        }
        Fighter Focus(float range)
        {
            Fighter result=null;
            float best=-1;
            var ray=runner.Sight;
            foreach(var f in fighters)
            {
                if(!Reachable(f,range)) continue;
                var d=f.Pos+Vector3.up*1.22f-ray.origin;
                float dot=Vector3.Dot(ray.direction,d.normalized);
                if(dot<(d.magnitude<1.6f ? .32f:.76f)) continue;
                float score=dot-d.magnitude*.035f;
                if(score>best) { result=f; best=score; }
            }
            return result;
        }
        void TickPair(float dt)
        {
            leftRest-=dt; rightRest-=dt; swipe-=dt; shove-=dt;
            watched=Focus(5);
            if(!runner.Grip) waitRelease=false;
            if(held!=null)
            {
                holdTime-=dt;
                if(!Reachable(held,4.35f) || holdTime<=0 || (!runner.Grip && closing<=0))
                {
                    if(closing>0) finishBuffer=0;
                    Drop();
                }
            }
            if(runner.Grip && held==null && !waitRelease && leftRest<=0)
            {
                held=Focus(3.8f);
                if(held!=null) { holdTime=1.35f; held.wind=0; Sound(boom,.55f); }
            }
            if(held!=null)
            {
                // Gripping cancels the telegraph but never opens the victim.
                held.wind=0;
                var delta=Flat(runner.transform.position-held.Pos);
                if(delta.magnitude>1.3f)
                {
                    var shift=delta.normalized*Mathf.Min(dt*5,delta.magnitude-1.3f);
                    if(!Physics.Raycast(held.Pos+Vector3.up,delta.normalized,shift.magnitude+.38f,1))
                        Approach(held,shift);
                }
            }
            if(closing>0 && held!=null)
            {
                closing-=dt;
                if(!midClick && closing<=.2f) { midClick=true; Sound(tap,.75f); }
                if(closing<=.00001f)
                {
                    // A missed steal cannot silently select a different victim.
                    finishBuffer=0;
                    PairFinish(held,2);
                }
                return;
            }
            if(runner.Snap && rightRest<=0)
            {
                Fighter f=held??Focus(3.8f);
                if(f==null) return;
                swipePoint=f.Pos+Vector3.up*1.54f;
                swipe=.32f;
                rightRest=.74f;
                Sound(tap);
                if(f==held && IsOpen(f))
                {
                    closing=.4f;
                    midClick=false;
                    holdTime=Mathf.Max(.55f,holdTime);
                    // A buffered F from before R cannot reclaim automatically.
                    finishBuffer=0;
                }
                else if(IsOpen(f)) { PairFinish(f,1); finishBuffer=0; }
                else
                {
                    f.hungerOpen=f.stun=.95f;
                    f.wind=0;
                    f.hp=Mathf.Max(1,f.hp-1);
                    f.wait=1.1f;
                    Stain(f.Pos,.38f);
                }
            }
        }
        bool JoinGrab()
        {
            if(held==null || !Reachable(held,2.42f) || (closing<=0 && !IsOpen(held)))
                return false;
            finishBuffer=0;
            PairFinish(held,closing>0?3:0);
            return true;
        }
        // 0 hero + grasp, 1 hunger, 2 both limbs, 3 all three.
        void PairFinish(Fighter f,int mode)
        {
            if(f==null || f.hp<=0) return;
            f.hp=0; f.wind=0;
            var forward=Flat(runner.Sight.direction).normalized;
            var side=Vector3.Cross(Vector3.up,forward);
            for(int i=0;i<6;i++)
            {
                var sign=i%2==0?1:-1;
                Vector3 v=forward*5+Vector3.up*(i==1?4:1);
                if(mode==1) v=side*3+Vector3.up*(i==1?5:1);
                if(mode==2) v=side*(sign*5)+Vector3.up*2;
                if(mode==3) v=i==0?forward*8:side*(sign*6)+Vector3.up*(i==1?7:2);
                Break(f,i,v+Random.insideUnitSphere);
            }
            Stain(f.Pos,mode==3?2.1f:1.28f);
            Sound(boom);
            if(mode==0 || mode==3)
            {
                runner.Impact(.05f); runner.Carry(mode==3); swing=.29f;
                if(hitTimer>0) health=Mathf.Min(4,health+1);
                hitTimer=0;
            }
            Remember("LRDT"[mode]);
            if(mode==3) shove=.48f;
            if(f==held) Drop();
        }
        static void Segment(Transform t,Vector3 a,Vector3 b,float width)
        {
            Vector3 d=b-a;
            t.position=(a+b)*.5f;
            t.rotation=Quaternion.FromToRotation(Vector3.up,d.normalized);
            t.localScale=V(width,d.magnitude+.045f,width);
        }
        void PosePair(float dt)
        {
            if(!lit || latch<1.4f || runner.transform.position.z<4.02f)
            {
                grasp.root.gameObject.SetActive(false);
                hunger.root.gameObject.SetActive(false);
                return;
            }
            if(!introduced) { introduced=true; mimic=1.35f; }
            bool busy=runner.Grip || runner.Snap || runner.Finish || runner.Fire || runner.Melee ||
                held!=null || hurt>0 || puff>0 || swipe>0 || runner.Dodging || runner.RunningWall || runner.Sliding || swing>0;
            if(busy) mimic=0;
            bool safe=!busy && health>1 && runner.Velocity.sqrMagnitude<5;
            foreach(var f in fighters)
                if(f.hp>0 && (f.Pos-runner.transform.position).sqrMagnitude<36) safe=false;
            if(!safe) { quiet=anticipation=0; }
            else {
                quiet+=dt;
                if(taken>=3 && !predicted && quiet>.62f && restTime<=0 && reactionTime<=0 && mimic<=0) {
                    predicted=true;
                    anticipation=1.6f; restTime=12;
                    Sound(tap,.3f);
                }
            }
            Reaction(dt,safe);
            if(reactionTime>0)
            {
                float w=Mathf.Sin(Mathf.PI * reactionTime / 1.15f);
                if(gesture=='D') hand.transform.localPosition+=V(-.06f,.06f,.12f)*w;
                if(gesture=='T') hand.transform.localPosition+=V(-.08f,.1f,-.08f)*w;
            }
            mimic=Mathf.Max(0,mimic-dt);
            anticipation=Mathf.Max(0,anticipation-dt);
            if(anticipation>0)
            {
                float t=1.6f-anticipation;
                float human=Mathf.SmoothStep(0,1,(t-.52f)/.22f)*(1-Mathf.SmoothStep(0,1,(t-.94f)/.17f));
                hand.transform.localPosition+=V(-.05f,.085f,-.04f)*human;
            }
            Pose(grasp,true,dt);
            Pose(hunger,false,dt);
        }
        void Pose(Limb a,bool left,float dt)
        {
            var eye=runner.eye.transform;
            float sign=left?-1:1;
            float wave=Mathf.Sin(clock*(left?2.5f:8.1f));
            var origin=eye.TransformPoint(V(sign*.24f,-.41f,-.12f));
            var elbow=eye.TransformPoint(V(sign*.57f,-.27f,.26f));
            var dest=eye.TransformPoint(V(sign*(left ? .55f:.51f),-.22f+wave*.014f,.57f));
            bool active=left?held!=null:closing>0||swipe>0;
            if(left && held!=null) dest=held.Pos+V(-.27f,1.14f,0);
            if(!left && active) dest=closing>0 && held!=null?held.Pos+V(.24f,1.55f,0):swipePoint;
            bool glance=!active && clock%5.6f<.64f;
            if(glance) dest+=eye.right*(-sign*.076f);
            if(shove>0) dest+=eye.right*sign*.15f;
            float mimicWeight=0;
            bool hungry=health==1 && !active && held==null && swing<=0 && !runner.Dodging && !runner.RunningWall && !runner.Sliding;
            float rivalry=0;
            if(reactionTime>0 && !active)
            {
                rivalry=Mathf.Sin(Mathf.PI * reactionTime / 1.15f);
                // Small silhouettes on the sides only. Replace with authored gestures.
                if(gesture=='H' && left) dest+=eye.up*.10f*rivalry;
                if(gesture=='R' && left) dest+=eye.right*.15f*rivalry;
                if((gesture=='P'||gesture=='L') && !left) dest-=eye.right*.14f*rivalry;
                if(gesture=='D') dest+=(-eye.right*sign*.12f-eye.up*.065f)*rivalry;
                if(gesture=='T') dest+=eye.right*sign*.11f*rivalry;
            }
            if(forceBack>0 && !active) dest+=eye.right*sign*.09f*(forceBack/.25f);
            if(!active && left && (mimic>0 || anticipation>0))
            {
                float t=anticipation>0?1.6f-anticipation:1.35f-mimic;
                float delay=anticipation>0?0:.32f;
                mimicWeight=Mathf.SmoothStep(0,1,(t-delay)/.21f)*
                    Mathf.SmoothStep(0,1,(anticipation>0?anticipation:mimic)/.2f);
                dest=Vector3.Lerp(dest,eye.TransformPoint(V(-.35f,-.12f,.52f)),mimicWeight);
            }
            if(hungry)
                dest=eye.TransformPoint(left?V(-.39f,-.28f,.49f):V(.39f,-.23f,.45f));
            if(!a.root.gameObject.activeSelf)
            {
                a.root.gameObject.SetActive(true);
                a.palm.position=dest;
            }
            a.palm.position=Vector3.Lerp(a.palm.position,dest,1-Mathf.Exp(-dt*(active?32:17)));
            float tilt=glance?-sign*31:wave*5;
            tilt+=sign*mimicWeight*55;
            if(hungry || anticipation>0) tilt=-sign*35;
            if(!left && held!=null && !active) tilt=-32;
            a.palm.rotation=eye.rotation*Quaternion.Euler(active?65:18,tilt,sign*(active?55:22));
            var bend=Vector3.Lerp(elbow,(origin+a.palm.position)*.5f+eye.right*sign*.25f,active ? .86f:0);
            Segment(a.upper,origin,bend,left ? .17f:.072f);
            Segment(a.lower,bend,a.palm.position,left ? .15f:.055f);
            float focus=watched!=null && !active?-sign*.02f:0;
            float blinkPhase=clock%3.73f;
            a.gaze.localScale=V(.059f,blinkPhase<.105f ? .002f:.025f,.02f);
            if(hungry || anticipation>0) focus=-sign*.021f;
            a.gaze.localPosition=V(focus,.018f,left?-.099f:-.062f);
            for(int i=0;i<a.fingers.Length;i++)
            {
                float u=(float)i/(a.fingers.Length-1)-.5f;
                float closed=(left?leftRest:rightRest)>0&&!active?82:0;
                if(left && i>=2) closed=Mathf.Max(closed,mimicWeight*86);
                if(left && gesture=='H') closed=Mathf.Max(closed,rivalry*92);
                if(!left && closing>0) closed=Mathf.Clamp01(1-closing/.4f)*80;
                a.fingers[i].localRotation=Quaternion.Euler(active&&closing<=0?65:closed+wave*8,0,-u*(left?27:90+wave*24)*(closing>0&&!left?closing/.4f:1));
            }
        }
    }
}
