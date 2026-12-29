using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Sculpt;
using UnityEngine.InputSystem;
namespace Body {
    public sealed partial class Pool {
        public Contact fight {get;private set;}
        public Rival[] foes {get;private set;}
        public Resonance sfx {get;private set;}
        public Splinters bits {get;private set;}
        public Controls controls {get;private set;}
        public float clock,latch,puff,swing,Nearby;
        public bool picked,burning,melee,awake;
        public bool Won=>lift>0;
        int attempt;
        float lift,step,hitWait,invul,breath,dead;
        bool smokeInput,ground,restart,useRequested;
        double epoch,stop,smokeStart;
        Vector3 doorBase,gateBase;
        Sculpt art;
        Host host;
        int layerMask;
        public string LastCue {get;private set;}
        public Vector3 Point(Target f)=>f==null?motor.Sight.GetPoint(1):foes[f.id].Center;
        public long Millis(double t)=>(long)System.Math.Round((t-epoch)*1000);
        void Start(){
            layerMask=lens.cullingMask;
            Application.targetFrameRate=144;
            controls=new Controls();
            art=new Sculpt(this);sfx=new Resonance(transform,controls.o);
            bits=new Splinters(art,sfx);host=new Host(art);
            foes=new Rival[places.Length];for(int i=0;i<foes.Length;i++)foes[i]=new Rival(art,i);
            doorBase=door.position;gateBase=gate.position;
            ReviewBegin();
            logPlay=!controls.review && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-bodyTrace")>=0;
            bool arena=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-bodyArena")>=0;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-bodyDuel")>=0)Duel(1);
            else ResetRun(!arena,arena);
        }
        public void ResetRun(bool intro=false,bool waves=false){
            Trial=0;Wave=0;awake=!intro;
            epoch=Time.realtimeSinceStartupAsDouble;
            fight=new Contact{attempt=++attempt,Reach=Reach,Pick=Pick,Neighbour=Neighbour,Signal=Signal,Break=Break};
            foreach(var cue in cues)fight.cues.Add(cue.source.id,cue);
            picked=burning=!intro;smokeInput=restart=ground=useRequested=false;ResetBlows();LastCue="";
            clock=intro?0:2;latch=intro?0:3;
            lift=step=hitWait=invul=dead=puff=swing=0;breath=2.7f;
            lens.cullingMask=intro?0:layerMask;lens.backgroundColor=Color.black;
            kit.SetActive(intro);gate.position=gateBase;door.position=doorBase+(intro?0:3.34f)*Vector3.up;
            motor.Respawn(V(0,.026f,intro?0:4.84f));if(intro)motor.Drive(0,Vector2.zero,new Vector2(0,-12),false,false,false,false,false,false,false);bits.Clear();sfx.Clear();host.Reset();
            if(waves){
                motor.Respawn(V(8.4f,-2.974f,16.2f));StartWave();
            }else foreach(var f in foes)f.Reset();
            controls.Clear();controls.RestoreHeld();
            if(intro){sfx.Sound(Noise.Breath,.61f);sfx.Sound(Noise.Cloth,.29f);}
        }
        bool Reach(Target f,float limit) {
            var p=motor.transform.position+Vector3.up*(motor.Low?.61f:1.13f);
            var q=Point(f);
            if((p-q).sqrMagnitude>limit*limit || Physics.Linecast(p,q,1))return false;
            foreach(int side in sides){
                if(side<0 && f!=fight.grip && (fight.route==Path.Hunger||fight.route==Path.Assisted))continue;
                var origin=p+motor.eye.transform.right*(side*.178f);
                if(Physics.Linecast(p,origin,1)||Physics.Linecast(origin,q,1))return false;
            }
            return true;
        }
        readonly int[] sides={-1,1};
        Target Pick(float range,bool mustOpen) {
            Target best=null;float score=-1,near=999;var ray=motor.Sight;
            foreach(var actor in foes){
                var f=actor.state;
                if(!f.Alive || (mustOpen && !f.Open(fight.now)) || !Reach(f,range))continue;
                var delta=actor.Center-ray.origin;float d=delta.magnitude;
                float dot=Vector3.Dot(ray.direction,delta.normalized);
                if(dot<(d<1.17f?.08f:.36f) || Physics.Linecast(ray.origin,actor.Center,1))continue;
                if(dot>score+.014f || (Abs(score-dot)<=.014f && d<near)) { best=f;score=dot;near=d; }
            }
            return best;
        }
        Target Neighbour(Target source) {
            var start=foes[source.id].Chest;
            Target next=null;
            float best=3.45f;
            foreach(var a in foes) {
                if(!a.state.Alive || a.state==source)continue;
                var d=a.Chest-start;
                if(d.magnitude>=best || Abs(d.y)>.96f || d.sqrMagnitude<.64f)continue;
                if(Physics.SphereCast(start,.23f,d,out _,d.magnitude,1))continue;
                next=a.state;best=d.magnitude;
            }
            return next;
        }
        void Signal(string signal,Target f){
            var actor=foes[f.id];
            switch(signal){
                case "hold":actor.Flinch();motor.Kick(.38f,-.83f,-.006f,.4f);sfx.Sound(Noise.Grip,.84f,null,-.58f);break;
                case "drop":sfx.Sound(Noise.Grip,.38f,null,-.58f);break;
                case "resist":sfx.Sound(Noise.Land,.61f,actor.pos);break;
                case "snap":actor.Hit(motor.Sight.direction,false,1);host.Snap(actor.Center);bits.Spray(actor.Chest,motor.Sight.direction,false);bits.Burst(actor.Chest,-motor.Sight.direction,.66f,true);sfx.Sound(Noise.Bone,.83f,null,.6f);sfx.Sound(Noise.Sigh,.74f,actor.pos);break;
                case "begin":actor.Bind();sfx.Sound(fight.Dispute?Noise.Click:Noise.Rush,.67f,null,.37f);break;
                case "middle":sfx.Sound(Noise.Click,.88f,null,-.32f);break;
                case "plate":
                    sfx.Sound(Noise.Click,.32f+fight.clicks*.082f,null,.79f-.15f*fight.clicks);
                    break;
                case "contact":
                    actor.Flinch();
                    if(fight.pose=="H07")motor.DropFromGrip();
                    if(fight.pose=="H03" || fight.pose=="H02")sfx.Sound(Noise.Snap,.71f,actor.Center);
                    if(fight.pose=="L01" || fight.pose=="R06")sfx.Sound(Noise.Drag,.65f,actor.Center);
                    sfx.Sound(Noise.Cloth,.38f,actor.Center);break;
                case "reserve":actor.Flinch();break;
            }
        }
        void Break(Target f,Path path,string pose){
            LastCue=pose;
            var a=foes[f.id];
            var forward=motor.Sight.direction;
            bool owner=path!=Path.Concede && path!=Path.Hunger;
            if(owner){
                motor.Carry(path==Path.Reclaim);
                if(pose=="H07")motor.Kick(4.3f,-1.7f,-.049f,2.4f);
                else if(pose=="H03")motor.Kick(-5f,1.52f,.05f,4.2f);
                else if(pose=="H02" || pose=="R06")motor.Kick(-1.6f,-4.53f,.018f,2.8f);
                else motor.Kick(-3.9f,path==Path.Reclaim?-4.1f:3.26f,.052f,3.8f);
            }
            var impact=pose switch {
                "H02"=>a.rig.fore[0].position,
                "H03" or "H04" or "H07" or "L01" or "L03" or "R01" or "R03" or "R06"=>a.rig.head.position,
                _=>a.Chest
            };
            var force=pose switch {
                "H03"=>Vector3.up+forward*.42f, "H07"=>Vector3.down+forward*.12f,
                "H02"=>-motor.eye.transform.right, "L03"=>Vector3.down*.75f+forward*.35f,
                "R06"=>-forward*.55f+Vector3.up*.29f, _=>forward
            };
            float size=Clamp(Vector3.Distance(impact,motor.Sight.origin)*.63f,.44f,1.38f);
            bits.Burst(impact-forward*.06f,-forward,size,true);
            sfx.Sound(Noise.Strike,.82f,a.Chest);
            bits.Emit(impact,force*1.63f,true);
            bits.Spray(impact,force,true,true,pose=="R03");
            sfx.Sound(Noise.Rend,.79f,a.Chest);
            a.End(pose,forward);
            AudioClip custom=fight.cues.TryGetValue(pose,out var cue)?cue.sound:null;
            sfx.Sound(pose switch{"D01"=>Noise.Gulp,"R01"=>Noise.Bone,"T01"=>Noise.Crack,"T04"=>Noise.Land,
                "H02"=>Noise.Rush,"H03"=>Noise.Bone,"H07"=>Noise.Land,"L01"=>Noise.Snap,
                "L03"=>Noise.Crack,"R03"=>Noise.Gulp,"R06"=>Noise.Bone,"T06"=>Noise.Rush,
                "H04"=>Noise.Drag,"L06"=>Noise.Cloth,"R05"=>Noise.Snap,_=>Noise.Strike},.91f,null,0,custom);
            sfx.Sound(Noise.Fall,.72f,a.Center);
        }
        public void Damage(){
            if(invul>0||fight.life==0)return;
            fight.Hurt();motor.Kick(4.5f,-4.28f,-.062f,-3.3f);bits.Wounded();invul=.53f;puff=0;smokeInput=false;
            sfx.Sound(Noise.Land);sfx.Sound(Noise.Sigh,.76f);
        }
        public void Pause(bool pause){
            if(controls==null || controls.pause==pause)return;
            if(pause)stop=Time.realtimeSinceStartupAsDouble;
            else epoch+=Time.realtimeSinceStartupAsDouble-stop;
            controls.Pause(motor,pause);smokeInput=false;
        }
        void OnApplicationFocus(bool focus){
            if(controls!=null&&!controls.review&&!focus)Pause(true);
        }
        void OnGUI(){
            if(controls==null || !controls.pause)return;
            if(controls.Menu(motor,ModeLabel()))restart=true;
            if(!controls.pause)epoch+=Time.realtimeSinceStartupAsDouble-stop;
        }
        void OnDestroy(){
            bits?.Dispose();controls?.Dispose();host?.Dispose();art?.Dispose();sfx?.Dispose();Time.timeScale=1;AudioListener.pause=false;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        void Update(){
            if(controls==null)return;
            if(controls.review)ReviewFrame();
            else {
                if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame){
                    if(!controls.pause)stop=Time.realtimeSinceStartupAsDouble;
                    else if(!controls.Binding)epoch+=Time.realtimeSinceStartupAsDouble-stop;
                }
                controls.Poll(motor);
            }
            if(controls.pause)return;
            float dt=Max(.0001f,Min(Time.deltaTime,.06f));
            double timestamp=controls.review?reviewTime:Time.realtimeSinceStartupAsDouble;
            if(controls.Down(KeyId.Duel)){Duel(Trial%4+1);return;}
            if(controls.Down(KeyId.Arena)){ResetRun(false,true);return;}
            if(restart||controls.Down(KeyId.Reset)){ResetRun();return;}
            if(fight.life<=0 || motor.transform.position.y< -6){
                dead+=dt;
                if(dead>.4f){if(Trial>0)Duel(Trial);else ResetRun(false,Wave>0);}
                controls.Clear();return;
            }
            Run(dt,timestamp);
            controls.edges.Clear();controls.look=Vector2.zero;
        }
        void Run(float dt,double timestamp){
            float prev=clock;clock+=dt;
            controls.Move(motor,dt);
            useRequested|=controls.Down(KeyId.Use);
            if(clock<.7f)return;
            if(prev<.7f){lens.cullingMask=layerMask;sfx.Sound(Noise.Click);}
            var p=motor.transform.position;
            if(!picked && (useRequested || controls.Is(KeyId.Use) || (p.z>1.45f && (Abs(p.x)<.94f || p.z>2.91f)))){
                picked=true;kit.SetActive(false);sfx.Sound(Noise.Cloth);latch=0;
            }
            puff=Max(0,puff-dt);
            if(picked) {
                if(latch<.38f && latch+dt>=.38f){puff=1.36f;burning=true;sfx.Sound(Noise.Click,.7f);}
                if(latch<.88f && latch+dt>=.88f){sfx.Sound(Noise.Breath);sfx.Sound(Noise.Drag,.74f,doorBase);}
                latch+=dt;
                door.position=doorBase+Vector3.up*(3.34f*SmoothStep(0,1,(latch-.88f)*1.57f));
            }
            breath-=dt;step-=dt;hitWait-=dt;invul-=dt;
            if(breath<0){breath=fight.life<2?1.38f:3.95f;sfx.Sound(Noise.Breath,fight.life<2?.49f:.18f);}
            if((motor.OnGround||motor.RunningWall)&&motor.Speed>.8f && step<0){
                step=2.96f/motor.Speed;sfx.Sound(motor.Sliding?Noise.Cloth:Noise.Floor,.52f);
            }
            if(!ground && motor.OnGround&&clock>1){sfx.Sound(Noise.Land,.62f);motor.Impact(-.032f);}
            ground=motor.OnGround;
            if(motor.DodgePressed)sfx.Sound(Noise.Rush,.61f);
            fight.airborne=!motor.OnGround && !motor.RunningWall && (motor.Velocity.y>0 || !Physics.Raycast(p+Vector3.up*.067f,Vector3.down,.145f,1));
            fight.retreat=Vector3.Dot(motor.Velocity,Quaternion.Euler(0,motor.Yaw,0)*Vector3.forward)<-1;
            fight.still=motor.Speed<2;fight.sprint=motor.Speed>=3;fight.sliding=motor.Sliding;fight.extended=controls.o.extended;
            foreach(var a in foes) {
                var f=a.state;if(!f.Alive)continue;
                f.wall=motor.RunningWall || Physics.CheckSphere(a.Center,.89f,1);
                f.slideRoom=!Physics.Raycast(a.Center,Vector3.up,1.08f,1);
            }
            awake|=picked && latch>=.92f && p.z>4;
            bool busy=false;
            long time=Millis(timestamp);
            foreach(var e in controls.edges){
                long when=System.Math.Min(time,Millis(e.time));
                if(!picked||latch<.92f)continue;
                if(e.key==KeyId.Smoke) {
                    if(e.down){smokeInput=true;smokeStart=e.time;}
                    else if(smokeInput){
                        smokeInput=false;
                        if(e.time-smokeStart<.55){ puff=burning?.88f:1.34f;burning=true;sfx.Sound(Noise.Breath,.73f); }
                        else {burning=false;puff=0;}
                    }
                }
                if(!awake && latch<1.46f)continue;
                if(!awake && e.down && (e.key==KeyId.Hold || e.key==KeyId.Bite))awake=true;
                if(e.key==KeyId.Hold&&(!controls.o.toggle||e.down)){
                    fight.Edge((controls.o.toggle?fight.grip==null:e.down)?Command.Grasp:Command.Release,when);busy=true;
                }
                if(e.key==KeyId.Finish){fight.Edge(e.down?Command.Finish:Command.Lift,when);busy=true;}
                if(!e.down)continue;
                if(e.key==KeyId.Bite){fight.Edge(Command.Hunger,when);busy=true;}
                if(e.key==KeyId.Dash&&motor.DodgePressed)fight.Edge(Command.Evade,when);
                if(e.key==KeyId.Shot||e.key==KeyId.Hit){fight.Advance(when);Strike(e.key==KeyId.Hit);busy=true;}
            }
            if(smokeInput&&timestamp-smokeStart>=.55){burning=false;puff=0;smokeInput=false;}
            if(busy||swing>0||motor.Dodging||motor.Sliding||fight.Locked){smokeInput=false;puff=0;}
            if(picked && (awake || latch>=1.46f)) {
                if(controls.Down(KeyId.Hold) && fight.grip==null && !fight.Locked)gripMiss=.31f;
                if(controls.Down(KeyId.Bite) && !fight.Locked && fight.rightReady<=time)biteMiss=.32f;
                Blows(dt);
            } else if(swing>0) {swing=jab=recoil=0;striking=false;}
            if(!controls.o.toggle && !controls.Is(KeyId.Hold) && fight.grip!=null && fight.focus!=fight.grip)fight.Edge(Command.Release,time);
            fight.Advance(time);
            int attacking=0;Nearby=999;
            foreach(var f in foes)if(f.Attacking)attacking++;
            foreach(var f in foes){
                f.Tick(dt,ref attacking);
                if(f.state.Alive)Nearby=Min(Nearby,(p-f.pos).magnitude);
            }
            if(Trial>0){if(NextDuel(dt))return;}
            else if(Wave>0)RepeatWave(dt);
            else if(!foes[3].state.Alive&&!foes[4].state.Alive&&!foes[5].state.Alive){
                if(lift==0)sfx.Sound(Noise.Drag,1,gateBase);
                lift=Min(1,lift+dt);gate.position=gateBase+Vector3.up*(4*lift);
                if(p.z>48.48f){ResetRun();return;}
            }
            host.Tick(dt);bits.Tick(dt);sfx.Step();
        }
    }
}
