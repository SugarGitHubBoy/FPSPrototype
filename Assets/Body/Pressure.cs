using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Pigment;
using static Body.Sculpt;

namespace Body {
    // All four phases count towards the same two-attacker limit as a punch.
    public enum Approach { None, Plant, Charge, Crouch, Dive }

    public sealed partial class Rival {
        public Approach ApproachState { get; private set; }
        public bool Attacking => state.Alive && (wind>0 || ApproachState!=Approach.None);
        public bool Incoming => ApproachState==Approach.Charge || ApproachState==Approach.Dive && gravity<0 ||
            wind>0 && wind<=.185f;
        const float BraceTime=.62f, CrouchTime=.42f, HangTime=.68f;
        float attackTimer, rushDelay, rushSpeed, rebounding, settle;
        Vector3 breakaway;
        readonly Transform[] tails=new Transform[2];

        void Dress(Sculpt art){
            for(int i=0;i<2;i++) {
                int s=i==0?-1:1;
                if(high){
                    // Frayed strips trailing from the collar follow the arc in flight.
                    tails[i]=Node("Полы",rig.torso,V(.18f*s,.218f,-.137f));
                    art.Part(tails[i],Ink,V(0,-.382f,0),V(.204f,.94f,.065f),Cut.Plume,V(0,0,180));
                    art.Part(tails[i],Rose,V(.047f*s,-.39f,0),V(.047f,.85f,.076f),Cut.Shard);
                    art.Part(rig.head,Horn,V(.139f*s,.173f,-.035f),V(.074f,.344f,.091f),Cut.Scythe,V(-28,0,-s*27));
                }else if(state.heavy){
                    art.Part(rig.torso,Ink,V(.367f*s,.184f,0),V(.39f,.39f,.505f),Cut.Hood,V(-7,0,-s*21));
                    for(int n=0;n<3;n++)art.Part(rig.torso,n==0?Gold:Leather,V(s*(.313f+.059f*n),.204f,.197f),
                        V(.059f,.405f-.04f*n,.096f),Cut.Knuckle,V(8,0,-s*24));
                }
            }
        }
        void ResetPressure(){
            ApproachState=Approach.None;
            attackTimer=rushDelay=rushSpeed=rebounding=settle=0;
        }
        void Interrupt(){
            if(ApproachState!=Approach.None){
                ApproachState=Approach.None;rushDelay=2.2f;
                gravity=Min(gravity,0);
            }
            rebounding=0;
        }
        bool BeginApproach(Vector3 player,Vector3 diff,float distance,ref int attacking){
            bool heavy=state.heavy;
            if((!heavy&&!high) || !state.intact || wait>0 || rushDelay>0 || gravity!=0 || leaping ||
                attacking>=2 || distance<2.58f || distance>(heavy?5.8f:5.25f) || Abs(player.y-pos.y)>.48f)return false;
            var dir=diff.normalized;
            // Do not wind up through a wall, into a beam, or across a ledge.
            if(Physics.SphereCast(pos+Vector3.up*.92f,.37f,dir,out _,distance,1))return false;
            for(int i=1;i<=3;i++){
                var foot=pos+diff*(i/4f);
                if(!Physics.Raycast(foot+Vector3.up*.45f,Vector3.down,.96f,1))return false;
                if(high && Physics.SphereCast(foot+Vector3.up*.62f,.34f,Vector3.up,out _,2.33f,1))return false;
            }
            attackPoint=player;heading=dir;rot=Quaternion.LookRotation(dir);
            ApproachState=heavy?Approach.Plant:Approach.Crouch;
            attackTimer=heavy?BraceTime:CrouchTime;
            rushSpeed=heavy?9.8f:(distance-.65f)/HangTime;
            g.sfx.Sound(heavy?Noise.Land:Noise.Drag,.92f,pos);
            attacking++;
            return true;
        }
        Vector3 AdvanceApproach(float dt){
            attackTimer-=dt;
            if(ApproachState==Approach.Plant || ApproachState==Approach.Crouch){
                if(attackTimer>0)return default;
                if(state.heavy){
                    ApproachState=Approach.Charge;
                    attackTimer=(Flat(attackPoint-pos).magnitude+.66f)/rushSpeed;
                }else{
                    ApproachState=Approach.Dive;attackTimer=HangTime;
                    gravity=19*HangTime*.5f+(attackPoint.y-pos.y)/HangTime;
                    leaping=true;
                }
                g.sfx.Sound(Noise.Rush,.87f,pos);
            }
            return heading*rushSpeed;
        }
        void ResolveApproach(Vector3 old,Vector3 player,float dt){
            if(ApproachState!=Approach.Charge && ApproachState!=Approach.Dive)return;
            bool heavy=state.heavy;
            if(!heavy && leaping && attackTimer>-.33f)return;
            var path=Flat(pos-old);
            float at=Clamp01(Vector3.Dot(Flat(player-old),path)/Max(.000001f,path.sqrMagnitude));
            var contact=heavy?old+path*at:pos;
            float radius=heavy?1.06f:1.41f;
            bool hit=Flat(player-contact).sqrMagnitude<radius*radius && Abs(player.y-pos.y)<.96f &&
                !Physics.Linecast(pos+Vector3.up*.74f,player+Vector3.up*.86f,1);
            if(heavy && !hit && attackTimer>0 && Vector3.Dot(path,heading)>rushSpeed*dt*.36f)return;
            ApproachState=Approach.None;rushDelay=3.12f;wait=heavy?1.12f:.91f;settle=.31f;
            var ground=pos+Vector3.up*.098f;
            g.bits.Burst(ground,Vector3.up,heavy?.76f:.58f,false);
            g.sfx.Sound(Noise.Land,.96f,ground);
            if(hit && !g.motor.Dodging)g.Damage();
            else{
                bool precise=g.motor.JustDodged;
                state.Stagger(g.fight.now,precise?500:heavy?900:690);
                state.counter=precise;state.kneeling=!precise;
                g.sfx.Sound(precise?Noise.Click:Noise.Sigh,.84f,Chest);
            }
        }
        public void Deflect(Vector3 dir){
            // Preserve the line of approach even when aiming at a swaying
            // mask. A glancing punch can still steer the returning body.
            breakaway=Vector3.Lerp(-heading,Flat(dir).normalized,.32f).normalized;
            rebounding=.24f;knock=default;
            state.Stagger(g.fight.now,1180);
            g.sfx.Sound(Noise.Crack,.94f,Chest);
        }
        void CheckRebound(Vector3 old,float dt){
            var path=Flat(pos-old);
            rebounding=Max(0,rebounding-dt);
            if(Vector3.Dot(path,breakaway)<dt*2.35f){
                rebounding=0;state.kneeling=true;
                g.sfx.Sound(Noise.Land,.85f,Chest);
                g.bits.Burst(Chest,-breakaway,.56f,false);
                return;
            }
            foreach(var other in g.foes){
                if(other==this || !other.state.Alive || other.state==g.fight.focus || other.state==g.fight.grip)continue;
                var offset=other.pos-old;
                float proj=Vector3.Dot(offset,path);
                if(proj<=0 || Abs(offset.y)>1.15f)continue;
                var nearest=old+path*Clamp01(proj/Max(.000001f,path.sqrMagnitude));
                if(Flat(other.pos-nearest).sqrMagnitude>.79f || Physics.Linecast(Chest,other.Chest,1))continue;
                rebounding=0;state.kneeling=true;
                other.Hit(breakaway,false,1);
                other.state.Stagger(g.fight.now,740);other.state.kneeling=true;
                g.bits.Burst((other.Chest+Chest)*.5f,-breakaway,.83f,false);
                g.sfx.Sound(Noise.Land,.91f,other.Chest);
                break;
            }
        }
        void PressurePose(ref float dip,ref float lean,ref float tilt,ref float guard){
            float crouch=0;
            switch(ApproachState){
                case Approach.Plant:
                    crouch=SmoothStep(0,1,1-attackTimer/BraceTime);
                    dip=.075f+.28f*crouch;lean=13+29*crouch;tilt=-21*crouch;guard=.82f*crouch;
                    break;
                case Approach.Charge:dip=.18f;lean=47;tilt=-23;guard=.96f;break;
                case Approach.Crouch:
                    crouch=SmoothStep(0,1,1-attackTimer/CrouchTime);
                    dip=.68f*crouch;lean=24+28*crouch;tilt=9*crouch;guard=.21f*crouch;
                    break;
                case Approach.Dive:
                    float u=Clamp01(1-attackTimer/HangTime);
                    dip=.32f*Sin(u*PI);lean=Lerp(-22,55,u);tilt=-15*Sin(u*PI);guard=1;
                    break;
                default:
                    dip+=.43f*settle/.31f;lean+=24*settle/.31f;
                    if(rebounding>0){lean=-43;tilt=sideKick*29;}
                    break;
            }
        }
        void CoatAndDive(){
            if(!high)return;
            float arc=ApproachState==Approach.Dive?Clamp01(1-attackTimer/HangTime):0;
            float fly=Sin(arc*PI);
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                tails[i].localEulerAngles=V(27+gait*38+fly*62+Sin(g.clock*8+s)*6,0,s*(19+32*fly));
                if(ApproachState!=Approach.Dive)continue;
                var socket=rig.hip.position+rot*V(s*.114f,0,0);
                var knee=socket+rot*V(s*.13f,-.37f+.34f*fly,.16f+fly*(i==0?.25f:.06f));
                var heel=knee+rot*V(0,-.38f+.11f*fly,-.11f-.31f*fly);
                Span(rig.thigh[i],socket,knee,.239f);Span(rig.shin[i],knee,heel,.168f);
                rig.foot[i].SetPositionAndRotation(heel,rot*Quaternion.Euler(82-fly*65,9*s,0));
                var shoulder=rig.torso.TransformPoint(.244f*s,.17f,0);
                var elbow=shoulder+rot*V(.25f*s,.18f-.32f*arc,-.17f+.31f*arc);
                var hand=elbow+rot*V(.14f*s,.27f-.48f*arc,.16f);
                Span(rig.arm[i],shoulder,elbow,.202f);Span(rig.fore[i],elbow,hand,.152f);
                rig.hand[i].position=hand;
            }
        }
    }
}
