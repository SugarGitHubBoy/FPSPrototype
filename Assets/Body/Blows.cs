using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Sculpt;
namespace Body {
    // Animate the draw and follow-through on the same clock as the hit test.
    // The target may leave reach before contact. Looking around is always live.
    public sealed partial class Pool {
        const float ContactAt=.105f, Duration=.38f;
        float pending,previousSwing;
        bool striking,queuedHand;
        public float jab, recoil, gripMiss, biteMiss;
        public int hand;
        public Vector3 fistPoint,rayEnd;
        public bool newShot;
        public bool connected,sweep;
        public int impacts, pulses, punches, counters;
        public float parry;
        void ResetBlows() {
            pending=jab=recoil=gripMiss=biteMiss=previousSwing=0; hand=1;
            sweep=newShot=striking=connected=false;impacts=pulses=punches=counters=0;parry=0;
        }
        void Strike(bool touch) {
            if(hitWait>.13f || !fight.HandsFree)return;
            queuedHand=touch;pending=.14f;
            TryAttack();
        }
        void TryAttack(){
            if(pending<=0 || hitWait>0 || !fight.HandsFree || (queuedHand && motor.Dodging))return;
            pending=0;
            melee=queuedHand;sweep=melee && motor.Sliding;
            connected=false;
            striking=melee;
            if(melee){
                hand=hitWait>-.31f?-hand:1;
                swing=Duration; hitWait=.326f;
                sfx.Sound(Noise.Rush,.55f,null,hand*.3f);punches++;
            } else {
                hand=1; swing=.223f; hitWait=.207f;
                sfx.Sound(Noise.Pulse,.93f);pulses++;ResolveBlow(false);
            }
        }
        Target WithinReach(){
            if(fight.grip!=null&&!fight.Dispute && Reach(fight.grip,2.42f))return fight.grip;
            var f=Pick(2.42f,false);
            if(f!=null && Vector3.Dot(motor.Sight.direction,(Point(f)-motor.Sight.origin).normalized)<.59f)return null;
            return f;
        }
        void Blows(float dt){
            previousSwing=swing;parry=Max(0,parry-dt);
            swing=Max(0,swing-dt);
            gripMiss=Max(0,gripMiss-dt);
            biteMiss=Max(0,biteMiss-dt);
            if(!fight.HandsFree || (motor.DodgePressed && melee)){striking=connected=false;pending=swing=0;}
            if(striking && previousSwing>Duration-ContactAt && swing<=Duration-ContactAt){
                striking=false; ResolveBlow(true);
            }
            if(pending>0){TryAttack();pending-=dt;}
            if(controls.Is(KeyId.Shot) && hitWait<=0)Strike(false);
            if(controls.Is(KeyId.Hit) && hitWait<=0)Strike(true);
            float age=Duration-swing;
            float retract=connected?.184f:.128f;
            jab=melee?SmoothStep(0,1,InverseLerp(.021f,ContactAt,age))*(1-SmoothStep(0,1,InverseLerp(retract,Duration,age))):0;
            recoil=!melee?SmoothStep(0,1,swing/.195f):0;
            if(striking) {
                var f=WithinReach();
                fistPoint=f!=null?(sweep?foes[f.id].rig.shin[0].position:foes[f.id].Chest):motor.Sight.GetPoint(.82f);
            }
        }
        void ResolveBlow(bool touch) {
            var ray=motor.Sight;
            float best=Physics.Raycast(ray,out var wall,53,1)?wall.distance:53;
            int zone=0;
            Target f=null;
            if(touch)f=WithinReach();
            else for(int pass=0;pass<2 && f==null;pass++)foreach(var a in foes) {
                if(!a.state.Alive)continue;
                for(int i=0;i<a.rig.zones.Length-1;i++){
                    var t=a.rig.zones[i]; if(!t.gameObject.activeSelf)continue;
                    var size=i==0?V(a.state.heavy?.75f:.52f,.68f,.44f):i==1?V(.302f,.354f,.32f):t.localScale;
                    // Test in oriented body space so a bent arm doesn't leave an invisible vertical hitbox.
                    var inv=Quaternion.Inverse(t.rotation);
                    var local=new Ray(inv*(ray.origin-t.position),inv*ray.direction);
                    // Exact surface first. Give unobstructed edge grazes the
                    // same width as the visible burst, including at the shoulder.
                    var pad=pass==0?.02f:i==0?.31f:.16f;
                    var b=new Bounds(Vector3.zero,size+Vector3.one*pad);
                    if(b.IntersectRay(local,out float d)&&d<best && !Physics.Linecast(ray.origin,t.position,1)){
                        zone=pass==1 && i==1?0:i;best=d;f=a.state;
                    }
                }
            }
            Vector3 point=ray.GetPoint(best);
            if(!touch){
                motor.Kick(-2.87f,pulses%2==0?1.33f:-1.55f,.019f,2.1f);
                newShot=true;rayEnd=point;
            }
            if(f==null){
                fistPoint=ray.GetPoint(.86f);
                if(best<(touch?.96f:52.98f)){
                    bits.Burst(point+wall.normal*.052f,wall.normal,.55f,false);
                    sfx.Sound(Noise.Click,.45f,point);
                    if(touch)motor.Kick(-1.4f,hand*1.6f,.027f,.74f);
                } else if(touch)motor.Kick(1,-hand*.77f,-.008f,.5f);
                return;
            }
            var actor=foes[f.id];
            if(touch){
                if(sweep){zone=8;point=actor.rig.shin[0].position;}
                else point=actor.Chest-ray.direction*(f.heavy?.25f:.185f);
            }
            fistPoint=point;connected=true;impacts++;
            f.Stagger(fight.now);
            f.kneeling=zone>=6 && zone<=9;
            f.hp-=touch?2:zone==1?3:1;
            bool counter=touch && !sweep && actor.Incoming && f.Alive;
            actor.Hit(ray.direction,touch,hand,zone);
            if(counter){
                counters++;parry=.275f;
                actor.Deflect(ray.direction);
                motor.Kick(1.76f,-hand*5.61f,-.04f,3.8f);
            }
            bits.Spray(point,ray.direction,!f.Alive,zone==1);
            sfx.Sound(Noise.Rend,!f.Alive?.84f:.44f,point);
            float power=touch?1.06f:.71f;
            if(touch && sweep){motor.Kick(1.6f,3.2f,-.031f,2.12f);sfx.Sound(Noise.Land,.68f,point);}
            else if(touch)motor.Kick(-2.87f,hand*3.43f,.045f,2.65f);
            bits.Burst(point,-ray.direction,power,true);
            bits.Emit(point,ray.direction*.88f+motor.eye.transform.right*(hand*.7f));
            sfx.Sound(Noise.Strike,touch?.92f:.72f,point);
            if(touch)sfx.Sound(Noise.Bone,.56f,null,.16f*hand);
            if(!touch)actor.Sever(zone,ray.direction);
            if(!f.Alive){
                if(zone==1)sfx.Sound(Noise.Crack,.76f,point);
                bits.Emit(point,ray.direction*3.17f,true);
                actor.End(zone==1?"mask":"",ray.direction);
            }
        }
    }
}
