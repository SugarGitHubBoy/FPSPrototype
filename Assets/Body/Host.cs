using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Pigment;
using static Body.Sculpt;
namespace Body {
    public sealed class Host {
        readonly Pool g;
        readonly Maw maw;
        float armed;
        readonly Vapour vapor;
        public void Dispose()=>vapor.Dispose();
        readonly Figure man;
        readonly Palm left,right,grip;
        readonly Transform root,fan,gaze,pupil,mouth,ember,smoke,heart,wound,flare;
        readonly Transform[] tendons=new Transform[6],plates=new Transform[7];
        float chest,legs,phase,reach,rest,calm,blink,resent,after,opening;
        Path gesture;
        bool switchHands;
        Vector3 lPos,rPos,aim;
        public Host(Sculpt a){
            g=a.game;root=Node("Сущность",g.transform);
            maw=new Maw(a,root);man=new Figure(a,root,true,false);vapor=new Vapour(root);
            left=new Palm(a,root,-1,false);right=new Palm(a,root,1,false);
            grip=new Palm(a,root,-1,true);
            fan=Node("Голод",root);
            for(int i=0;i<6;i++)tendons[i]=a.Bone(root,i%2==0?Ink:Charcoal);
            for(int i=0;i<7;i++){
                var pivot=plates[i]=Node("Пластина",fan);
                float len=.293f+.017f*(3-Abs(i-3))-.023f*Max(0,2-i);
                a.Part(pivot,Ink,V(-.006f,len*.5f,.011f),V(.077f,len+.017f,.046f),Cut.Plume);
                a.Part(pivot,Horn,V(0,len*.5f,-.006f),V(.057f,len,.028f),Cut.Plume);
                a.Part(pivot,Nail,V(-.043f,len*.51f,-.022f),V(.019f,len*.67f,.009f),Cut.Plume);
            }
            mouth=a.Part(fan,Black,V(-.013f,.064f,-.036f),V(.052f,.164f,.05f),Cut.Jaw,V(0,0,9));
            for(int j=0;j<7;j++) a.Part(fan,Horn,V((j%2==0?-.029f:.001f),j*.013f,-.055f),V(.009f,.018f,.006f),Cut.Nail,V(0,0,41));
            gaze=Node("Глаз Голода",fan,V(-.028f,.105f,-.062f));
            a.Part(gaze,Blood,default,V(.043f,.055f,.022f));
            pupil=Node("Зрачок",gaze,V(0,0,-.013f));
            a.Part(pupil,Iris,default,V(.031f,.036f,.014f));
            a.Part(pupil,Black,V(0,0,-.008f),V(.011f,.023f,.006f));
            a.Part(pupil,White,V(-.004f,.005f,-.012f),V(.006f,.006f,.005f));
            wound=a.Bone(root,Blood,Cut.Shard);
            heart=a.Part(root,Blood,default,V(.098f,.146f,.109f),Cut.Jaw);
            smoke=Node("Сигарета",root);
            a.Part(smoke,White,default,V(.012f,.106f,.012f),Cut.Pin);
            a.Part(smoke,Gold,V(0,-.044f,0),V(.0124f,.03f,.0124f),Cut.Pin);
            ember=a.Part(smoke,Fire,V(0,.054f,0),V(.013f,.009f,.013f),Cut.Pin);
            flare=a.Part(root,Fire,default,V(.014f,.043f,.015f),Cut.Scythe);
        }
        public void Reset(){maw.Clear();armed=0;chest=legs=phase=reach=rest=calm=blink=resent=after=opening=0;switchHands=false;gesture=Path.None;root.gameObject.SetActive(false);}
        public void Snap(Vector3 point){aim=point;after=.28f;}
        void KickLeg(Quaternion facing,Vector3 spine,float knee,float sweep){
            float weight=Max(knee,sweep);
            var hip=man.hip.position+facing*V(.117f,0,0);
            var joint=spine+facing*V(.18f-.126f*knee,.34f+.45f*knee,.72f);
            var heel=spine+facing*V(.213f-.27f*sweep,.16f+.048f*knee,1.14f-.87f*knee);
            joint=Vector3.Lerp(man.thigh[1].position+man.thigh[1].up*(man.thigh[1].localScale.y*.43f),joint,weight);
            heel=Vector3.Lerp(man.foot[1].position,heel,weight);
            Span(man.thigh[1],hip,joint,.228f);
            Span(man.shin[1],joint,heel,.173f);
            man.foot[1].SetPositionAndRotation(heel,facing*Quaternion.Euler(81-46*sweep,17,-22*sweep));
        }
        public void Tick(float dt){
            var m=g.motor;var c=g.fight;var eye=m.eye.transform;
            root.gameObject.SetActive(g.clock>=.7f);
            var p=m.transform.position;var rot=eye.rotation;
            float t=g.clock;
            phase+=dt*m.Speed*1.72f;
            float run=Clamp01(m.Speed/7),wave=Sin(phase)*run,breath=Sin(t*2.7f);
            float slide=m.Low?1:0;
            float headYaw=eye.eulerAngles.y;
            float lag=1-Exp(-dt*13);
            chest=LerpAngle(chest,headYaw,lag);
            if(m.Speed>1)legs=LerpAngle(legs,Atan2(m.Velocity.x,m.Velocity.z)*Rad2Deg,lag);
            else legs=LerpAngle(legs,m.Yaw,lag);
            var upper=Quaternion.Euler(0,chest,0);var lower=Quaternion.Euler(0,legs,0);
            var spine=p-upper*V(0,0,.172f);
            man.BodyPose(spine,upper,lower,phase,run,slide*.91f,-slide*21,0,0,false,m.Low);
            var focus=c.focus;
            float k=focus==null?0:c.Weight;
            float pr=Clamp01(c.Progress);
            bool mine=c.route!=Path.Hunger && c.route!=Path.Concede && focus!=null;
            bool pair=c.route==Path.Reclaim||c.route==Path.Concede;
            bool taking=c.route==Path.Reclaim;
            var target=g.Point(focus);
            var forward=rot*Vector3.forward;var across=rot*Vector3.right;
            float threat=g.Nearby;
            bool safe=threat>5 && m.Speed<1.6f && c.grip==null && focus==null && g.swing<=0 && g.puff<=0;
            calm=safe?calm+dt:0;rest-=dt;resent-=dt;after-=dt;
            if(!safe)resent=0;
            if(calm>.34f && c.response!=Path.None && rest<=0){
                gesture=c.response;c.response=Path.None;resent=1.48f;rest=12;
                g.sfx.Sound(Noise.Grip,.49f,null,-.5f);
            }
            float jealousy=resent>0?Sin(PI*resent/1.48f):0;
            float angry=gesture==Path.Concede?jealousy:0;
            float bar=gesture==Path.Hunger?jealousy:0;
            float tug=gesture==Path.Left?jealousy:0;
            float puff=SmoothStep(0,1,Clamp01(g.puff*3))*SmoothStep(0,1,Clamp01((1.37f-g.puff)*3));
            if(c.stolen>=3 && puff>.18f && g.puff<.74f)switchHands=true;
            float smLeft=switchHands?puff:0,smRight=puff-smLeft;
            float attack=g.sweep?0:g.jab;
            float knee=c.pose=="H03"?k*SmoothStep(0,1,InverseLerp(.19f,.86f,pr)):0;
            float sweep=g.sweep?g.jab:0;
            if(knee+sweep>0)KickLeg(upper,spine,knee,sweep);
            float closePalm=c.pose=="L03"?k:0;
            float pull=c.pose=="R06"?k*pr:0;
            float draw=SmoothStep(0,1,InverseLerp(.18f,.95f,pr));
            float kick=g.recoil;
            float missL=Sin(PI*g.gripMiss/.31f),missR=Sin(PI*g.biteMiss/.32f);
            float shake=c.life<=1?.012f*Sin(t*47):0;
            float drag=c.life<=2?.048f:0;

            var l=V(-.238f+.061f*run,-.194f+.035f*wave+.009f*breath-drag+shake,.423f+.074f*wave);
            var r=V(.312f-.034f*run,-.378f-.048f*wave+.011f*breath+shake,.326f-.071f*wave);
            l+=V(.12f,.135f,.16f)*angry; r+=V(-.032f,.043f,.07f)*(gesture==Path.Reclaim?jealousy:0);
            if(!g.picked)r+=V(-.058f,.028f,.12f)*Clamp01(1-Vector3.Distance(p,g.kit.transform.position)*.42f);
            r=Vector3.Lerp(r,V(.065f,-.095f,.22f),smRight);
            l=Vector3.Lerp(l,V(-.065f,-.095f,.22f),smLeft);
            float reachKit=g.picked?Clamp01(1-g.latch*2.7f):0;
            r+=V(-.15f,-.22f,.33f)*reachKit;

            l+=V(-.12f,.072f,-.012f)*(knee+sweep);r+=V(.061f,.15f,.14f)*sweep;
            if(g.hand>0)l+=V(-.087f,.04f,-.07f)*attack;
            else r+=V(.027f,.18f,.12f)*attack;
            float windUp=g.melee?Clamp01(g.swing*12)*(1-attack):0;
            if(g.hand>0)r+=V(-.038f,.11f,.058f)*windUp;
            else l+=V(-.012f,.02f,-.05f)*windUp;
            bool canArm=g.picked && (g.awake || g.latch>=1.46f) && !mine && puff<.09f && (!g.melee || g.swing<.045f);
            armed=MoveTowards(armed,canArm?1:0,dt*(canArm?5:13));
            if(g.newShot)armed=1;
            float lift=SmoothStep(0,1,armed);
            float sway=Clamp(g.controls.look.x,-3,3)*.002f;
            var guard=V(.225f+.012f*wave-sway,-.223f+.009f*breath-.019f*run-.012f*wave,.397f+.019f*wave);
            guard+=V(.012f,.056f,-.073f)*kick;
            if(Physics.SphereCast(eye.position,.116f,rot*guard.normalized,out var wall,.79f,1))
                guard+=V(.013f,-.144f,-.11f)*Clamp01((.79f-wall.distance)*3);
            r=Vector3.Lerp(r,guard,lift);
            var lh=eye.TransformPoint(l);var rh=eye.TransformPoint(r);
            if(attack>0){
                Vector3 contact=g.fistPoint-forward*.097f;
                contact+=across*(.071f*g.hand*(1-attack));
                if(g.hand>0)rh=Vector3.Lerp(rh,contact,attack);
                else lh=Vector3.Lerp(lh,contact,attack);
            }
            if(g.parry>0){
                float roll=Sin(PI*g.parry/.275f);
                if(g.hand>0)lh=Vector3.Lerp(lh,rh-across*.14f-forward*.124f,roll*.82f);
                else rh=Vector3.Lerp(rh,lh+across*.14f-forward*.124f,roll*.82f);
            }
            if(mine) {
                var enemy=g.foes[focus.id];
                Vector3 contact=enemy.Chest-forward*(enemy.state.heavy?.28f:.19f);
                var cheek=enemy.rig.head.position-forward*.133f;
                if(!c.Locked){
                    contact=target-forward*.29f;
                    cheek=target+Vector3.up*.29f-forward*.24f;
                }
                switch(c.pose) {
                    case "H02":
                        rh=Vector3.Lerp(rh,c.Locked?enemy.rig.fore[0].position:eye.TransformPoint(.46f,.14f,.34f),k);
                        lh=Vector3.Lerp(lh,contact-across*.155f,k);break;
                    case "H03":
                        lh=Vector3.Lerp(lh,cheek-across*.19f,k*(1-draw));
                        rh=Vector3.Lerp(rh,cheek+across*.19f,k*(1-draw));break;
                    case "H07":
                        var shoulder=enemy.rig.torso.TransformPoint(0,.202f,.139f);
                        lh=Vector3.Lerp(lh,shoulder-across*.237f,k);
                        rh=Vector3.Lerp(rh,shoulder+across*.237f,k);break;
                    case "L01":
                        rh=Vector3.Lerp(rh,enemy.rig.head.position+across*.128f-forward*.06f,k);
                        lh=Vector3.Lerp(lh,contact-across*.13f,k*(1-draw));break;
                    case "L03":
                        rh=Vector3.Lerp(rh,cheek-across*(.16f-.086f*draw)-forward*.136f,k);
                        lh=Vector3.Lerp(lh,cheek+across*.104f,k);break;
                    case "R06":
                        rh=Vector3.Lerp(rh,Vector3.Lerp(cheek+across*.169f,eye.TransformPoint(.158f,-.145f,.435f),draw),k);
                        lh+=across*.07f*k;break;
                    case "T06":
                        var side=c.second==null?1:Sign(Vector3.Dot(g.Point(c.second)-target,across));
                        rh=Vector3.Lerp(rh,contact+across*(side*Lerp(-.29f,.426f,draw)),k);
                        lh=Vector3.Lerp(lh,contact-Vector3.up*.252f-across*.147f,k);break;
                    case "H04": case "reserve":
                        contact=cheek;
                        float width=.173f+Max(0,1-k)*.24f;
                        lh=Vector3.Lerp(lh,contact-across*width,k);rh=Vector3.Lerp(rh,contact+across*width,k);break;
                    case "L06": case "brace":lh=Vector3.Lerp(lh,cheek-across*.106f,k);break;
                    case "R05":case "lift": rh=Vector3.Lerp(rh,contact+Vector3.up*(pr*.61f-.19f),k);break;
                    case "T04":lh=Vector3.Lerp(lh,contact-across*.19f-Vector3.up*.27f,k);rh=Vector3.Lerp(rh,contact+across*.13f-Vector3.up*.45f,k);break;
                    case "T01": rh=Vector3.Lerp(rh,contact-forward*.28f*pr,k);lh-=across*(c.furious?.27f:.108f)*k;break;
                    default:rh=Vector3.Lerp(rh,cheek+across*.065f-forward*.039f,k);break;
                }
            }
            float curl=Clamp01(attack+run*.19f+(c.pose=="H04"?.28f:.83f)*k);
            if(!mine)curl=attack;
            Vector3 Reach(Vector3 dest,int side) {
                var socket=eye.position+upper*V(side*.19f,-.28f,-.09f);
                float extension=(side==g.hand?attack:0)*.24f+(mine?.16f*k:0);
                var end=socket+Vector3.ClampMagnitude(dest-socket,.79f+extension);
                if(Physics.Linecast(eye.position,end,out var h,1))end=h.point+h.normal*.116f;
                return end;
            }
            lh=Reach(lh,-1);rh=Reach(rh,1);
            float leftStrike=g.hand<0?attack:0,rightStrike=g.hand>0?attack:0;
            if(mine && c.pose!="H04" && c.pose!="H03")rightStrike=Max(rightStrike,k);
            float press=closePalm*draw;
            left.root.SetPositionAndRotation(lh,rot*Quaternion.Euler(-8-32*smLeft+12*leftStrike,18-16*leftStrike,15+angry*168+smLeft*57-19*leftStrike));
            right.root.SetPositionAndRotation(rh,rot*Quaternion.Euler(-24+rightStrike*25-27*smRight-18*kick,-36-41*smRight+28*rightStrike+21*kick,36-58*smRight+21*kick-47*closePalm-41*pull));
            maw.Tick(dt,eye,rh,lift);
            right.root.localScale=Vector3.one*(1-.76f*lift);
            left.Shape(.215f+Max(leftStrike,curl*.65f)*.79f-angry*.13f,smLeft,shake*443);
            right.Shape(.58f+Max(rightStrike,curl*.59f)*.41f-.84f*closePalm+.23f*press,Max(smRight,kick),shake*437);
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;
                Vector3 hand=i==0?lh:rh;
                Vector3 shoulder=man.torso.position+upper*V(s*.218f,.139f,0);
                Vector3 elbow=Vector3.Lerp(shoulder,hand,.44f)+rot*V(s*.118f,-.119f,-.018f);
                Span(man.arm[i],shoulder,elbow,.139f);Span(man.fore[i],elbow,hand,.112f,.91f);
            }
            wound.gameObject.SetActive(c.life<4);
            Span(wound,Vector3.Lerp(man.fore[0].position,lh,.57f)+rot*V(0,.042f,0),lh+rot*V(.025f,.032f,0),c.wound>c.now?.033f:.014f);
            heart.gameObject.SetActive(c.pose=="T01" && !c.Locked && k>.17f);
            heart.position=rh+forward*.094f;heart.localScale=V(.097f,.129f,.092f)*k;
            smoke.gameObject.SetActive(g.burning && puff>.02f);
            smoke.SetPositionAndRotation((switchHands?left:right).root.TransformPoint(V(switchHands?.023f:-.023f,.008f,.107f)),rot*Quaternion.Euler(76,switchHands?47:-47,0));
            flare.gameObject.SetActive(g.burning && g.puff>.96f && g.puff<1.16f && g.controls.o.flashes>.05f);
            flare.position=ember.position+Vector3.up*.018f;
            if(g.burning && puff>.31f && t>=blink){
                blink=t+.28f;
                var origin=ember.position;
                g.bits.Emit(origin,Vector3.up*.32f+across*(.12f+.45f*(1-g.puff)),false,true);
            }
            vapor.Tick(dt,t,ember.position,mouth.position,opening>.8f && g.puff<.73f,
                g.burning && puff>.13f);
            opening=MoveTowards(opening,g.awake?1:0,dt*((c.grip!=null||after>0)?9:1.84f));
            bool active=opening>.001f;
            grip.root.gameObject.SetActive(active);fan.gameObject.SetActive(active);
            foreach(var bone in tendons)bone.gameObject.SetActive(active);
            if(!active)return;
            float fold=1-opening;
            float glance=c.life<=1?.76f:gesture==Path.Reclaim?jealousy:0;
            float mimic=g.latch<3.6f?Clamp01(3.6f-g.latch):0;
            float challenge=gesture==Path.Assisted?jealousy:0;
            var gl=V(-.605f+.24f*tug+.052f*glance-.34f*fold+.16f*missL,.184f-.14f*missL+.024f*Sin(2.4f*t)+.014f*wave-.21f*glance,.523f+.094f*tug);
            var fr=V(.548f-.24f*tug-.16f*challenge+.32f*fold-.21f*missR,.118f-.076f*missR+.024f*Sin(3.42f*t)-.066f*challenge-.14f*glance,.535f);
            gl+=V(.814f,-.171f,.048f)*bar;
            fr+=V(-.12f,-.106f,-.052f)*bar;
            gl+=V(.162f,-.106f,.021f)*tug;
            fr+=V(-.294f,-.018f,.043f)*tug;
            if(c.stolen>=3)gl+=V(.211f,-.192f,0)*puff;
            gl+=V(.09f,-.08f,0)*mimic;
            Vector3 Near(Vector3 loc) {
                var dest=eye.TransformPoint(loc);
                if(Physics.SphereCast(eye.position,.115f,dest-eye.position,out var h,loc.magnitude,1))
                    dest=eye.position+(dest-eye.position).normalized*Max(.14f,h.distance-.05f)-forward*.23f;
                return dest;
            }
            var gp=Near(gl);var fp=Near(fr);
            float contest=c.Dispute?pr:taking?1:0;
            float grasp=c.grip!=null?1:pair||c.route==Path.Left?k:0;
            float bite=pair||c.route==Path.Hunger||c.route==Path.Assisted?k:Clamp01(after*5);
            if(c.Dispute)bite=1;
            if(grasp>0)gp=Vector3.Lerp(gp,g.Point(c.grip??focus)-across*.248f+Vector3.up*(.174f-.065f*contest)-forward*.22f,grasp);
            if(bite>0)fp=Vector3.Lerp(fp,(focus!=null?target:aim)+across*.289f-forward*.338f+Vector3.up*(.09f+.079f*contest),bite);
            if(focus!=null){
                var face=g.foes[focus.id].rig.head.position;
                if(c.pose=="L01")gp=Vector3.Lerp(gp,g.foes[focus.id].Chest-across*.197f-forward*.19f,k);
                if(c.pose=="L03")gp=Vector3.Lerp(gp,face-across*(.19f-.096f*draw)-forward*.177f,k);
                if(c.pose=="R06")fp=Vector3.Lerp(fp,Vector3.Lerp(face-forward*.15f,rh+forward*.094f,draw),k);
                if(c.pose=="R03")fp=Vector3.Lerp(fp,face-rot*V(0,.15f,.245f),k);
                if(c.pose=="T06" && c.second!=null && !c.Locked)
                    fp=Vector3.Lerp(fp,g.Point(c.second),4*k*(1-k));
            }
            if(reach<=0){lPos=gp;rPos=fp;}reach+=dt;
            lPos=Vector3.Lerp(lPos,gp,1-Exp(-dt*(grasp>.1f?34:17)));rPos=Vector3.Lerp(rPos,fp,1-Exp(-dt*31));
            float shut=1-.93f*Pow(Max(0,Cos(t*2.14f)),140);
            if(pair && !c.Locked && c.now<c.split+99)shut=.09f;
            var normal=(eye.position-lPos).normalized;
            var finger=Vector3.ProjectOnPlane(rot*V(.71f,-.71f,.33f),normal);
            grip.root.SetPositionAndRotation(lPos,Quaternion.Slerp(Quaternion.LookRotation(finger,normal),rot*Quaternion.Euler(-49,61,-22),grasp));
            float showL=SmoothStep(0,1,InverseLerp(.29f,.575f,Vector3.Distance(eye.position,lPos)));
            float showR=SmoothStep(0,1,InverseLerp(.22f,.53f,Vector3.Distance(eye.position,rPos)));
            grip.root.localScale=Vector3.one*opening*1.65f*showL;
            grip.Shape(.275f-.52f*closePalm+.58f*press+.64f*Max(missL,Max(grasp,Clamp01((c.leftReady-c.now)/460f)))+.56f*(gesture==Path.Solo?jealousy:0),Max(puff,mimic));
            grip.lid.localScale=V(1,1,shut);
            grip.iris.localPosition=V(.012f*(contest+glance)+.005f*Sin(t*1.7f),.012f,-.006f*glance);
            float ring=c.pose=="R03"?k:0;
            var fanRotation=Quaternion.LookRotation(rPos-eye.position,eye.up)*Quaternion.Euler(2,7,-24+bite*55);
            fan.SetPositionAndRotation(rPos,Quaternion.Slerp(fanRotation,rot,ring));
            fan.localScale=Vector3.one*opening*showR*(.805f+.38f*bite);
            float close=pair?contest:Max(Clamp01((c.rightReady-c.now)/740f)*.69f,bite*.57f);
            gaze.localScale=V(1,shut,1);pupil.localPosition=V(-.008f*glance,-.01f*contest,-.013f);
            for(int i=0;i<7;i++){
                float compression=Clamp01(close*1.42f-i*.069f);
                var turn=Quaternion.Euler(0,0,Lerp(59-i*14+Sin(t*4+i*.52f)*2,9-i*2.7f,Max(compression,missR)));
                var pivot=Vector3.zero;
                if(ring>0){
                    // Two opposing runs of teeth meet at the centre. Each
                    // blade reaches its stop on the corresponding audio cue.
                    int order=i<3?2*i:i>3?2*(6-i)+1:6;
                    float beat=(c.now-c.touch)*6f/Max(1,c.split-c.touch)-order;
                    float closeTooth=SmoothStep(0,1,beat+1);
                    float angle=2*PI*i/7;
                    pivot=V(.223f*Sin(angle),.139f+.223f*Cos(angle),-.025f)*ring;
                    var tooth=Quaternion.Euler(0,0,180-angle*Rad2Deg)*Quaternion.Euler(77-58*closeTooth,0,0);
                    turn=Quaternion.Slerp(turn,tooth,ring);
                }
                plates[i].SetLocalPositionAndRotation(pivot,turn);
            }
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;
                var a=man.torso.position+upper*V(.12f*s,.071f,-.091f);
                var b=eye.position+upper*V(s*.342f,-.218f,-.16f);
                var end=i==0?lPos:rPos;
                float clearance=(end-eye.position).magnitude;
                if(clearance<.30f)end=b;
                var d=Vector3.Lerp(b,end,.56f)+rot*V(s*.29f,i==0?.096f:.317f+.106f*bite,-.066f);
                if(Vector3.Distance(eye.position,d)<.24f)d=eye.position+rot*V(s*.27f,-.22f,-.09f);
                if(Physics.Linecast(a,b,out var back,1))b=back.point+back.normal*.101f;
                if(Physics.Linecast(a,d,out var h,1))d=h.point+h.normal*.124f;
                float w=i==0?.148f*showL:.052f*showR;
                if(w<.012f){for(int j=0;j<3;j++)tendons[i*3+j].gameObject.SetActive(false);continue;}
                if(Vector3.Dot(end-eye.position,eye.forward)<.18f && Vector3.Distance(eye.position,end)<.57f){
                    for(int j=0;j<3;j++)tendons[i*3+j].gameObject.SetActive(false);
                    if(i==0)grip.root.gameObject.SetActive(false);else fan.gameObject.SetActive(false);
                    continue;
                }
                Span(tendons[i*3],a,b,w*1.26f);Span(tendons[i*3+1],b,d,w);Span(tendons[i*3+2],d,end,w*.91f);
            }
        }
    }
}
