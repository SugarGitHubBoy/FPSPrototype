using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Pigment;
using static Body.Sculpt;
namespace Body {
    // A shell growing over the right hand. Each rib flares separately with the pulse.
    public sealed class Maw {
        readonly Transform root,core,flash,pupil;
        readonly Transform[] jaws=new Transform[6];
        readonly Pool g;
        float spread;
        public Maw(Sculpt a,Transform parent) {
            g=a.game;
            root=Node("Сросшаяся пасть",parent);
            a.Part(root,Charcoal,V(0,0,.03f),V(.156f,.392f,.146f),Cut.Sleeve,V(88,0,-12));
            a.Part(root,Blood,V(.006f,.009f,.082f),V(.147f,.31f,.145f),Cut.Jaw,V(87,0,9));
            a.Part(root,Black,V(0,-.013f,-.066f),V(.164f,.122f,.134f),Cut.Knuckle,V(94,8,7));
            for(int i=0;i<6;i++) {
                float angle=i*60+17;
                var pivot=Node("Свод",root);
                pivot.localEulerAngles=V(0,0,angle);
                var t=jaws[i]=Node("Ребро",pivot,V(0,.042f,-.046f));
                float length=.281f+Sin(i*13.4f)*.017f;
                a.Part(t,Black,V(0,.017f,length*.48f),V(.082f,length,.061f),Cut.Tendon,V(89,0,0));
                a.Part(t,i==2||i==5?Leather:Coat,V(0,.033f,.081f),V(.071f,.209f,.051f),Cut.Sleeve,V(92,0,0));
                a.Part(t,Horn,V(0,.021f,.179f),V(.029f,length*.87f,.047f),Cut.Scythe,V(94,0,90));
                a.Part(t,Gold,V(-.011f,.051f,.071f),V(.017f,.113f,.018f),Cut.Shard,V(79,-2,8));
                a.Part(t,Blood,V(.031f,.011f,.13f),V(.034f,length*.79f,.038f),Cut.Tendon,V(91,0,0));
                for(int j=0;j<3;j++)
                    a.Part(t,Nail,V(.023f,.033f,.119f+.031f*j),V(.021f,.056f,.015f),Cut.Nail,V(43,7,24));
            }
            // Split enamel along the wrist exposes a breathing, ember-red seam.
            var throat=Node("Разлом",root,V(-.03f,.072f,.013f));
            throat.localEulerAngles=V(-22,-7,26);
            a.Part(throat,Ink,default,V(.128f,.063f,.221f),Cut.Jaw,V(87,0,0));
            pupil=Node("Жар",throat,V(0,.026f,0));
            a.Part(pupil,Blood,default,V(.083f,.043f,.184f));
            a.Part(pupil,Iris,V(0,.009f,0),V(.059f,.031f,.166f));
            a.Part(pupil,Fire,V(0,.018f,0),V(.018f,.016f,.123f));
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<5;i++){
                    var t=Node("Зуб",throat,V(side*(.043f-.004f*Abs(2-i)),.028f,i*.035f-.081f));
                    t.localRotation=Quaternion.Euler(13,-side*21,side*46);
                    a.Part(t,i==4?Gold:Nail,V(0,.003f,0),V(.033f,.052f,.036f),Cut.Tendon);
                    a.Part(t,Horn,V(0,.025f,0),V(.024f,.062f,.022f),Cut.Nail);
                }
            }
            core=a.Part(root,Fire,V(0,0,.203f),V(.072f,.114f,.073f),Cut.Oval,V(90,0,0));
            flash=Node("Всплеск",root,V(0,0,.253f));
            for(int i=0;i<11;i++){
                var ray=Node("Искра",flash);ray.localEulerAngles=V(0,0,i*137.5f);
                a.Part(ray,i%3==0?Window:Fire,V(0,.077f,.086f),V(.039f,.257f,.027f),Cut.Shard,V(37+11*(i%4),0,0));
            }
            a.Part(flash,Window,V(0,0,.138f),V(.085f,.462f,.088f),Cut.Shard,V(90,0,0));
        }
        public void Clear(){spread=0;root.gameObject.SetActive(false);}
        public void Tick(float dt,Transform eye,Vector3 hand,float lift){
            root.gameObject.SetActive(lift>.001f);
            if(lift<=.001f)return;
            float k=g.recoil;
            float snap=k*k;
            spread=Lerp(spread,k,1-Exp(-dt*38));
            var dir=(eye.TransformPoint(V(0,0,2.7f))-hand).normalized;
            var rot=Quaternion.LookRotation(dir,eye.up)*Quaternion.Euler(-14*snap,2*snap,-7*spread);
            root.SetPositionAndRotation(hand,rot);
            root.localScale=V(lift,lift,lift);
            for(int i=0;i<6;i++){
                jaws[i].localRotation=Quaternion.Euler(-spread*10+(1-lift)*12+Sin(g.clock*4+i)*1.6f,0,0);
            }
            pupil.localScale=V(.77f+.47f*k,1+.73f*k,1);
            core.localScale=V(.056f,.117f,.065f)*(1+.63f*k);
            float light=g.controls.o.flashes*InverseLerp(.6f,.95f,k);
            flash.gameObject.SetActive(light>.01f);
            flash.localScale=Vector3.one*light;
            flash.localEulerAngles=V(0,0,g.pulses*67);
            if(g.newShot){
                g.bits.Ray(flash.position,g.rayEnd);
                g.newShot=false;
            }
        }
    }
}
