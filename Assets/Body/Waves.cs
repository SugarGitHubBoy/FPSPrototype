using UnityEngine;
using static Body.Sculpt;
namespace Body {
    // The alternate start reuses the same six rigs and combat rules.
    public sealed partial class Pool {
        public int Wave {get;private set;}
        float countdown;
        static readonly Vector3[] starts={
            V(8.4f,-3,21.7f),V(4.2f,-3,24),V(13.45f,-3,25.9f),
            V(7.5f,-3,30),V(14.5f,-3,29),V(5.3f,-3,33),
            V(8.75f,-3,38.5f),V(13.86f,-3,40.5f),V(3.88f,-3,35.6f),
            V(7.2f,-3,14),V(12.7f,-3,16),V(4.2f,-3,16.3f)
        };
        void StartWave(){
            Wave++;countdown=1.6f;
            int first=Wave==1?0:(Wave*3)%starts.Length;
            int count=0;
            for(int j=0;j<starts.Length&&count<foes.Length;j++) {
                var spawn=starts[(first+j)%starts.Length];
                var diff=spawn-motor.transform.position;
                if(diff.sqrMagnitude<23)continue;
                foes[count].Deploy(spawn,Wave,count*.173f);
                count++;
            }
            sfx.Sound(Noise.Drag,.66f,foes[0].Chest);
        }
        void RepeatWave(float dt) {
            foreach(var a in foes)if(a.state.Alive)return;
            countdown-=dt;
            if(countdown<=0){
                fight.Cancel();StartWave();
            }
        }
    }
    public sealed partial class Rival {
        public void Deploy(Vector3 point,int wave,float pause){
            Reset();active=true;
            delay=pause+Mathf.Max(.08f,.42f-.046f*wave);
            pos=point;rot=Quaternion.LookRotation(Flat(g.motor.transform.position-pos));
            Pose(0,0);
        }
    }
}
