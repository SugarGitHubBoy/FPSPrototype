using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Sculpt;
using static Body.Pigment;
namespace Body {
    public sealed partial class Rival {
        public readonly Target state;
        public readonly Figure rig;
        readonly Pool g;
        readonly Transform[] caps=new Transform[4];
        readonly Transform[] loose=new Transform[4];
        readonly Vector3[] spillSpeed=new Vector3[5];
        readonly float[] spillTime=new float[5];
        int hitZone;
        Transform mask,fragment;
        Rival thrownAt;
        bool upperFree;
        float holdUpright,carryTime;
        int carrySlot;
        Vector3 carryFrom;
        readonly bool high;
        public Vector3 pos,velocity;
        public Quaternion rot;
        Vector3 attackPoint,heading,knock,fallSpeed;
        float stagger,sideKick,fallAge;
        Quaternion fallStart,fallEnd;
        bool whole,settled;
        public float wind;
        float phase,gait,wait,step,gravity,sag,freeze,launch,impact,delay,recover;
        bool active,fell,leaping;
        struct Detached {public Transform part; public Vector3 v,w; public bool free;public float radius;}
        readonly Detached[] joints;
        public Rival(Sculpt art,int id){
            g=art.game; high=id==2||id==5;
            state=new Target{id=id,heavy=id==3};rig=new Figure(art,g.transform,false,state.heavy);
            mask=rig.mouth.parent;Dress(art);
            for(int i=0;i<4;i++){
                caps[i]=art.Bone(rig.root,Blood,Cut.Pin);
                loose[i]=art.Bone(g.transform,i<2?Leather:Charcoal,i<2?Cut.Sleeve:Cut.Calf);
                art.Part(loose[i],Blood,V(0,-.43f,0),V(.92f,.27f,.92f),Cut.Jaw);
                art.Part(loose[i],Horn,V(.114f,-.58f,0),V(.25f,.19f,.31f),Cut.Shard);
                art.Part(loose[i],i<2?Leather:Ink,V(0,.52f,.16f),V(.84f,.39f,1.02f),Cut.Jaw);
            }
            joints=new Detached[rig.zones.Length];
            for(int i=0;i<joints.Length;i++){joints[i].part=rig.zones[i];joints[i].radius=i==0?.23f:i==1||i==10?.124f:.079f;}
        }
        public void Reset(){
            rig.root.gameObject.SetActive(true);
            ResetPressure();
            state.hp=state.heavy?5:3; state.until=0;state.byHunger=state.resisted=state.counter=state.kneeling=false;state.intact=true;
            phase=gait=wind=gravity=wait=sag=step=freeze=launch=impact=delay=recover=0;
            active=fell=leaping=whole=settled=false;velocity=knock=default;stagger=fallAge=0;
            rig.root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            rig.neck.gameObject.SetActive(true);
            if(upperFree)JoinUpper(false);
            hitZone=carrySlot=-1;holdUpright=carryTime=0;thrownAt=null;
            mask.SetParent(rig.head,false);mask.localScale=Vector3.one;
            mask.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            fragment=rig.head;
            rig.head.SetParent(rig.root,false);
            foreach(var t in loose)t.gameObject.SetActive(false);
            System.Array.Clear(spillTime,0,spillTime.Length);
            pos=g.places[state.id].position;rot=Quaternion.Euler(0,180,0);
            for(int i=0;i<joints.Length;i++){joints[i].free=false;joints[i].part.gameObject.SetActive(true);}
            foreach(var cap in caps)cap.gameObject.SetActive(false);
            foreach(var t in rig.ribs)t.gameObject.SetActive(false);
            for(int j=0;j<2;j++){rig.hand[j].gameObject.SetActive(true);rig.foot[j].gameObject.SetActive(true);}
            rig.torso.localScale=rig.head.localScale=Vector3.one;
            rig.mouth.localPosition=V(0,-.076f,.022f);rig.mouth.localScale=V(.162f,.129f,.172f);
            Pose(0,0);
        }
        public void Bind(){
            Interrupt();
            wind=launch=freeze=0;wait=.48f;knock=default;
            if(g.fight.pose=="H02")g.motor.CounterStep(attackPoint);
        }
        public void Flinch(){Interrupt();wind=launch=0;wait=.48f;freeze=.038f;}
        public Vector3 Chest=>rig.torso.position+Vector3.up*.085f;
        public void Hit(Vector3 dir,bool close,int side,int zone=0){
            hitZone=zone;
            Flinch();freeze=close?.054f:.029f;
            stagger=1;sideKick=zone>=2&&zone<10?(zone%2==0?1:-1):side;
            knock=Flat(dir).normalized*(close?6.6f:zone==1?4.7f:3.26f)*(state.heavy?.54f:1);
        }
        public Vector3 Center=>pos+Vector3.up*(1.22f-sag*.7f);
        void Walk(Vector3 delta,float dt) {
            var v=pos+Vector3.up*.76f;
            if(Physics.SphereCast(v,.27f,delta,out var h,delta.magnitude+.022f,1))
                delta=Vector3.ProjectOnPlane(delta,h.normal);
            if(!Physics.SphereCast(v,.242f,delta,out _,delta.magnitude,1))pos+=delta;
            if(gravity>0 && Physics.SphereCast(pos+Vector3.up*1.38f,.25f,Vector3.up,out _,gravity*dt+.13f,1))
                gravity=0;
            gravity-=19*dt;pos.y+=gravity*dt;
            if(Physics.Raycast(pos+Vector3.up*.49f,Vector3.down,out var floor,.52f,1)&&gravity<=0){
                if(gravity<-6){
                    g.sfx.Sound(Noise.Land,.67f,pos);
                    if(high && ApproachState==Approach.None && !state.Open(g.fight.now) && Vector3.Distance(pos,g.motor.transform.position)>1.65f)state.Stagger(g.fight.now,520);
                }
                gravity=0;pos.y=floor.point.y;leaping=false;
            }
            if(pos.y< -4)pos=g.places[state.id].position;
        }
        static Vector3 Flat(Vector3 v)=>V(v.x,0,v.z);
        public void Tick(float dt,ref int attacking) {
            if(!rig.root.gameObject.activeSelf)return;
            var c=g.fight;
            Spill(dt);
            if(!state.Alive){Fall(dt);return;}
            var player=g.motor.transform.position;
            Vector3 diff=Flat(player-pos);float distance=diff.magnitude;
            bool reserved=c.Locked && c.focus==state;
            bool held=c.grip==state;
            bool open=state.Open(c.now);
            bool heavy=state.heavy;
            settle=Max(0,settle-dt);rushDelay-=dt;wait-=dt; freeze-=dt;step-=dt;recover=Max(0,recover-dt);
            if(!active && player.z>4.16f && (distance<(state.id==0?8:high?10:12)||player.z>pos.z)){
                active=true;delay=high?.39f:state.id<3?.12f:.52f;
                g.sfx.Sound(high?Noise.Drag:Noise.Floor,.74f,pos);
            }
            delay-=dt;
            var old=pos;Vector3 move=default;
            if(held||reserved||open){
                if(ApproachState!=Approach.None)Interrupt();
                wind=launch=0;
            }else if(ApproachState!=Approach.None)move=AdvanceApproach(dt);
            else if(recover>.075f)move=heading*2.35f;
            else if(active&&delay<=0 && g.picked){
                if(wind>0){
                    wind-=dt;
                    if(wind<=0){
                        wait=heavy?1.36f:.96f;recover=.18f;
                        bool hit=(player-attackPoint).magnitude<(heavy?1.16f:.83f) && distance<2.22f &&
                            !Physics.Linecast(Center,player+Vector3.up,1);
                        if(hit && !g.motor.Dodging)g.Damage();
                        else if(g.motor.JustDodged){
                            state.Stagger(c.now,500);state.counter=true;
                            g.sfx.Sound(Noise.Click,.88f,pos);
                        }
                        else if(heavy)state.Stagger(c.now,900);
                        else launch=.155f;
                        g.sfx.Sound(Noise.Rush,.63f,pos);
                    }
                } else if(launch>0){launch-=dt;move=heading*6.2f;}
                else {
                    if(distance>.01f)rot=Quaternion.Slerp(rot,Quaternion.LookRotation(diff),1-Exp(-dt*12));
                    if(distance<(heavy?1.68f:1.55f) && Abs(player.y-pos.y)<1.07f && wait<=0 && attacking<2 &&
                        !Physics.Linecast(Center,player+Vector3.up,1)){
                        attackPoint=player;heading=diff.normalized;wind=heavy?.695f:.46f;attacking++;
                        g.sfx.Sound(heavy?Noise.Land:Noise.Snap,.92f,pos);
                    } else if((distance>1.16f || Abs(player.y-pos.y)>1.65f) && !BeginApproach(player,diff,distance,ref attacking)) {
                        var dir=diff.normalized;
                        if(player.y-pos.y>1.68f && !leaping && gravity==0){
                            if(high && distance<5){gravity=11.6f;leaping=true;g.sfx.Sound(Noise.Drag,.7f,pos);}
                            else if(!high){
                                Vector3 goal=pos.x<10?V(5,0,37):V(16.85f,0,33);
                                dir=pos.z>=goal.z-.45f && Abs(goal.x-pos.x)<1.19f?Vector3.forward:Flat(goal-pos).normalized;
                            }
                        }
                        if(high && !fell && player.y<pos.y-1 && distance<6 && gravity==0){gravity=3.6f;fell=leaping=true;}
                        if(Physics.SphereCast(Center,.33f,dir,out var obstacle,1.08f,1)){
                            var tangent=Vector3.Cross(Vector3.up,obstacle.normal);
                            dir=(dir*.15f+tangent*(Vector3.Dot(dir,tangent)>.01f?1:-1)).normalized;
                        }
                        move=dir*(heavy?2.36f:high?4.7f:4.15f)*(state.intact?1:.5f)*(1+Min(.27f,g.Wave*.034f));
                    }
                }
            }
            if(!reserved&&!held&&!Attacking)foreach(var other in g.foes){
                if(other==this||!other.state.Alive||Abs(pos.y-other.pos.y)>1.3f)continue;
                var sep=Flat(pos-other.pos);if(sep.magnitude<.88f)move+=sep.normalized*(.88f-sep.magnitude)*6;
            }
            if(held&&!reserved && distance>1.33f)move=diff.normalized*Min((distance-1.33f)/dt,3.8f);
            // A sliding knee pushes the opponent ahead, without braking the player.
            if(reserved && (c.pose=="H03" || c.pose=="L01")){
                var travel=Flat(g.motor.Velocity);
                float forward=Vector3.Dot(travel,-diff.normalized);
                if(forward>0 && distance<1.38f)move=travel*(c.pose=="L01"?.86f:1);
            }
            else if(reserved && !c.Dispute && c.route!=Path.Hunger && distance>1.09f && distance<2.55f)
                move=diff.normalized*Min(4,(distance-1.09f)/dt);
            if(freeze<=0) {
                if(!held&&!reserved)move+=knock;
                knock*=Exp(-13*dt);stagger*=Exp(-9.4f*dt);
            }
            // Yield sideways when the player pushes past. Never allow a camera
            // inside a mask, even when the target is staggered or restrained.
            if(distance<.94f && Abs(player.y-pos.y)<1.17f && !g.motor.Dodging && ApproachState==Approach.None) {
                var outwards=distance>.001f?-diff.normalized:rot*Vector3.back;
                var travel=Flat(g.motor.Velocity);
                if(travel.magnitude>4 && Vector3.Dot(outwards,travel)>1)
                    outwards=(outwards+Vector3.Cross(Vector3.up,travel.normalized)*1.24f).normalized;
                move+=outwards*Min(10,(.94f-distance)/dt);
            }
            bool recoil=rebounding>0 && freeze<=0;
            if(recoil)move=breakaway*Lerp(6.7f,12,rebounding/.24f);
            Walk(move*dt,dt);
            ResolveApproach(old,player,dt);
            if(recoil)CheckRebound(old,dt);
            velocity=(pos-old)/dt;
            float run=held||reserved||state.Open(c.now)?0:Clamp01(move.magnitude/4);
            gait=MoveTowards(gait,leaping?0:run,dt*11);
            float last=phase;
            if(run>.02f)phase+=Flat(pos-old).magnitude*(heavy?2.59f:2.87f)/Max(.52f,run);
            if(gait>.42f && Floor(last/PI+.5f)!=Floor(phase/PI+.5f))
                g.sfx.Sound(heavy?Noise.Land:Noise.Floor,.72f,pos);
            if(freeze<=0)Pose(dt,gait);
        }
        void Pose(float dt,float run){
            var c=g.fight;
            bool selected=state==c.focus && c.Locked;
            float punch=Clamp01(wind/(state.heavy?.695f:.46f));
            rig.head.localScale=Vector3.one;rig.mouth.localPosition=V(0,-.076f,.022f);
            bool open=state.Open(c.now)||selected;bool restrained=c.grip==state;
            float k=selected?Clamp01(c.Progress):0;
            float dip=open?.209f:!state.intact?.183f:.012f*Sin(g.clock*2.7f+state.id);
            float lean=open?21:restrained?-14:run*21-punch*14+recover*114;
            float tilt=open?18:restrained?-19:Sin(phase)*7*run;
            if(!selected){
                if(hitZone>=6&&hitZone<=9){dip+=stagger*.32f;lean+=stagger*25;}
                else lean-=stagger*(hitZone==1?63:44);
                tilt-=stagger*sideKick*(hitZone>=2?48:19);
            }
            float lift=0,diverge=0;
            if(open && state.kneeling){dip=.665f;lean=28;tilt=9;}
            if(open && state.counter){lean=36;tilt=-32;dip=.24f;}
            float draw=SmoothStep(0,1,InverseLerp(.21f,1,k));
            if(selected)switch(c.pose){
                case "H02":tilt=Lerp(-32,53,draw);lean=34-23*draw;break;
                case "H03":dip=.72f;lean=28+17*k-21*draw;tilt=7-12*draw;break;
                case "H07":dip=.10f+draw*.86f;lean=4+draw*59;tilt=-7*k;break;
                case "L01":lean=-24*draw;tilt=-21*k;break;
                case "L03":lean=12;tilt=-8*k;rig.head.localScale=V(1-.29f*draw,1-.12f*draw,1+.12f*draw);break;
                case "R03":tilt=0;lean=15;rig.head.localScale=Vector3.one*(1-.26f*draw);break;
                case "R06":lean=17*k;tilt=-34*draw;break;
                case "T06":tilt=40*draw;lean=-7;diverge=draw;break;
                case "H04":lean=7;tilt=0;rig.head.localScale=V(1+k*.11f,1-k*.13f,1-k*.22f);break;
                case "L06":tilt=-42*k;lean=12;break;
                case "R05":lift=.81f*k;k*=k;lean-=105*k;break;
                case "R01":lean-=49*k;rig.mouth.localPosition=V(0,-.079f-.054f*k,.022f);break;
                case "T04":lift=.53f*k;tilt=53*k;diverge=1;break;
                case "T01":diverge=1;lean=-15*k;break;
                case "D01":diverge=k;dip+=k*.18f;lean-=29*k;break;
                default:tilt-=41*k;break;
            }

            float load=wind>0?SmoothStep(0,1,(1-punch)*4):0;
            float strike=wind>0?SmoothStep(0,1,1-punch*5):0;
            lean+=strike*24-load*6;
            var coil=rot*Quaternion.Euler(0,load*34-strike*64-recover*154,0);
            float guard=wind>0?load:recover>0?-recover/.18f:restrained?.27f:0;
            if(!selected && !restrained && (!open||rebounding>0))PressurePose(ref dip,ref lean,ref tilt,ref guard);
            sag=MoveTowards(sag,dip,dt*(selected?8.7f:4.4f));
            rig.BodyPose(pos+Vector3.up*lift,coil,rot,phase,run,sag,lean,tilt,guard,open,false,strike);
            CoatAndDive();
            if(open)rig.head.rotation=Quaternion.Slerp(rig.head.rotation,rot*Quaternion.Euler(-8-35*stagger,12,22),selected?.63f:.79f);
            if(selected && c.pose=="L01"){
                var pull=g.motor.eye.transform.TransformPoint(.21f,-.21f,.66f);
                rig.head.position+=Vector3.ClampMagnitude(pull-rig.head.position,.64f)*draw;
                Span(rig.neck,rig.torso.position+rig.torso.up*.22f,rig.head.position,.157f-.10f*draw);
            }
            if(selected && c.pose=="R06")mask.localPosition=V(.053f*draw,0,.187f*draw);
            else mask.localPosition=default;
            if(open && state.counter){
                var shoulder=rig.torso.TransformPoint(state.heavy?-.378f:-.242f,.184f,0);
                var wrist=shoulder+rot*V(-.07f,-.19f,.6f)+rot*V(.45f,.13f,-.23f)*draw;
                var elbow=(shoulder+wrist)*.5f+rot*V(-.18f,-.08f,0);
                Span(rig.arm[0],shoulder,elbow,.20f);Span(rig.fore[0],elbow,wrist,.153f);rig.hand[0].position=wrist;
            }
            for(int i=0;i<rig.ribs.Length;i++){
                var rib=rig.ribs[i];rib.gameObject.SetActive(diverge>.34f);
                if(diverge>.34f)rib.localEulerAngles=V(-41*diverge,0,(i<3?1:-1)*(57+48*diverge));
            }
            for(int i=0;i<4;i++)if(!rig.zones[4+i+(i>=2?2:0)].gameObject.activeSelf){
                var end=i<2?rig.arm[i]:rig.thigh[i-2];caps[i].position=end.TransformPoint(V(0,.49f,0));
            }
        }
        public void Sever(int zone,Vector3 dir){
            if(zone!=4 && zone!=5 && zone!=8 && zone!=9)return;
            state.intact=false;
            int i=zone<6?zone-4:zone-6;
            var t=rig.zones[zone];g.bits.Emit(t.position,dir);
            var part=loose[i];
            part.gameObject.SetActive(true);part.SetPositionAndRotation(t.position,t.rotation);
            part.localScale=t.localScale;
            spillSpeed[i]=dir*3.47f+Vector3.up*2.7f+rot*Vector3.right*(i%2==0?-2.6f:2.6f);
            spillTime[i]=2;
            t.gameObject.SetActive(false);
            (zone<6?rig.hand[i]:rig.foot[i-2]).gameObject.SetActive(false);
            caps[i].gameObject.SetActive(true);caps[i].localScale=Vector3.one*.092f;
        }
        void Spill(float dt) {
            for(int i=0;i<spillTime.Length;i++){
                if(spillTime[i]<=0)continue;
                spillTime[i]-=dt;
                var part=i<4?loose[i]:fragment;
                if(i==carrySlot && carryTime>0){
                    carryTime=Max(0,carryTime-dt);
                    float u=1-carryTime/.16f;
                    var eye=g.motor.eye.transform;
                    var to=eye.TransformPoint(.426f,.13f,.31f);
                    part.position=Vector3.Lerp(carryFrom,to,SmoothStep(0,1,u));
                    part.Rotate(eye.right,dt*430,Space.World);
                    if(carryTime<=0){
                        spillSpeed[i]=eye.right*2.7f+Vector3.up*2-eye.forward*5;
                        g.sfx.Sound(Noise.Rush,.54f,part.position);
                    }
                    continue;
                }
                float r=i<4?.089f:.159f;
                ref var v=ref spillSpeed[i];
                v.y-=18*dt;
                if(Physics.Raycast(part.position,v,out var h,v.magnitude*dt+r,1)){
                    part.position=h.point+h.normal*(r+.004f);
                    if(v.sqrMagnitude>6){
                        g.bits.Mark(h.point,h.normal,i<4?.31f:.62f);
                        g.sfx.Sound(Noise.Fall,.52f,part.position);
                    }
                    v=Vector3.Reflect(v,h.normal)*.32f;
                    if(h.normal.y>.65f && v.sqrMagnitude<1.6f) {
                        spillTime[i]=0;part.rotation=Quaternion.Euler(88,part.eulerAngles.y,0);
                    }
                } else part.position+=v*dt;
                if(spillTime[i]>0)part.Rotate(V(391,-126,216)*dt,Space.World);
            }
        }
        public void End(string pose,Vector3 forward) {
            Interrupt();wind=0;
            if(pose=="H02"){
                Sever(4,forward);
                carrySlot=0;carryFrom=loose[0].position;carryTime=.16f;
            }
            if(pose is "mask" or "H04" or "R01" or "L01" or "R06"){
                fragment=pose=="R06"?mask:rig.head;
                if(fragment==rig.head)rig.neck.gameObject.SetActive(false);
                fragment.SetParent(g.transform,true);
                spillSpeed[4]=forward*4+Vector3.up*4.5f+rot*Vector3.right*Random.Range(-2.2f,2.2f);
                spillTime[4]=2.4f;
                if(pose=="L01"){carrySlot=4;carryFrom=fragment.position;carryTime=.16f;}
                if(pose=="R06"){holdUpright=.57f;spillSpeed[4]=-forward*3+g.motor.eye.transform.right*2+Vector3.up*1.3f;}
                g.bits.Spray(rig.head.position,forward,true,true);
            }
            if(pose=="L03" || pose=="R03")rig.head.localScale=V(.39f,.48f,.65f);
            whole=pose!="D01" && pose!="T04" && pose!="T06";
            if(whole){
                fallAge=0;settled=false;
                rig.root.position=Vector3.zero;
                var dir=Flat(forward).normalized;
                if(dir.sqrMagnitude<.1f)dir=Vector3.forward;
                var sideDir=Vector3.Cross(Vector3.up,dir);
                Vector3 launchDir=(dir+sideDir*(pose=="L06"?-1.6f:pose=="R01"?.86f:Random.Range(-.33f,.33f))).normalized;
                fallStart=rig.root.rotation;
                fallEnd=Quaternion.AngleAxis(pose=="R05"?111:89,Vector3.Cross(Vector3.up,launchDir));
                fallSpeed=launchDir*(pose=="T01"?8.6f:pose=="H01"?6.9f:pose=="mask"?5.16f:5.82f)+Vector3.up*(pose=="R05"?5.1f:1.55f);
                if(pose=="H03")fallSpeed=dir*6.2f+Vector3.up*5.7f;
                if(pose=="H07"){
                    fallEnd=Quaternion.AngleAxis(-23,sideDir);
                    fallSpeed=-Vector3.up*6.4f+dir*.61f;
                }
                if(pose=="L01"){holdUpright=.24f;fallSpeed=-dir*1.6f;}
                if(pose=="H01"){impact=2;step=.135f;}
                if(state.heavy)fallSpeed*=.72f;
                return;
            }
            bool split=pose=="T06";
            if(split){
                JoinUpper(true);
                if(g.fight.second!=null)thrownAt=g.foes[g.fight.second.id];
            }else rig.neck.gameObject.SetActive(false);
            var right=Vector3.Cross(Vector3.up,forward);
            for(int i=0;i<joints.Length;i++){
                ref var j=ref joints[i];
                if(!j.part.gameObject.activeSelf)continue;
                Vector3 v=velocity*.35f+forward*1.63f+Random.insideUnitSphere*1.26f+Vector3.up*1.23f;
                if(pose=="D01")v+=right*(i%2==0?4:-4);
                if(pose=="T04")v+=i>=6?forward*6:Vector3.up*4;
                if(split && i==0 && thrownAt!=null){
                    var displacement=thrownAt.Chest-rig.torso.position;
                    float time=Max(.14f,displacement.magnitude/9.6f);
                    v=displacement/time+Vector3.up*(8*time);
                }
                j.w=Random.insideUnitSphere*370;
                j.free=i!=11 && !(split && i>=1 && i<=5);j.v=v;
            }
            for(int i=0;i<2;i++){
                rig.foot[i].gameObject.SetActive(false);
                rig.hand[i].gameObject.SetActive(split);
            }
        }
        void JoinUpper(bool separate){
            upperFree=separate;
            var parent=separate?rig.torso:rig.root;
            for(int i=1;i<=5;i++)joints[i].part.SetParent(parent,true);
            rig.neck.SetParent(parent,true);
            foreach(var hand in rig.hand)hand.SetParent(parent,true);
        }
        // Sweep the actual torso path. No hit is scheduled on selection.
        void CheckThrow(Vector3 from,Vector3 delta){
            var other=thrownAt;
            if(other==null || !other.state.Alive || delta.sqrMagnitude<.000001f)return;
            var dest=other.Chest;
            var nearest=from+delta*Clamp01(Vector3.Dot(dest-from,delta)/delta.sqrMagnitude);
            if((dest-nearest).sqrMagnitude>.36f || Physics.Linecast(nearest,dest,1))return;
            thrownAt=null;
            other.state.Stagger(g.fight.now,710);other.state.kneeling=true;
            other.Hit(delta.normalized,false,1);
            g.bits.Burst(nearest,-delta.normalized,.8f,false);
            g.sfx.Sound(Noise.Land,.92f,dest);
            joints[0].v*=.26f;
        }
        void Collapse(float dt){
            if(settled)return;
            if(holdUpright>0){holdUpright-=dt;return;}
            fallAge+=dt;
            var center=rig.hip.position;
            fallSpeed.y-=19*dt;
            var spin=Quaternion.Slerp(fallStart,fallEnd,SmoothStep(0,1,fallAge/.366f));
            var delta=fallSpeed*dt;
            if(Physics.SphereCast(center,.243f,delta,out var h,delta.magnitude+.014f,1)){
                if(fallSpeed.sqrMagnitude>4){
                    g.sfx.Sound(Noise.Fall,.87f,h.point);g.bits.Mark(h.point,h.normal,.97f);
                    if(h.normal.y>.65f)g.sfx.Sound(Noise.Land,.68f,h.point);
                }
                var surface=h.point+h.normal*.255f;
                fallSpeed=Vector3.Reflect(fallSpeed,h.normal)*.21f;
                delta=surface-center;
                if(h.normal.y>.65f && fallAge>.4f && fallSpeed.sqrMagnitude<1.8f)settled=true;
            }
            rig.root.rotation=spin;
            rig.root.position+=center+delta-rig.hip.position;
            if(fallAge>3)settled=true;
        }
        void Fall(float dt){
            step-=dt;
            if(step<=0&&impact>0){impact--;step=.183f;g.sfx.Sound(Noise.Floor,.84f,pos);}
            if(whole){Collapse(dt);return;}
            for(int i=0;i<joints.Length;i++){
                ref var j=ref joints[i];if(!j.free)continue;
                var t=j.part;j.v.y-=16*dt;
                if(Physics.Raycast(t.position,j.v,out var h,j.v.magnitude*dt+j.radius,1)){
                    if(i==0)thrownAt=null;
                    if(i==0 && j.v.sqrMagnitude>4){g.sfx.Sound(Noise.Fall,.86f,h.point);g.bits.Mark(h.point,h.normal,1.19f);}
                    t.position=h.point+h.normal*(j.radius+.004f);
                    j.v=Vector3.Reflect(j.v,h.normal)*.28f;j.w*=.36f;
                    if(h.normal.y>.65f && j.v.sqrMagnitude<1.6f){j.free=false;t.rotation=Quaternion.Euler(88,t.eulerAngles.y,0);}
                }else {
                    var path=j.v*dt;
                    if(i==0 && thrownAt!=null)CheckThrow(t.position,path);
                    t.position+=path;
                }
                t.Rotate(j.w*dt,Space.World);
                if(t.position.y< -6){j.free=false;t.gameObject.SetActive(false);}
            }
        }
    }
}
