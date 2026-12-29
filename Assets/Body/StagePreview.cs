#if UNITY_EDITOR
using UnityEngine;
using static Body.Sculpt;
namespace Body {
    public sealed partial class Pool {
        // Rehearsal bypasses the entry geometry, but uses the scene's actual
        // contact, rig, audio, break, recovery and release code.
        public bool VerifyStages(){
            bool pass=true;
            foreach(var q in cues){
                var id=q.source.id;
                StagePreview(id);
                for(int i=0;i<84;i++)Run(1f/60,epoch+(i+1)/60.0);
                bool ok=LastCue==id && !foes[0].state.Alive && fight.last!=Path.None && fight.grip==null;
                Debug.Log($"STAGE cue={id} result={LastCue} route={fight.last} pass={ok}");
                pass&=ok;
            }
            return VerifyInputs() && VerifyCombat() && VerifyPressure() && pass;
        }
        bool VerifyInputs(){
            bool pass=true;
            var old=controls.o;
            controls.review=true;
            controls.o=new Options();
            try{
                foreach(var fps in new[]{30,60,144}){
                    rate=fps;
                    int span=rate*7/4;
                    for(frame=0;frame<takes.Length*span;frame++){
                        ReviewMoves();
                        Run(1f/rate,reviewTime);
                        controls.edges.Clear();controls.look=Vector2.zero;
                        if(frame%span!=span-1)continue;
                        var expected=takes[frame/span];
                        bool ok=LastCue==expected && !foes[0].state.Alive && fight.life==4;
                        if(expected=="T06")ok&=foes[1].state.hp==3 && foes[1].state.kneeling;
                        Debug.Log($"CHAIN fps={fps} expected={expected} actual={LastCue} life={fight.life} pass={ok}");
                        pass&=ok;
                    }
                }
            }finally{
                controls.o=old;
                controls.review=false;frame=0;ResetRun();
            }
            return pass;
        }
        bool VerifyPressure(){
            var old=controls.o;
            controls.review=true;controls.o=new Options();
            bool all=true;
            void Check(string name,bool ok){
                Debug.Log($"ENCOUNTER fps={rate} case={name} pass={ok}");all&=ok;
            }
            void Step(int i){
                Run(1f/rate,epoch+(double)i/rate);
                controls.edges.Clear();controls.look=Vector2.zero;
            }
            try{
                foreach(var fps in new[]{30,60,144}){
                    rate=fps;
                    foreach(int role in new[]{2,3}){
                        var a=SetLane(role,false);
                        bool warning=false,release=false;
                        int hits=0;
                        for(int i=1;i<=rate*2;i++){
                            int life=fight.life;Step(i);
                            if(a.ApproachState==(role==2?Approach.Crouch:Approach.Plant))warning=true;
                            if(a.ApproachState==(role==2?Approach.Dive:Approach.Charge))release=true;
                            if(life>fight.life)hits++;
                        }
                        Check(role==2?"dive":"rush",warning && release && hits==1 && fight.life==3);
                    }
                    var rival=SetLane(3,false);
                    for(int i=1;i<=rate*2;i++){
                        if(i==rate/2)Strike(false);
                        Step(i);
                    }
                    Check("interrupt-before-charge",!rival.Attacking && rival.state.hp==4 && fight.life==4);
                    SetLane(3,false);
                    foes[2].Deploy(lane+V(3.41f,0,1.35f),1,0);
                    foes[5].Deploy(lane+V(-3.41f,0,1.35f),1,0);
                    int peak=0;
                    for(int i=1;i<=rate*2;i++){
                        Step(i);
                        int count=0;foreach(var foe in foes)if(foe.Attacking)count++;
                        peak=Mathf.Max(peak,count);
                    }
                    Check("two-attacker-limit",peak==2);
                    Duel(1);Step(1);
                    Check("duel-solo",Trial==1 && foes[3].state.Alive && !foes[0].rig.root.gameObject.activeSelf && !Won);
                    foes[3].state.hp=0;foes[3].End("",Vector3.forward);
                    for(int i=2;i<=rate*2;i++)Step(i);
                    Check("duel-next",Trial==2 && foes[2].state.Alive && !foes[3].state.Alive);
                    Duel(4);Step(1);
                    Check("duel-pair",Trial==4 && foes[3].state.Alive && foes[1].state.Alive);
                    ResetRun(false,true);
                    Check("duel-exit",Trial==0 && Wave==1 && System.Array.TrueForAll(foes,x=>x.state.Alive && x.rig.root.gameObject.activeSelf));
                    bool collision=false;
                    for(frame=0;frame<9*rate;frame++){
                        ReviewPressure();Step(frame%(3*rate));
                        if(foes[1].state.kneeling && foes[1].state.hp==3 && foes[1].state.Open(fight.now))collision=true;
                        if(frame%(3*rate)!=3*rate-1)continue;
                        int take=frame/(3*rate);
                        if(take==2){
                            Debug.Log($"COUNTER fps={rate} start={lane} heavy={foes[3].pos} next={foes[1].pos} collides={collision}");
                            Check("counter-hits-neighbour",counters==1 && collision && fight.life==4);
                        }
                        else Check(take==0?"sidestep":"dive-miss",fight.life==4 && LastCue=="R03");
                    }
                }
            }finally{
                controls.review=false;controls.o=old;frame=0;ResetRun();
            }
            return all;
        }
        bool VerifyCombat(){
            bool pass=true;
            void Check(string name,bool value){
                Debug.Log($"COMBAT {name} pass={value}");pass&=value;
            }
            var a=foes[0];
            ResetRun();
            a.Deploy(V(0,0,6.42f),1,4);
            Strike(true);
            for(int i=1;i<=5;i++)Run(.016f,epoch+i*.016);
            Check("no damage on wind-up",a.state.hp==3);
            for(int i=6;i<=9;i++)Run(.016f,epoch+i*.016);
            Check("exactly one melee contact",impacts==1 && a.state.hp==1);
            ResetRun();
            a.Deploy(V(0,0,6.42f),1,4);
            Strike(true);
            Run(.04f,epoch+.04);
            a.Deploy(V(0,0,9),1,4);
            for(int i=2;i<=5;i++)Run(.04f,epoch+i*.04);
            Check("swing misses retreating target",impacts==0 && a.state.hp==3);
            ResetRun();
            motor.Respawn(V(0,.026f,2.1f));
            door.position=doorBase;Physics.SyncTransforms();
            Strike(false);
            Check("closed door blocks fire",pulses==1 && impacts==0);
            ResetRun();Physics.SyncTransforms();
            a.Deploy(V(0,0,8),1,4);
            foes[1].Deploy(V(0,0,10),1,4);
            motor.eye.transform.LookAt(a.rig.head.position);
            Strike(false);
            Check("mask, single nearest victim",impacts==1 && !a.state.Alive && foes[1].state.hp==3);
            Check("head released",a.rig.head.parent==transform);
            ResetRun();a.Sever(4,Vector3.forward);
            Check("damaged forearm",!a.state.intact && !a.rig.fore[0].gameObject.activeSelf);
            ResetRun();
            Check("reset restores rig",a.rig.head.parent==a.rig.root && a.state.intact && a.rig.fore[0].gameObject.activeSelf);
            StagePreview("T06");
            var second=foes[1];
            for(int i=1;i<=16;i++)Run(1f/60,epoch+i/60.0);
            Check("throw in flight",LastCue=="T06" && second.state.hp==3 && !second.state.Open(fight.now));
            for(int i=17;i<=39;i++)Run(1f/60,epoch+i/60.0);
            Check("throw staggers without damage",second.state.hp==3 && second.state.kneeling && second.state.Open(fight.now));
            StagePreview("T06");
            for(int i=1;i<=16;i++)Run(1f/60,epoch+i/60.0);
            second.Deploy(V(2,0,10),1,4);
            for(int i=17;i<=48;i++)Run(1f/60,epoch+i/60.0);
            Check("throw misses moving neighbour",!second.state.Open(fight.now));
            ResetRun();
            Check("split restores joints",a.rig.arm[0].parent==a.rig.root && a.rig.hand[1].parent==a.rig.root);
            StagePreview("R06");
            for(int i=1;i<=19;i++)Run(1f/60,epoch+i/60.0);
            Check("face lifted separately",a.rig.mouth.parent.parent==transform && a.rig.head.parent==a.rig.root);
            ResetRun();
            Check("mask restored",a.rig.mouth.parent.parent==a.rig.head && a.rig.mouth.parent.localPosition==Vector3.zero);
            ResetRun(false,true);
            int total=GetComponentsInChildren<Transform>(true).Length;
            for(int i=0;i<20;i++){
                foreach(var f in foes){f.state.hp=0;f.End(i%2==0?"mask":"D01",Vector3.forward);}
                RepeatWave(1.7f);
            }
            Check("20 waves reuse actors and audio",Wave==21 && GetComponentsInChildren<Transform>(true).Length==total &&
                GetComponentsInChildren<AudioSource>().Length==26 && a.state.Alive && a.rig.head.parent==a.rig.root);
            ResetRun();
            return pass;
        }
        public void StagePreview(string id){
            Pause(false);ResetRun();
            var actor=foes[0];
            actor.Deploy(V(0,0,6.21f),1,4);
            if(id=="T06")foes[1].Deploy(V(2.21f,0,7.19f),1,4);
            if(id=="H07")motor.Respawn(V(0,.64f,4.84f));
            fight.sliding=id is "R05" or "T04" or "H03";fight.sprint=id is "H01" or "L01";
            fight.still=id is "H04" or "L03";fight.airborne=id=="H07";fight.retreat=id=="R06";
            var target=actor.state;target.wall=id=="L06";target.Stagger(0,950,id is "R05" or "R06");
            target.kneeling=id=="R03";target.counter=id=="H02";
            bool contest=id.StartsWith("T") || id=="D01";
            if(contest || id.StartsWith("L"))fight.Edge(Command.Grasp,0);
            if(contest || id is "R01" or "R03")fight.Edge(Command.Hunger,0);
            if(id is not ("D01" or "R01" or "R03"))fight.Edge(Command.Finish,0);
        }
    }
}
#endif
