using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
namespace Body {
    // World-space smoke filaments. Successive points retain a history of
    // the moving ember and are advected toward the open right jaw.
    public sealed class Vapour {
        const int Count=28;
        readonly LineRenderer[] strands=new LineRenderer[3];
        readonly Vector3[] samples=new Vector3[Count];
        readonly Material paint;
        bool running;
        public Vapour(Transform parent){
            paint=new Material(Resources.Load<Shader>("Vapour"));
            for(int j=0;j<3;j++){
                var l=strands[j]=Sculpt.Node("Дым",parent).gameObject.AddComponent<LineRenderer>();
                l.sharedMaterial=paint;l.useWorldSpace=true;l.positionCount=Count;
                l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;
                l.startWidth=.016f/(j+1);l.endWidth=.106f/(j+1);l.enabled=false;
                l.startColor=new Color(.91f,.86f,.91f,.52f);
                l.endColor=new Color(.44f,.53f,.94f,0);
            }
        }
        public void Dispose()=>Object.Destroy(paint);
        public void Tick(float dt,float t,Vector3 start,Vector3 end,bool inhale,bool visible){
            foreach(var l in strands)l.enabled=visible;
            if(!visible){running=false;return;}
            if(!running)for(int i=0;i<Count;i++)samples[i]=start;
            running=true;
            float k=1-Exp(-dt*54);
            samples[0]=start;
            for(int i=Count-1;i>0;i--)
                samples[i]=Vector3.Lerp(samples[i],samples[i-1]+Vector3.up*.016f,k);
            for(int i=0;i<Count;i++){
                float u=i/(Count-1f);
                var p=Vector3.Lerp(samples[i],end,inhale?SmoothStep(0,1,u):0);
                for(int j=0;j<3;j++){
                    float a=16*u-t*5+j*.65f;
                    var sway=new Vector3(Sin(a)+.46f*Sin(2.4f*a),.38f*Cos(a),Cos(a+u));
                    strands[j].SetPosition(i,p+sway*(.026f*u+.005f)*SmoothStep(0,1,u*7));
                }
            }
        }
    }
}
