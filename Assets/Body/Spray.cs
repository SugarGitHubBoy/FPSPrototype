using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Body.Pigment;
using static Body.Sculpt;

namespace Body {
    public sealed partial class Splinters {
        Material stainInk;
        struct Jet {public Transform t; public Vector3 v; public float age,width,life; public bool paint;}
        readonly Jet[] drops=new Jet[136];
        int jetIndex;
        public void Dispose(){
            ClearPaint();
            Object.Destroy(stainInk);
        }
        void InkPool(Sculpt a, Transform parent){
            stainInk=new Material(Resources.Load<Shader>("Spill"));
            var shapes=new Mesh[5];
            for(int i=0;i<shapes.Length;i++)shapes[i]=Spatter(a,719+i);
            for(int i=0;i<stains.Length;i++){
                var t=stains[i]=Node("Кармин",parent);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=shapes[i%shapes.Length];
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=stainInk;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for(int i=0;i<drops.Length;i++){
                drops[i].t=a.Bone(parent,i%6==0?Iris:i%8==0?Flesh:Blood,i%3==0?Cut.Shard:Cut.Oval);
                drops[i].t.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        // A shared mesh for a broken-edged pool, radial streaks and satellite drops.
        static Mesh Spatter(Sculpt a,int seed) {
            var mesh=a.Dynamic("Осколки краски");
            var rng=new System.Random(seed);
            float R()=>(float)rng.NextDouble();
            var vertices=new List<Vector3>();var indices=new List<int>();var colors=new List<Color>();
            Color wine=new Color(.074f,.001f,.009f),red=new Color(.372f,.006f,.018f);
            void Blot(Vector3 o,float angle,float radius,float stretch,int n,float rough){
                int first=vertices.Count;
                vertices.Add(o);colors.Add(Color.Lerp(wine,red,R()*.53f));
                var axis=V(Cos(angle),0,Sin(angle));var side=V(-axis.z,0,axis.x);
                for(int i=0;i<n;i++){
                    float t=i*2*PI/n;
                    vertices.Add(o+(axis*Cos(t)*stretch+side*Sin(t))*radius*(1+R()*rough));
                    colors.Add(Color.Lerp(wine,red,R()));
                    indices.Add(first);indices.Add(first+1+i);indices.Add(first+1+((i+1)%n));
                }
            }
            Blot(Vector3.zero,0,.227f,1.08f,67,.63f);
            for(int j=0;j<68;j++){
                float angle=R()*2*PI;
                var dir=V(Cos(angle),0,Sin(angle));
                float size=.003f+.028f*Pow(R(),1.7f);
                var o=dir*(.142f+Pow(R(),1.85f)*.62f);
                Blot(o,angle,size,j%6==1?7.2f:1.28f,7,.32f);
            }
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();
            return mesh;
        }
        public void Spray(Vector3 point,Vector3 direction,bool kill,bool head=false,bool narrow=false){
            float range=Vector3.Distance(point,game.motor.Sight.origin);
            stain=Max(stain,(kill?1:.64f)*InverseLerp(3.72f,.96f,range));
            var spray=Quaternion.LookRotation(direction.normalized);
            int n=kill?46:22;
            float force=kill?1.53f:1;
            for(int i=0;i<n;i++){
                ref var j=ref drops[jetIndex++%drops.Length];
                j.age=0;j.life=Random.Range(.28f,.67f);j.paint=i%7==0;
                j.t.gameObject.SetActive(true);
                j.t.position=point+Random.insideUnitSphere*.057f;
                j.width=Random.Range(.009f,.041f)*force;
                float angle=i*2.39f,cone=Random.Range(.54f,1.3f);
                j.v=spray*V(Cos(angle)*cone,Sin(angle)*cone,(i%5==1?-.62f:1)*Random.Range(.28f,1.43f))*Random.Range(2.2f,6.6f)*force;
                if(narrow)j.v=spray*V(Cos(angle)*6.7f,Sin(angle)*.49f,Random.Range(.7f,4.8f));
                j.v.y+=narrow?.79f:head?2.45f:1.1f;
            }
            if(Physics.Raycast(point,direction,out var wall,kill?8:4.7f,1))
                Mark(wall.point,wall.normal,kill?1.54f:.81f);
            if(kill && Physics.Raycast(point,Vector3.down,out var floor,3.8f,1))
                Mark(floor.point,floor.normal,1.24f);
        }
        void Fluid(float dt){
            for(int i=0;i<drops.Length;i++){
                ref var j=ref drops[i]; if(j.life<=0)continue;
                j.age+=dt;
                j.v+=Vector3.down*(16*dt);
                var delta=j.v*dt;
                if(j.paint && Physics.Raycast(j.t.position,delta,out var h,delta.magnitude+.012f,1)){
                    Mark(h.point,h.normal,Random.Range(.117f,.489f));j.life=0;
                }
                if(j.age>j.life){j.life=0;j.t.gameObject.SetActive(false);continue;}
                float width=j.width*(1-j.age/j.life);
                j.t.position+=delta;
                j.t.rotation=Quaternion.FromToRotation(Vector3.up,j.v.normalized);
                j.t.localScale=V(width,width*(1.1f+.91f*j.v.magnitude)*(.34f+.66f*Exp(-j.age*6)),width*.84f);
            }
        }
    }
}
