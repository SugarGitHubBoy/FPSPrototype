using UnityEngine;
using static Body.Sculpt;
namespace Body {
    // Short, repeatable fights in the actual pool. No invulnerability or
    // separate damage rules. F7 advances, death repeats the current drill.
    public sealed partial class Pool {
        public int Trial {get;private set;}
        static readonly string[] duelNames={"","Тяжёлый","Верхний","Быстрый","Двое на дорожке"};
        static readonly int[] duelActors={0,3,2,0,3};
        static readonly Vector3 lane=V(8.4f,-3,19.5f);
        void Duel(int number){
            ResetRun();
            Trial=number;countdown=1.65f;
            motor.Respawn(lane+Vector3.up*.026f);
            foreach(var a in foes){
                if(a.state.id==duelActors[number])
                    a.Deploy(lane+Vector3.forward*(number==3?5.2f:3.77f),1,.38f);
                else if(number==4 && a.state.id==1)
                    a.Deploy(lane+V(.24f,0,4.59f),1,1.52f);
                else {a.state.hp=0;a.rig.root.gameObject.SetActive(false);}
            }
            sfx.Sound(Noise.Cloth,.6f);
        }
        bool NextDuel(float dt){
            foreach(var a in foes)if(a.state.Alive)return false;
            if(countdown>=1.65f)sfx.Sound(Noise.Gulp,.52f);
            countdown-=dt;
            if(countdown>0)return false;
            Duel(Trial%4+1);
            return true;
        }
        string ModeLabel(){
            string mode=Trial>0?"Поединок "+Trial+" / 4     "+duelNames[Trial]:Wave>0?"Волна "+Wave:"Бассейн";
            return mode+"      Встречных ударов   "+counters;
        }
    }
}
