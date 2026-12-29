using UnityEngine;
using static UnityEngine.Mathf;
using static Body.Sculpt;
namespace Body {
    // Synthesized one-shots. The two dry buses are listener-relative, the
    // concrete bus stays at the point of contact after the player turns.
    public enum Noise { Floor, Land, Breath, Rush, Grip, Bone, Click, Gulp, Strike, Sigh, Drag, Fall, Snap, Crack, Cloth, Pulse, Hum, Rend }
    public sealed class Resonance {
        readonly AudioClip[] clips=new AudioClip[18];
        readonly AudioSource[] channels=new AudioSource[26];
        readonly Options opts;
        public System.Action<AudioSource> OnVoice;
        int local, pair, world;
        public Resonance(Transform parent,Options options) {
            opts=options;
            for(int i=0;i<clips.Length;i++)clips[i]=Make((Noise)i);
            for(int i=0;i<channels.Length;i++){
                var a=channels[i]=Node(i<6?"Тело":i<12?"Сущность":"Кафель",parent).gameObject.AddComponent<AudioSource>();
                a.playOnAwake=false;a.minDistance=2.7f;a.maxDistance=36;
                a.rolloffMode=AudioRolloffMode.Logarithmic;a.dopplerLevel=0;
            }
            channels[25].loop=true;channels[25].clip=clips[(int)Noise.Hum];channels[25].Play();
        }
        public void Step(){channels[25].volume=opts.world*.14f;}
        public void Clear(){for(int i=0;i<25;i++)channels[i].Stop();}
        public void Dispose(){foreach(var a in clips)Object.Destroy(a);}
        public void Sound(Noise id,float volume=1,Vector3? where=null,float side=0,AudioClip custom=null){
            bool other=id>=Noise.Grip && id<=Noise.Gulp;
            int index=where!=null?12+world++%13:other?6+pair++%6:local++%6;
            var a=channels[index];a.Stop();
            a.spatialBlend=where!=null&&!opts.mono?1:0;
            if(where.HasValue)a.transform.position=where.Value;
            a.volume=volume*(where!=null?opts.world:other?opts.pair:opts.body);
            a.panStereo=opts.mono?0:side;
            a.pitch=Random.Range(.92f,1.08f);
            a.clip=custom?custom:clips[(int)id];a.Play();OnVoice?.Invoke(a);
        }
        static AudioClip Make(Noise id){
            const int rate=32000;
            var rng=new System.Random((int)id*47+56);
            float[] duration={.24f,.47f,1.29f,.42f,.38f,.31f,.16f,.67f,.42f,.64f,1.2f,.55f,.26f,.58f,.52f,.73f,5,.51f};
            float[] edge={.17f,.07f,.045f,.055f,.14f,.38f,.85f,.056f,.2f,.03f,.065f,.12f,.47f,.27f,.41f,.085f,.008f,.41f};
            int k=(int)id;
            float seconds=duration[k];var samples=new float[(int)(rate*seconds)];
            float low=0,hiss=0,sub=0,peak=.001f;
            for(int i=0;i<samples.Length;i++){
                float t=(float)i/rate,u=t/seconds;
                float white=(float)rng.NextDouble()*2-1;
                low=Lerp(low,white,edge[k]);hiss=Lerp(hiss,white,.71f);sub=Lerp(sub,low,.036f);
                float body=Sin((75+129*Exp(-t*19))*t*6.28f)*Exp(-t*19);
                float envelope=Min(1,t*900)*Pow(1-u,3.8f);
                float v=low+.58f*sub;
                switch(id){
                    case Noise.Rend:
                        float slap=0;
                        for(int q=0;q<8;q++){
                            float at=.009f+.012f*q+.002f*q*q;
                            slap+=Exp(-Abs(t-at)*(301-22*q))*(1-q*.091f);
                        }
                        float flesh=Sin(t*(944+208*Sin(t*46))+sub*7);
                        v=(1.68f*low+sub*6+.45f*flesh)*slap+(hiss-low)*.24f;
                        envelope=Min(1,t*1200)*Pow(1-u,2.1f);break;
                    case Noise.Pulse:
                        float crack=(white*.62f+low*1.7f)*Exp(-t*79);
                        float bass=Sin(2*PI*(57*t+2.6f*(1-Exp(-79*t))))*Exp(-13*t);
                        float sweep=Sin(2*PI*(133*t+3.1f*(1-Exp(-99*t))))*Exp(-23*t);
                        float echo=(low*1.93f+sub*4)*Exp(-Abs(t-.064f)*42);
                        v=1.28f*bass+.47f*sweep+crack+echo+(low*2+sub*3.9f)*Exp(-8*t);
                        v=Clamp(v*1.24f,-1,1);
                        envelope=Min(1,t*3500)*Pow(1-u,1.8f);break;
                    case Noise.Strike:case Noise.Fall:case Noise.Land:
                        // Fast contact, a short descending body resonance and a
                        // delayed, rough second contact in the concrete space.
                        float pitch=id==Noise.Land?.8f:1;
                        float knock=Sin(6.283f*(52*t+2.35f*(1-Exp(-42*t)))*pitch);
                        float grit=(low-hiss*.33f)*Exp(-t*38)+sub*Exp(-t*9);
                        float tap=Exp(-Abs(t-(id==Noise.Strike?.026f:.05f))*108);
                        v=knock*Exp(-t*16)*.76f+grit*1.35f+tap*(low*1.43f+sub*3.4f);
                        envelope=Min(1,t*1500)*(1-u);break;
                    case Noise.Rush:
                        envelope=Exp(-Abs(t-.078f)*24)*(1-u);v=low-sub*.88f;break;
                    case Noise.Breath:case Noise.Sigh:case Noise.Cloth:
                        envelope=Sin(PI*u)*(.68f+.22f*Sin(7*u));v=low-sub;break;
                    case Noise.Gulp:
                        v=Sin(6.28f*t*(90+110*Exp(-t*6)+8*Sin(38*t)))*.21f+sub*2.9f+low*.45f;
                        envelope=Sin(PI*u)*(1-u)*2;break;
                    case Noise.Drag: v+=.065f*Sin(t*220+3*Sin(38*t));envelope=Sin(u*PI)*(.5f+.5f*Abs(Sin(54*t)));break;
                    case Noise.Grip:case Noise.Bone:case Noise.Crack:
                        envelope*=.17f+Pow(Abs(Cos(t*(74+21*Sin(t*23)))),10);
                        v+=sub*3;break;
                    case Noise.Hum:v=sub*2+low*.16f;envelope=Min(1,Min(u,1-u)*30);break;
                    case Noise.Click:v=hiss-low+.19f*Sin(t*13260);envelope*=Exp(-u*15)+.43f*Exp(-Abs(t-.046f)*540);break;
                    default:v+=body*.57f+sub*.9f;break;
                }
                samples[i]=v*envelope+(i>2870?samples[i-2870]*.15f:0)+(i>4423?samples[i-4423]*.086f:0);
                peak=Max(peak,Abs(samples[i]));
            }
            for(int i=0;i<samples.Length;i++)samples[i]*=.74f/peak;
            var clip=AudioClip.Create(id.ToString(),samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
    }
}
