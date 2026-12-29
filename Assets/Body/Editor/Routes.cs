using Prototype.FPS;
using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Sculpt;
namespace Body.Editor {
    public static class Routes {
        public static bool Run(PlayerMotor m,bool pool){
            bool ok=true;
            float nominal=pool?11.7f:9.2f;
            foreach(int fps in new[]{30,60,144}){
                float reference=-1;
                for(int test=0;test<3;test++){
                    m.Respawn(V(0,.01f,7));
                    bool jump=false,wall=false,slide=false,under=false;
                    float start=0,dist=0,ground=0;
                    for(int i=0;i<fps*5;i++){
                        float dt=1f/fps,t=i*dt,z=m.transform.position.z;
                        if(z>12 && m.RunningWall&&!wall){start=t;wall=true;}
                        float elapsed=t-start;
                        bool turn=wall&&elapsed>.15f&&elapsed<.5f;
                        bool look=turn&&test==1;
                        float dx=test==2&&wall?(turn&&m.Yaw<90?180:!turn&&m.Yaw>90?-180:0):0;
                        bool j=!jump&&z>=11.28f;jump|=j;
                        bool crouch=wall&&!slide&&!m.RunningWall&&m.transform.position.y<=.39f && m.Velocity.y<0;
                        slide|=crouch;
                        m.Drive(dt,Vector2.up,V(dx,0,0),look,true,false,crouch,j,false);
                        if(m.RunningWall)dist+=dt*10.4f;
                        if(slide&&m.OnGround&&ground==0)ground=z;
                        if(m.Low&&z>(pool?30.6f:27.5f))under=true;
                        if(z>(pool?36:33))break;
                    }
                    if(test==0)reference=dist;
                    bool pass=Abs(dist-nominal)<.05f*nominal && under&&wall&&ground>0 && !m.Low&&Abs(dist-reference)<reference*.05f;
                    ok&=pass;
                    Debug.Log($"ROUTE pool={pool} fps={fps} view={test} wall={dist:F3} landing={ground:F3} under={under} end={m.transform.position:F2} pass={pass}");
                }
            }
            if(pool){
                foreach(var start in new[]{V(5,-2.945f,34.8f),V(16.8f,-2.945f,30.86f),V(16.8f,-2.945f,26.5f)}){
                    m.Respawn(start);
                    for(int i=0;i<97;i++)m.Drive(1/60f,Vector2.up,V(start.z<30 && i==0?180:0,0,0),false,true,false,false,false,false);
                    bool pass=m.transform.position.y>-.05f;
                    ok&=pass; Debug.Log($"RAMP start={start} end={m.transform.position} pass={pass}");
                }
                foreach(int dir in new[]{-1,0,1}){
                    m.Respawn(V(1,0.03f,5.1f));
                    for(int i=0;i<17;i++)m.Drive(.01f,Vector2.up,Vector2.zero,false,true,false,false,false,false);
                    m.Drive(.01f,new Vector2(dir,1).normalized,Vector2.zero,false,true,false,false,false,false);
                    float before=Atan2(m.Velocity.x,m.Velocity.z)*Rad2Deg;
                    m.Carry(true);
                    float path=0;
                    for(int i=0;i<18;i++){
                        var last=m.transform.position;
                        m.Drive(.01f,new Vector2(dir,1).normalized,Vector2.zero,false,true,false,false,false,false);
                        path+=Vector3.Distance(last,m.transform.position);
                    }
                    float angle=Atan2(m.Velocity.x,m.Velocity.z)*Rad2Deg-before;
                    bool pass=Abs(angle-dir*55)<.1f&&Abs(path-1.89f)<.03f&&m.Yaw==0;
                    Debug.Log($"ARC dir={dir} angle={angle:F2} m={path:F3} pass={pass}");
                    ok&=pass;
                }
            }
            return ok;
        }
    }
}
