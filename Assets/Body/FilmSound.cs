using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;
namespace Body {
    // When recording slower than real time, mix the game's source samples at
    // their simulation timestamps. Stereo positions are sampled at onset.
    public sealed class FilmSound {
        const int Hz=32000;
        readonly float[] mix;
        readonly Pool pool;
        public FilmSound(Pool g,int seconds){pool=g;mix=new float[Hz*seconds*2];}
        public void Cue(AudioSource voice,float time){
            var clip=voice.clip;
            int channels=clip.channels,frames=clip.samples;
            var raw=new float[frames*channels];
            if(!clip.GetData(raw,0))return;
            int first=Max(0,RoundToInt(time*Hz));
            float gain=voice.volume,pan=voice.panStereo;
            double step=(double)voice.pitch*clip.frequency/Hz;
            if(step<=0)return;
            if(voice.spatialBlend>.5f){
                var dif=voice.transform.position-pool.motor.eye.transform.position;
                pan=Vector3.Dot(dif.normalized,pool.motor.eye.transform.right);
                gain*=Min(1,2.7f/Max(1,dif.magnitude));
            }
            pan=Clamp(pan,-1,1);
            float l=Sqrt(1-pan)*gain,r=Sqrt(1+pan)*gain;
            // Check the exact source index we will read. Rounding a float
            // again on the final sample can land one frame beyond the clip.
            for(int j=0,index=first*2;index<mix.Length-1;j++,index+=2){
                int src=(int)(j*step);
                if((uint)src>=(uint)frames)break;
                int offset=src*channels;
                mix[index]+=raw[offset]*l;
                mix[index+1]+=raw[offset+(channels>1?1:0)]*r;
            }
        }
        public void Save(string dir){
            using var w=new BinaryWriter(File.Create(System.IO.Path.Combine(dir,"stereo.s16le")));
            foreach(var sample in mix)w.Write((short)(Clamp(sample*.758f,-1,1)*32765));
        }
    }
}
