using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System;
using static Body.Sculpt;
using static Body.KeyId;
namespace Body {
    // Opt-in deterministic player replay. Normal play never starts capture or
    // writes to disk. Commands go through the same movement and combat loop.
    public sealed partial class Pool {
        double reviewTime;
        FilmSound mix;
        int exitAttempt;
        bool gateWasOpen;
        string runMode,output;
        int frame,rate;
        bool jumped,ducked,grab;
        float startRun;
        bool gallery,record;
        int FilmSeconds=>runMode=="filmPressure"?9:runMode=="filmMoves"?14:runMode=="filmWave"?8:7;
        readonly List<double> samples=new List<double>();
        void ReviewBegin(){
            string[] args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-bodyReview");
            if(i<0||i+2>=args.Length)return;
            runMode=args[i+1];output=args[i+2];Directory.CreateDirectory(output);
            gallery=runMode=="gallery";record=runMode.StartsWith("film");
            controls.review=true;
            if(record){
                mix=new FilmSound(this,FilmSeconds);
                sfx.OnVoice=a=>mix.Cue(a,(float)frame/rate);
                UnityEngine.Random.InitState(78);
            }Application.runInBackground=true;
            controls.o.automatic=controls.o.toggle=controls.o.extended=false;
            rate=60;
            if(args.Length>i+3 && int.TryParse(args[i+3],out int fps))rate=Mathf.Clamp(fps,30,144);
            if(runMode=="filmMoves")rate=60;
            Time.captureFramerate=rate;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            motor.Pause(false);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            StartCoroutine(Capture());
        }
        void Send(KeyId id,bool down=true){
            if(controls.held[(int)id]==down)return;
            controls.held[(int)id]=down;controls.edges.Add(new Edge(id,down,reviewTime));
        }
        // Stage opponents only. Commands, aim, impacts and the chosen finish
        // all go through the ordinary input, controller and animation paths.
        static readonly string[] takes={"H03","L03","R06","H07","R03","H02","L01","T06"};
        void ReviewMoves(){
            int span=rate*7/4;
            int shot=frame/span, beat=frame%span;
            float t=(float)beat/rate;
            string id=takes[shot];
            var actor=foes[0];
            if(beat==0){
                ResetRun();
                var origin=V(8.4f,-3,19.5f);
                motor.Respawn(origin+Vector3.up*.026f);
                float distance=id switch {"H03"=>4.85f,"H02"=>1.34f,"R03"=>2.27f,"H07"=>1.32f,_=>1.64f};
                actor.Deploy(origin+Vector3.forward*distance,1,id=="H02"?0:2);
                // Keep the flank clear during a solo take. For the throw the
                // same runner stays in the lane with normal collision enabled.
                foes[1].Deploy(origin+(id=="T06"?V(1.48f,0,3.54f):V(-3.1f,0,10.36f)),1,2);
            }
            reviewTime=epoch+t;
            bool grip=id is "L03" or "T06" or "L01";
            Send(Hold,grip && t>=.16f && t<1.17f);
            Send(KeyId.Run,id is "H03" or "L01");
            Send(Forward,id=="H03" && t>=.29f && t<.84f || id=="L01" && t>=.51f && t<.71f);
            Send(Slide,id=="H03" && t>=.54f && t<.90f);
            Send(Jump,id=="H07" && t>=.49f && t<.55f);
            Send(Back,id=="R06" && t>=.53f && t<.65f);
            Send(Right,id=="H02" && t>=.789f && t<.91f);
            Send(Dash,id=="H02" && t>=.789f && t<.83f);
            Send(Shot,id=="R03" && t>=.31f && t<.39f);
            Send(Hit,id=="H03"?t>=.60f && t<.67f:(grip || id=="H07") && t>=.30f && t<.38f);
            Send(Bite,id=="R06" && t>=.26f && t<.39f || (id=="R03" || id=="T06") && t>=.58f && t<.69f);
            float at=id switch {"H02"=>.87f,"H03"=>.74f,"T06"=>.79f,"R03"=>2,"L03"=>.67f,_=>.59f};
            Send(Finish,t>=at && t<at+.09f);
            if(t<1.46f) {
                var goal=actor.Chest;
                if(id=="R03" && t<.398f)goal=actor.rig.thigh[1].position;
                else if(id=="T06" && t>.96f)goal=foes[1].Chest;
                else if(id=="H03" && t<.86f)goal=actor.Center;
                else if(id is "R03" or "L03" or "R06" or "H03")goal=actor.rig.head.position;
                var angle=Quaternion.LookRotation(goal-motor.Sight.origin).eulerAngles;
                float dx=Mathf.DeltaAngle(motor.Yaw,angle.y);
                float dy=Mathf.DeltaAngle(motor.eye.transform.eulerAngles.x,angle.x);
                float speed=id=="H02"?380:164;
                if(actor.state.Alive || id=="T06" || id=="H07")
                    controls.look=Vector2.ClampMagnitude(new Vector2(dx,-dy),speed/rate);
            }
            if(beat==span-1)Debug.Log($"MOVE take={id} result={LastCue} pass={LastCue==id} hp={actor.state.hp} next={foes[1].state.kneeling}");
        }
        Rival SetLane(int role,bool pair){
            ResetRun();
            motor.Respawn(lane+Vector3.up*.026f);
            for(int i=0;i<foes.Length;i++)foes[i].Deploy(lane+V(-4+i*1.52f,0,10.64f),1,4);
            var actor=foes[role];
            actor.Deploy(lane+Vector3.forward*3.77f,1,0);
            if(pair)foes[1].Deploy(lane+V(.24f,0,4.59f),1,4);
            return actor;
        }
        void ReviewPressure(){
            int beat=frame%(3*rate),take=frame/(3*rate);
            float t=(float)beat/rate;
            int role=take==1?2:3;
            if(beat==0)SetLane(role,take==2);
            var a=foes[role];
            reviewTime=epoch+t;
            Send(Right,take==0 && t>=.89f && t<1.23f);
            Send(Left,take==1 && t>=.86f && t<1.22f);
            Send(Hit,take==2 && t>=1.09f && t<1.16f);
            Send(Bite,take<2 && t>=1.75f && t<1.89f);
            Send(Forward,take==2 && t>=1.55f && t<1.97f);
            Send(Finish,take==2 && t>=1.98f && t<2.10f);
            if(a.state.Alive){
                var target=a.rig.head.position;
                var angle=Quaternion.LookRotation(target-motor.Sight.origin).eulerAngles;
                controls.look=Vector2.ClampMagnitude(new Vector2(Mathf.DeltaAngle(motor.Yaw,angle.y),
                    -Mathf.DeltaAngle(motor.eye.transform.eulerAngles.x,angle.x)),214f/rate);
            }
            if(beat==3*rate-1)Debug.Log($"PRESSURE take={take} life={fight.life} outcome={LastCue} counters={counters} neighbour={foes[1].state.kneeling}");
        }
        void ReviewFrame(){
            motor.Pause(false);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            float t=(float)frame/rate;
            reviewTime=epoch+t;
            if(runMode=="filmPressure")ReviewPressure();
            else if(runMode=="filmMoves")ReviewMoves();
            else if(runMode=="filmWave") {
                if(frame==0){ResetRun(false,true);reviewTime=epoch;}
                var sight=motor.Sight;
                float closest=float.MaxValue;Rival goal=null;
                foreach(var a in foes){
                    if(!a.state.Alive || Physics.Linecast(sight.origin,a.Chest,1))continue;
                    float dist=(sight.origin-a.Chest).magnitude;
                    if(dist<closest){closest=dist;goal=a;}
                }
                bool looking=false;
                if(goal!=null){
                    var aim=goal.state.id%3==0?goal.rig.head.position:goal.Chest;
                    var turn=Quaternion.LookRotation(aim-sight.origin).eulerAngles;
                    float dx=Mathf.DeltaAngle(motor.Yaw,turn.y);
                    float dy=Mathf.DeltaAngle(motor.eye.transform.eulerAngles.x,turn.x);
                    controls.look=Vector2.ClampMagnitude(new Vector2(dx,-dy),185f/rate);
                    looking=Mathf.Abs(dx)<7 && Mathf.Abs(dy)<8;
                }
                Send(Shot,t>.53f && looking && t<6.7f && (t<2.8f || t>3.64f));
                Send(Forward,t>.36f && t<2.43f);
                Send(Left,t>1.83f && t<2.39f);
                Send(Hit,t>2.91f && t<3.12f);
                Send(Finish,t>3.13f && t<3.25f);
                Send(Right,t>4.18f && t<4.64f);
                Send(Dash,t>4.29f && t<4.33f);
            }
            else if(gallery){
                if(frame%36==0){
                    int j=frame/36;
                    if(j!=0)ResetRun();
                    reviewTime=epoch+t;
                    void Go(Vector3 p,float yaw,float pitch){
                        motor.Respawn(p);controls.look=new Vector2(yaw,-pitch);
                    }
                    switch(j){
                        case 0:controls.look=V(0,-2,0);break;
                        case 1:Go(V(.29f,.01f,12.58f),30,4);break;
                        case 2:Go(V(5,-2.97f,16),19,-6);break;
                        case 3:Go(V(12.4f,-2.97f,36),-119,-18);break;
                        case 4:Go(V(.7f,.01f,8),-19,4);break;
                        case 5:Go(V(1.47f,.01f,18),54,61);break;
                        case 6:Go(V(17,.06f,44),-145,-9);break;
                        case 7:Go(V(.6f,.06f,26),8,0);break;
                    }
                }
                if(frame==149)Send(Hold);
                if(frame==156)Send(Hit);
                if(frame==164)Send(Bite);
                if(frame==260)Pause(true);
            } else if(runMode=="resets") {
                if(frame%8==0 && frame<160)ResetRun();
                if(frame==160) {
                    bool ok=attempt==21&&GetComponentsInChildren<AudioSource>().Length==26 && fight.life==4 && fight.last==Path.None && fight.grip==null;
                    Debug.Log("RESET CHECK pass="+ok);
                }
            } else if(runMode=="exit"){
                if(frame==0){ResetRun();exitAttempt=attempt;motor.Respawn(V(16,.05f,45.92f));}
                if(frame==3){
                    foreach(var a in foes)if(a.state.id>=3){ a.state.hp=0;a.End("",Vector3.forward); }
                }
                if(frame==80){gateWasOpen=Won && attempt==exitAttempt;Send(Forward);}
                if(frame==124)Debug.Log($"EXIT CHECK pass={gateWasOpen && attempt==exitAttempt+1 && !Won && picked}");
            } else if(runMode=="stress") {
                if(frame==0){ResetRun();motor.Respawn(V(6,-2.95f,21));controls.look=new Vector2(17,0);}
                if(frame==121)foreach(var a in foes){a.state.hp=0;a.End("D01",Vector3.forward);}
                if(frame>=120 && frame<300 && frame%5==0)bits.Emit(V(7,-1,25),Vector3.forward,true);
                if(frame>=30)samples.Add(Time.realtimeSinceStartupAsDouble);
            } else {
                if(frame==0)controls.look=new Vector2(0,-2);
                Send(Use,t>=.88f&&t<1.04f);
                if(t>=1.5f&&t<2.0f)controls.look=new Vector2(0,12f/(.5f*rate));
                if(t>=2.6f&&t<3.1f)controls.look=new Vector2(0,-14f/(.5f*rate));
                if(t>=3.65f&&t<4.05f)controls.look=new Vector2(0,16f/(.4f*rate));
                Send(KeyId.Run,t>=2);
                bool run=t>=2 && (motor.transform.position.z<6.12f&&!grab || t>=3.46f);
                Send(Forward,run);
                if(t>2.42f && motor.transform.position.z>=5.85f&&!grab){grab=true;startRun=t;}
                if(grab){
                    float u=t-startRun;
                    Send(Hold,u>=0 && u<.56f);
                    Send(Hit,u>=.16f && u<.24f);
                    Send(Bite,u>=.35f&&u<.44f);
                    Send(Finish,runMode.EndsWith("T")&&u>=.60f&&u<.72f);
                }
                bool reclaim=runMode.EndsWith("T");
                if(reclaim){
                    Send(Right,t>=3.45f&&t<3.615f);
                    if(t>=3.75f&&t<4.25f)controls.look.x=14f/(.5f*rate);
                    if(t>=4.2f&&t<4.7f)controls.look.y=-15f/(.5f*rate);
                    if(t>=5.74f&&t<6.24f)controls.look.y=13f/(.5f*rate);
                    if(t>=6.16f) Send(Forward,false);
                }
                float z=motor.transform.position.z;
                if(!reclaim&&z>=11.28f && !jumped){Send(Jump);jumped=true;}else Send(Jump,false);
                if(motor.RunningWall && t>4.43f&&t<4.96f)Send(KeyId.Turn);else Send(KeyId.Turn,false);
                if(!reclaim&&z>25.4f&&!ducked&&motor.transform.position.y<.34f){Send(Slide);ducked=true;}
                if(z>=31.5f)Send(Slide,false);
                if(!reclaim&&z>=31.4f){Send(Forward,false);controls.look=new Vector2(22*Time.deltaTime,0);}
            }
            if(frame%Mathf.Max(1,rate/10)==0)
                Debug.Log($"TRACE {frame} {motor.transform.position:F2} yaw={motor.Yaw:F1} run={motor.RunningWall} low={motor.Low} life={fight.life} hold={fight.grip?.id} pose={fight.pose} last={LastCue} z0={foes[0].pos.z:F1} attempts={attempt}");
            frame++;
        }
        IEnumerator Capture(){
            while(true){
                yield return new WaitForEndOfFrame();
                int count=gallery?288:runMode=="stress"?420:runMode=="resets"||runMode=="exit"?170:rate*FilmSeconds;
                if(gallery && frame%36==35 || record && frame%(rate/30)==0 || runMode.StartsWith("probe") && frame%15==0){
                    var tex=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(System.IO.Path.Combine(output,$"frame-{frame:0000}.jpg"),tex.EncodeToJPG(94));Destroy(tex);
                }
                if(frame<count)continue;
                mix?.Save(output);
                if(runMode=="stress"){
                    for(int i=1;i<samples.Count;i++)Debug.Log($"COST {30+i} {(samples[i]-samples[i-1])*1000:F3}");
                    Debug.Log($"GPU {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
                }
                Debug.Log($"REPLAY END mode={runMode} outcome={LastCue} life={fight.life} attempts={attempt} pos={motor.transform.position} wave={Wave} impacts={impacts} pulses={pulses} sources={GetComponentsInChildren<AudioSource>().Length}");
                Application.Quit();yield break;
            }
        }
    }
}
