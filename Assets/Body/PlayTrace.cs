using UnityEngine;
using System.Text;
using System.Globalization;
namespace Body {
    // Opt-in passive diagnostics. Neither time, cursor, simulation nor input
    // sources are altered. Tools/desktop_test.py observes these lines over X11.
    public sealed partial class Pool {
        bool logPlay;
        readonly StringBuilder trace=new StringBuilder(360);
        void LateUpdate(){
            if(!logPlay || controls==null)return;
            var p=motor.transform.position;
            void Int(string label,int value){trace.Append(' ').Append(label).Append('=').Append(value);}
            void Float(string label,float value){trace.Append(' ').Append(label).Append('=').Append(value.ToString("F3",CultureInfo.InvariantCulture));}
            trace.Clear().Append("LIVE");
            Int("attempt",attempt);Int("wave",Wave);Int("trial",Trial);Int("counters",counters);Int("rush",(int)foes[3].ApproachState);Float("t",clock);Float("x",p.x);Float("z",p.z);Float("y",p.y);
            Float("yaw",motor.Yaw);Float("pitch",Mathf.DeltaAngle(0,motor.eye.transform.eulerAngles.x));
            Int("cursor",(int)Cursor.lockState);Int("awake",awake?1:0);Int("pause",controls.pause?1:0);Int("kit",picked?1:0);
            Float("door",door.position.y);Int("life",fight.life);Int("hp",foes[0].state.hp);
            Int("grip",fight.grip?.id??-1);Int("impacts",impacts);Int("pulses",pulses);Int("punches",punches);
            Int("low",motor.Low?1:0);Int("evade",motor.Dodging?1:0);Int("wall",motor.RunningWall?1:0);
            Int("gate",Won?1:0);Int("open",foes[0].state.Open(fight.now)?1:0);
            trace.Append(" pose=").Append(fight.pose).Append(" result=").Append(LastCue);
            foreach(var a in foes)if(a.state.Alive){
                var pos=a.Chest;
                trace.Append(" enemy").Append(a.state.id).Append('=').Append(pos.x.ToString("F2",CultureInfo.InvariantCulture))
                    .Append(',').Append(pos.y.ToString("F2",CultureInfo.InvariantCulture)).Append(',').Append(pos.z.ToString("F2",CultureInfo.InvariantCulture));
            }
            Debug.Log(trace.ToString());
        }
    }
}
