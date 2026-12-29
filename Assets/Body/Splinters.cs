using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Pigment;
using static Body.Sculpt;

namespace Body {
    // The same mesh budget is reused for every impact, including distant hits.
    public sealed partial class Splinters {
        struct Piece { public Transform t; public Vector3 v,omega; public float age; public bool ash,marked,bounced; }
        readonly Piece[] parts=new Piece[148];
        readonly Transform[] stains=new Transform[96];
        readonly Resonance sound;
        readonly Pool game;
        int next,mark;
        public Splinters(Sculpt a,Resonance s){
            game=a.game;sound=s;var root=Node("Следы",game.transform);
            for(int i=0;i<parts.Length;i++)parts[i].t=a.Bone(root,Blood,Cut.Shard);
            InkPool(a,root);
            Brushes(a,root);Clear();
        }
        public void Clear(){ClearPaint();
            for(int i=0;i<parts.Length;i++){parts[i].age=-1;parts[i].t.gameObject.SetActive(false);}
            foreach(var t in stains)t.gameObject.SetActive(false);
            for(int i=0;i<drops.Length;i++){drops[i].life=0;drops[i].t.gameObject.SetActive(false);}
        }
        public void Mark(Vector3 point,Vector3 up,float size){
            var t=stains[mark++%stains.Length];
            t.gameObject.SetActive(true);
            t.SetPositionAndRotation(point+up*(.008f+mark%7*.0008f),Quaternion.FromToRotation(Vector3.up,up)*Quaternion.Euler(0,Random.Range(0,180),0));
            t.localScale=V(size,.012f,size*.79f);
        }
        public void Emit(Vector3 p,Vector3 v,bool large=false,bool ash=false){
            int count=ash?1:(p-game.lens.transform.position).sqrMagnitude>65?5:large?28:10;
            for(int i=0;i<count;i++){
                ref Piece q=ref parts[next++%parts.Length];
                q.t.gameObject.SetActive(true);q.t.position=p;q.age=0;q.ash=ash;q.marked=i%9==0&&!ash;q.bounced=false;
                q.omega=Random.insideUnitSphere*570;
                q.v=v+Random.insideUnitSphere*(ash?.13f:large?4:2.1f);
                q.t.GetComponent<Renderer>().sharedMaterial=game.Ink(ash?Ash:i%7==3?Horn:i%3==0?Flesh:Blood);
                q.t.rotation=Random.rotation;
                float r=ash?.013f:Random.Range(.018f,large?.095f:.05f);
                q.t.localScale=V(r,r*2.7f,r*.57f);
            }
        }
        public void Tick(float dt){BrushTick(dt);Fluid(dt);
            for(int i=0;i<parts.Length;i++){
                ref Piece q=ref parts[i];if(q.age<0)continue;
                q.age+=dt;
                if(q.age>(q.ash?.63f:1.75f)){q.age=-1;q.t.gameObject.SetActive(false);continue;}
                q.v+=Vector3.down*(q.ash?.28f:16)*dt;
                var delta=q.v*dt;
                if(!q.ash && Physics.Raycast(q.t.position,delta,out var h,delta.magnitude+.016f,1)){
                    if(q.marked&&!q.bounced){ Mark(h.point,h.normal,.39f);sound.Sound(Noise.Fall,.32f,h.point); }
                    q.t.position=h.point+h.normal*.025f;
                    if(q.bounced){q.age=-1;q.t.gameObject.SetActive(false);continue;}
                    q.v=Vector3.Reflect(q.v,h.normal)*.28f;q.bounced=true;
                }else q.t.position+=delta;
                q.t.Rotate(q.omega*dt,Space.World);
                if(q.ash)q.t.localScale*=1+dt*1.35f;
            }
        }
    }

    public sealed class Figure {
        public readonly Transform root,head,torso,hip,mouth,neck;
        public Transform[] arm=new Transform[2],fore=new Transform[2],thigh=new Transform[2],shin=new Transform[2],foot=new Transform[2],hand=new Transform[2];
        public readonly Transform[] zones;
        public readonly Transform[] ribs=new Transform[6];
        public readonly bool heavy,self;
        readonly Transform[] folds=new Transform[3];
        public Figure(Sculpt a,Transform parent,bool owner,bool wide){
            self=owner;heavy=wide;
            root=Node(owner?"Хозяин":wide?"Тяжёлый":"Бегущий",parent);
            head=Node("Маска",root);mouth=a.Mask(head,owner,wide);
            neck=a.Bone(root,Shadow);
            hip=a.Part(root,Charcoal,default,V(wide?.58f:.394f,.28f,.297f));
            torso=Node("Грудь",root);
            a.Part(torso,Coat,default,V(wide?.816f:.537f,.718f,wide?.52f:.384f),Cut.Chest);
            a.Part(torso,Leather,V(0,-.213f,0),V(wide?.597f:.388f,.083f,.332f),Cut.Pin);
            if(!self){
                a.Part(torso,Charcoal,V(0,.229f,-.054f),V(wide?.72f:.487f,.229f,.401f),Cut.Hand,V(-16,0,9));
                a.Part(torso,Leather,V(0,.217f,.009f),V(wide?.72f:.468f,.124f,.453f),Cut.Sleeve,V(-17,5,-11));
                a.Part(torso,Ink,V(.031f,.183f,.135f),V(.184f,.379f,.09f),Cut.Tendon,V(10,2,-33));
                a.Part(torso,wide?Gold:Blood,V(.085f,.206f,.177f),V(.102f,.295f,.085f),Cut.Tendon,V(13,0,-50));
                for(int line=0;line<5;line++){
                    a.Part(torso,line%2==0?Ink:Leather,V(.02f,.114f-.067f*line,.166f-.011f*line),V(.036f,.38f,.06f),Cut.Shard,V(0,-4,52+8*line));
                }
            }
            for(int i=0;i<3;i++)folds[i]=a.Part(torso,Ink,V(0,.15f-.083f*i,-.131f),V(.382f,.076f,.116f),Cut.Tendon,V(0,0,i*6-7));
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;
                a.Part(torso,wide?Gold:Ash,V((wide?.244f:.142f)*s,.079f,wide?.171f:.12f),
                    V(wide?.103f:.058f,.414f,.047f),Cut.Knuckle,V(8,0,-s*16));
                for(int j=0;j<3;j++){
                    var t=ribs[3*i+j]=a.Part(torso,Horn,V(.08f*s,.162f-.076f*j,.146f),V(.036f,.23f,.044f),Cut.Scythe,V(6,0,-s*70));
                    t.gameObject.SetActive(false);
                }
                arm[i]=a.Bone(root,self?Skin:wide?Leather:Coat,self?Cut.Tendon:Cut.Sleeve);
                fore[i]=a.Bone(root,self?Skin:wide?Shadow:Leather);
                if(self){
                    a.Part(fore[i],Leather,V(0,.271f,0),V(.743f,.109f,.682f),Cut.Pin);
                    a.Part(fore[i],Shadow,V(0,.351f,0),V(.687f,.043f,.626f),Cut.Pin);
                }
                hand[i]=a.Bone(root,self?Skin:Shadow,Cut.Jaw);
                hand[i].gameObject.SetActive(!self);
                thigh[i]=a.Bone(root,Coat,Cut.Sleeve);shin[i]=a.Bone(root,Charcoal,Cut.Calf);
                foot[i]=a.Bone(root,Ink,Cut.Foot);
                if(!self){
                    a.Part(arm[i],wide?Gold:Blood,V(0,-.136f,0),V(1.047f,.186f,1.05f),Cut.Pin);
                    a.Part(arm[i],Charcoal,V(0,-.325f,0),V(1.16f,.64f,1.08f),Cut.Jaw);
                    a.Part(fore[i],Ink,V(0,.156f,0),V(1,.352f,1.02f),Cut.Sleeve);
                    for(int d=0;d<3;d++)a.Part(hand[i],Leather,V(.25f-d*.25f,-.21f,.197f),V(.31f,.71f,.64f),Cut.Knuckle,V(-24,0,-6));
                }
            }
            if(self)foreach(var r in head.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            zones=new[]{torso,head,arm[0],arm[1],fore[0],fore[1],thigh[0],thigh[1],shin[0],shin[1],hip,mouth};
        }
        public void BodyPose(Vector3 p,Quaternion chest,Quaternion legs,float phase,float run,float dip,float lean,float tilt,float action,bool stagger,bool crouch=false,float strike=0){
            float bounce=Abs(Cos(phase))*.049f*run;
            float pelvis=(heavy?.79f:.914f)-dip*.69f+bounce;
            var center=p+Vector3.up*pelvis+legs*V(-Cos(phase)*run*.031f,0,0);
            hip.SetPositionAndRotation(center,legs*Quaternion.Euler(0,Sin(phase)*7*run,0));
            var rotation=chest*Quaternion.Euler(lean,-Sin(phase)*11*run,tilt);
            var spine=center+rotation*V(0,.335f,0);
            torso.SetPositionAndRotation(spine,rotation);
            var skull=spine+rotation*V(0,.39f,stagger?.162f:.059f);
            head.SetPositionAndRotation(skull,rotation*Quaternion.Euler(stagger?28:-lean*.5f,stagger?17:0,tilt*.6f));
            Span(neck,spine+rotation*Vector3.up*.218f,skull,.157f);
            for(int j=0;j<3;j++)folds[j].localEulerAngles=V(0,0,j*6-7+Sin(phase*.4f+j)*6);
            for(int i=0;i<2;i++){
                int s=i==0?-1:1;
                // Constant-speed stance, quicker return. Keep the planted heel
                // moving opposite the hips until the trailing toe lifts.
                float u=Repeat(phase/(2*PI)+.25f+(i==0?.5f:0),1);
                float stride=(u<.5f?SmoothStep(-1,1,u*2):3-4*u)*run;
                float raise=u<.5f?Sin(u*PI*2)*run:0;
                var socket=center+legs*V(s*.117f,0,0);
                var heel=p+legs*V(s*(heavy?.29f:.159f),.094f+raise*.249f,
                    crouch?.686f:(stride*(self?.443f:heavy?.603f:.546f)+(stagger?s*.33f:.025f)));
                var knee=(socket+heel)*.5f+legs*V(.044f*s,-.024f,.112f+raise*.23f+dip*.48f);
                Span(thigh[i],socket,knee,heavy?.294f:.239f);
                Span(shin[i],knee,heel,heavy?.217f:.168f);
                foot[i].SetPositionAndRotation(heel+legs*V(0,0,.065f),legs*Quaternion.Euler(88-26*raise,8*s,0));
                foot[i].localScale=V(.152f,.317f,.143f);
                if(self)continue;
                var shoulder=spine+rotation*V((heavy?.378f:.242f)*s,.184f,0);
                var elbow=shoulder+rotation*V((heavy?.21f:.078f)*s,-.29f+action*.28f,-.076f-.186f*stride);
                var fist=elbow+rotation*V(-s*.089f,-.216f+action*.481f,.272f-.176f*stride-action*.354f);
                float guard=Clamp01(action),sweep=Clamp01(-action);
                if(action>0){
                    elbow=Vector3.Lerp(elbow,shoulder+rotation*V(s*.338f,.082f,s>0?-.18f:.213f),guard);
                    fist=Vector3.Lerp(fist,elbow+rotation*V(-s*.158f,.246f,s>0?-.052f:.231f),guard);
                }
                sweep=Max(sweep,strike);
                if(sweep>0){
                    elbow=Vector3.Lerp(elbow,shoulder+rotation*V(.11f*s,-.133f,s>0?.343f:-.23f),sweep);
                    fist=Vector3.Lerp(fist,shoulder+rotation*V(-s*.19f,-.08f,s>0?.742f:-.37f),sweep);
                }
                if(stagger)fist=elbow+rotation*V(.066f*s,-.357f,.059f);
                Span(arm[i],shoulder,elbow,heavy?.291f:.202f);
                Span(fore[i],elbow,fist,heavy?.216f:.152f);
                hand[i].SetPositionAndRotation(fist,rotation);hand[i].localScale=V(.133f,.182f,.134f);
            }
        }
    }
}
