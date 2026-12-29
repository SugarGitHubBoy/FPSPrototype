using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Pigment;
using static Body.Sculpt;

namespace Body {
    // Brush-shaped moving geometry in world space. Physics never depends on it.
    public sealed partial class Splinters {
        struct Dash {
            public Transform t;
            public Vector3 point,dir;
            public float age,size,speed,span,life;
        }
        Dash[] strokes=new Dash[68];
        Transform tracer,thread;
        int pen;
        float traceTime,injury,flash,stain;
        static readonly int Smear=Shader.PropertyToID("_BodySmear");
        Vector3 bloom;
        static readonly int Glow=Shader.PropertyToID("_BodyBurst");
        static readonly int Hurt=Shader.PropertyToID("_BodyHurt");
        void Brushes(Sculpt art,Transform parent) {
            for(int i=0;i<strokes.Length;i++){
                strokes[i].t=art.Bone(parent,Ink,Cut.Shard);
                strokes[i].t.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            tracer=art.Bone(parent,Fire,Cut.Pin);
            thread=art.Bone(parent,White,Cut.Shard);
        }
        public void Wounded(){injury=.51f;}
        public void Ray(Vector3 start,Vector3 end){
            tracer.gameObject.SetActive(true);thread.gameObject.SetActive(true);
            Span(tracer,start,end,.019f);
            Span(thread,start,start+(end-start).normalized*Min((end-start).magnitude,.38f),.067f);
            traceTime=.061f;
            Burst(start,(end-start).normalized,.26f,false);
        }
        public void Burst(Vector3 position,Vector3 normal,float size,bool hit){
            flash=size;bloom=position;
            int count=hit?27:12;
            var basis=Quaternion.LookRotation(normal);
            for(int i=0;i<count;i++){
                ref var d=ref strokes[pen++%strokes.Length];
                float phi=i*2.4f+Random.value*.42f;
                d.dir=basis*V(Cos(phi),Sin(phi)*.81f,Random.Range(-.57f,.44f)).normalized;
                d.span=Random.Range(.13f,.61f)*size;
                d.size=Random.Range(.014f,.066f)*size;
                d.speed=Random.Range(2.4f,5.3f)*size;
                d.age=0;d.life=Random.Range(.091f,.246f);
                var paint=!hit?i%3==0?Fire:White:i%7==0?White:i%5==1?Fire:i%3==1?Ink:Blood;
                if(paint==White || paint==Fire){d.life*=.59f;d.size*=game.controls.o.flashes;}
                d.point=position;
                d.t.gameObject.SetActive(true);d.t.GetComponent<Renderer>().sharedMaterial=game.Ink(paint);
                d.t.rotation=Quaternion.FromToRotation(Vector3.up,d.dir);
            }
        }
        void ClearPaint(){
            traceTime=injury=flash=stain=0;
            Shader.SetGlobalFloat(Smear,0);
            Shader.SetGlobalVector(Glow,Vector4.zero);Shader.SetGlobalFloat(Hurt,0);
            tracer.gameObject.SetActive(false);thread.gameObject.SetActive(false);
            for(int i=0;i<strokes.Length;i++){strokes[i].life=0;strokes[i].t.gameObject.SetActive(false);}
        }
        void BrushTick(float dt){
            for(int i=0;i<strokes.Length;i++){
                ref var d=ref strokes[i];
                if(d.life<=0)continue;
                float u=d.age/d.life;
                if(u>=1){d.life=0;d.t.gameObject.SetActive(false);continue;}
                float width=d.size*(1-u),length=d.span*(1-u*u);
                d.t.position=d.point+d.dir*(length*.5f+.024f+d.age*d.speed)-Vector3.up*(d.age*d.age*2);
                d.t.localScale=V(width,length,width*.51f);
                d.age+=dt;
            }
            if(traceTime>0){
                traceTime-=dt;
                if(traceTime<=0){tracer.gameObject.SetActive(false);thread.gameObject.SetActive(false);}
            }
            Shader.SetGlobalVector(Glow,new Vector4(bloom.x,bloom.y,bloom.z,flash*game.controls.o.flashes));
            Shader.SetGlobalFloat(Hurt,injury*game.controls.o.flashes);
            stain=Max(0,stain-dt*.17f);
            Shader.SetGlobalFloat(Smear,stain);
            flash=Max(0,flash-dt*10);injury=Max(0,injury-dt);
        }
    }
}
