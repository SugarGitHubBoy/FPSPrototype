using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using static Body.Pigment;
using static UnityEngine.Mathf;

namespace Body {
    // All silhouettes are lofted from asymmetric rings. Closed ends allow a
    // joint to separate without opening a hole into the mesh.
    public enum Cut { Oval, Tendon, Calf, Knuckle, Nail, Scythe, Chest, Jaw, Foot, Pin, Shard, Hood, Sleeve, Hand, Plume }
    public sealed class Sculpt {
        public readonly Pool game;
        readonly Dictionary<Cut,Mesh> meshes=new Dictionary<Cut,Mesh>();
        public Sculpt(Pool g){ game=g; }
        public void Dispose(){foreach(var mesh in meshes.Values)Object.Destroy(mesh);}
        public static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        public static Transform Node(string name,Transform root=null,Vector3 position=default){
            var t=new GameObject(name).transform;t.SetParent(root,false);t.localPosition=position;t.gameObject.layer=2;return t;
        }
        Mesh Loft(Cut cut){
            if(meshes.TryGetValue(cut,out var mesh))return mesh;
            float[] rings;float arc=0,bend=0;
            switch(cut) {
                case Cut.Hood:rings=new[]{.93f,.96f,.86f,.91f,.93f,1,.96f,.9f,.83f,.68f,.42f,.17f};bend=-.08f;arc=.047f;break;
                case Cut.Hand:rings=new[]{.62f,.69f,.84f,.91f,.98f,1,1,.99f,.94f,.87f,.67f};bend=-.09f;arc=.047f;break;
                case Cut.Sleeve:rings=new[]{.42f,.85f,.95f,1,.92f,.89f,.92f,.84f,.78f,.8f,.77f,.47f};arc=-.046f;break;
                case Cut.Plume:rings=new[]{.01f,.26f,.49f,.65f,.73f,.92f,.98f,1,.95f,.91f,.83f,.68f,.59f,.4f,.24f,.012f};arc=-1.24f;bend=-.28f;break;
                case Cut.Tendon:rings=new[]{.25f,.76f,.88f,.95f,1,.96f,.80f,.71f,.64f,.54f,.56f,.31f};arc=.055f; break;
                case Cut.Calf:rings=new[]{.48f,.78f,.98f,1,.91f,.8f,.59f,.48f,.43f,.39f};bend=-.08f;break;
                case Cut.Knuckle:rings=new[]{.51f,.98f,.95f,.89f,.86f,1,.6f};arc=.03f;break;
                case Cut.Nail:rings=new[]{.4f,.94f,1,.9f,.76f,.58f,.13f};bend=-.18f;break;
                case Cut.Scythe:rings=new[]{.024f,.32f,.54f,.74f,.95f,1,.97f,.92f,.85f,.73f,.57f,.36f,.04f};arc=-.82f;bend=-.084f;break;
                case Cut.Chest:rings=new[]{.62f,.69f,.67f,.71f,.82f,.92f,.95f,1,.98f,.91f,.55f,.34f};bend=.05f;break;
                case Cut.Jaw:rings=new[]{.31f,.61f,.72f,.81f,.93f,1,.95f,.91f,.69f,.21f};bend=.09f;break;
                case Cut.Foot:rings=new[]{.46f,.92f,1,.86f,.72f,.66f,.55f};bend=.13f;break;
                case Cut.Pin:rings=new[]{.95f,1,1,.96f};break;
                case Cut.Shard:rings=new[]{.06f,.94f,1,.36f,.01f};arc=-.23f;break;
                default:rings=new[]{.08f,.57f,.76f,.91f,.99f,1,.98f,.91f,.75f,.54f,.07f};break;
            }
            int n=cut==Cut.Scythe?8:cut==Cut.Shard?5:cut==Cut.Oval?16:14;
            var pts=new List<Vector3>();var indices=new List<int>();
            for(int j=0;j<rings.Length;j++){
                float h=(float)j/(rings.Length-1),curve=4*h*(1-h);
                for(int i=0;i<n;i++){
                    float a=2*PI*i/n+.062f*Sin(4*h+i);
                    float r=rings[j]*.5f*(1+.045f*Sin(i*13.4f+j*3.46f));
                    pts.Add(V(Cos(a)*r+arc*curve,h-.5f,Sin(a)*r+bend*curve));
                    int b=j*n+i,c=j*n+(i+1)%n;
                    if(j>0)indices.AddRange(new[]{b-n,b,c,c,c-n,b-n});
                }
            }
            int end=pts.Count-n;
            for(int i=1;i<n-1;i++)indices.AddRange(new[]{0,i,i+1,end,end+i+1,end+i});
            mesh=new Mesh{name="Кисть / "+cut};mesh.SetVertices(pts);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
            // Bias normals toward the larger painted planes.
            var normals=mesh.normals;
            for(int j=0;j<normals.Length;j++){
                Vector3 v=normals[j];normals[j]=V(Round(v.x*7),Round(v.y*7),Round(v.z*7)).normalized;
            }
            mesh.normals=normals;meshes.Add(cut,mesh);return mesh;
        }
        public Mesh Dynamic(string name){
            var mesh=new Mesh{name=name};mesh.MarkDynamic();meshes.Add((Cut)(1000+meshes.Count),mesh);return mesh;
        }
        public Transform Part(Transform root,Pigment p,Vector3 pos,Vector3 size,Cut cut=Cut.Oval,Vector3 rot=default){
            var t=Node(cut.ToString(),root,pos);
            t.localEulerAngles=rot;t.localScale=size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=Loft(cut);
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=game.Ink(p);
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return t;
        }
        public Transform Bone(Transform parent,Pigment c,Cut cut=Cut.Tendon)=>Part(parent,c,default,Vector3.one,cut);
        public static void Span(Transform t,Vector3 a,Vector3 b,float w,float flat=1){
            var delta=b-a;
            t.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,delta.normalized));
            t.localScale=V(w,delta.magnitude+w*.42f,w*flat);
        }
        public Transform Mask(Transform head,bool self,bool heavy=false) {
            Part(head,Charcoal,V(0,.031f,-.031f),V(.264f,.321f,.261f),Cut.Hood);
            if(!self){
                Part(head,Coat,V(-.014f,.019f,-.062f),V(.326f,.391f,.295f),Cut.Hood,V(-13,10,7));
                Part(head,Black,V(0,.021f,.043f),V(.299f,.326f,.19f),Cut.Jaw);
                for(int s=-1;s<=1;s+=2){
                    Part(head,Leather,V(.131f*s,.025f,.061f),V(.063f,.332f,.094f),Cut.Tendon,V(4,0,s*9));
                    Part(head,Ink,V(.09f*s,.145f,.071f),V(.067f,.171f,.055f),Cut.Tendon,V(0,0,s*51));
                    Part(head,Ash,V(.112f*s,.104f,.109f),V(.014f,.17f,.012f),Cut.Shard,V(5,0,s*31));
                }
            }
            if(!self)head=Node("Лицо",head);
            var jaw=Part(head,self?Skin:Shadow,V(0,-.076f,.022f),V(.162f,.129f,.172f),Cut.Jaw);
            Part(head,Black,V(0,-.083f,.102f),V(.105f,.017f,.023f));
            Part(head,Horn,V(0,.031f,.067f),V(.246f,.248f,.174f),Cut.Jaw);
            Part(head,Horn,V(0,-.021f,.141f),V(.054f,.134f,.053f),Cut.Nail,V(-29,0,180));
            for(int s=-1;s<=1;s+=2){
                Part(head,self?Skin:Shadow,V(.103f*s,-.013f,0),V(.03f,.071f,.043f));
                Part(head,Horn,V(.069f*s,-.047f,.098f),V(.086f,.111f,.084f),Cut.Jaw,V(6,0,-s*17));
                var socket=Node("Линза",head,V(.058f*s,.025f+.006f*s,.141f));
                socket.localEulerAngles=V(-3,17*s,0);socket.localScale=Vector3.one*(s>0?1.07f:.95f);
                Part(socket,Black,default,V(.119f,.132f,.041f));
                Part(socket,Gold,V(0,0,.012f),V(.109f,.119f,.039f));
                Part(socket,Eye,V(0,0,.028f),V(.092f,.106f,.024f));
                Part(head,Black,V(.047f*s,.098f,.129f),V(.018f,.108f,.015f),Cut.Shard,V(22,0,-s*78));
                Part(head,Ink,V(.118f*s,.029f,.054f),V(.047f,.186f,.029f),Cut.Pin,V(88,0,9));
                Part(socket,Ash,V(-.014f,.023f,.039f),V(.018f,.005f,.004f),Cut.Shard,V(0,0,35));
                if(heavy)Part(head,Gold,V(.125f*s,.033f,-.04f),V(.055f,.235f,.093f),Cut.Knuckle);
            }
            return jaw;
        }
    }

    // One continuous surface per finger. Joint rings share positions and normals
    // through the bend, including the inside of a closed fist.
    public sealed class Palm {
        public Transform root,iris,lid,glint;
        readonly bool beast;
        readonly int side;
        readonly Mesh skin;
        const int Sides=10, Rings=14;
        readonly Vector3[] verts;
        readonly Transform[] nails;
        readonly Vector3[] origins;
        readonly int count;
        static readonly float[] radius={1.16f,1.08f,.98f,.95f,1,.96f,.85f,.81f,.87f,.78f,.75f,.68f,.47f,.08f};
        static readonly float[] joint={0,.25f,.53f,.84f,1,1.2f,1.49f,1.8f,2,2.24f,2.49f,2.73f,2.91f,3};
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        public Palm(Sculpt art,Transform parent,int sign,bool grip){
            beast=grip;side=sign;count=beast?4:5;
            root=Sculpt.Node(grip?"Хват":"Кисть",parent);
            Pigment paint=grip?Charcoal:Skin;
            art.Part(root,paint,V(0,0,.005f),V(grip?.149f:.11f,.144f,.058f),Cut.Hand,V(90,0,0));
            art.Part(root,paint,V(-side*.031f,-.012f,.009f),V(.061f,.098f,.053f),Cut.Oval,V(64,-side*24,0));
            art.Part(root,grip?Ink:Leather,V(0,-.003f,-.055f),V(grip?.128f:.094f,.029f,.077f),Cut.Pin,V(87,-6,0));
            art.Part(root,grip?Shadow:Gold,V(0,-.003f,-.067f),V(grip?.13f:.096f,.007f,.079f),Cut.Pin,V(87,-6,0));
            nails=new Transform[count];origins=new Vector3[count];
            skin=art.Dynamic("Сухожилия");
            var fingers=Sculpt.Node("Пальцы",root);
            fingers.gameObject.AddComponent<MeshFilter>().sharedMesh=skin;
            fingers.gameObject.AddComponent<MeshRenderer>().sharedMaterial=art.game.Ink(paint);
            verts=new Vector3[count*Rings*Sides];
            var triangles=new List<int>();
            for(int j=0;j<count;j++){
                float fan=j-(grip?2:2.5f);
                float x=fan*side*(grip?.046f:.024f);
                var o=origins[j]=j==0?V(-side*(grip?.061f:.044f),-.013f,.003f):V(x,-.0035f*fan*fan,.064f-.006f*Abs(j-2));
                float w=grip?.049f:.026f;
                art.Part(root,paint,o,V(w*1.1f,w,w*1.44f));
                if(j>0){
                    art.Part(root,grip?Leather:Thread,V(x*.82f,.023f-.002f*fan*fan,.019f),V(w*.31f,.091f,.012f),Cut.Tendon,V(90,side*fan*8,0));
                    art.Part(root,grip?Ink:Shadow,V(x*.86f+w*.23f,.022f-.002f*fan*fan,.032f),V(.0034f,.044f,.007f),Cut.Shard,V(86,side*fan*9,0));
                }
                nails[j]=art.Part(root,grip?Nail:Skin,default,V(w*.64f,w*.72f,w*.23f),Cut.Nail);
                for(int k=1;k<Rings;k++)for(int l=0;l<Sides;l++){
                    int b=(j*Rings+k)*Sides+l,c=(j*Rings+k)*Sides+(l+1)%Sides;
                    triangles.AddRange(new[]{b-Sides,c,b,c,b-Sides,c-Sides});
                }
            }
            skin.vertices=verts;skin.triangles=triangles.ToArray();
            if(grip) {
                lid=Sculpt.Node("Глаз Хвата",root,V(.001f,.032f,.012f));lid.localEulerAngles=V(0,47,0);
                art.Part(lid,Ink,default,V(.084f,.016f,.048f));
                art.Part(lid,Gold,V(0,.005f,0),V(.068f,.011f,.032f));
                iris=Sculpt.Node("Зрачок",lid,V(0,.012f,0));
                art.Part(iris,Honey,default,V(.033f,.008f,.031f));
                art.Part(iris,Black,V(0,.005f,0),V(.008f,.004f,.029f));
                glint=art.Part(iris,White,V(-.007f,.007f,.005f),V(.005f,.004f,.005f));
            }
        }
        public void Shape(float curl,float pinch,float tremor=0){
            for(int j=0;j<count;j++){
                bool thumb=j==0;
                float c=j>0&&j<=2?Lerp(curl,.05f,pinch):Clamp01(curl);
                float fan=j-(beast?2:2.5f);
                float len=beast?(thumb?.041f:.054f-.004f*Abs(fan)):thumb?.031f:.044f-.005f*Abs(j-2);
                float w=beast?.021f:thumb?.013f:.0118f-.0007f*Abs(fan);
                var start=origins[j];
                var q=thumb?Quaternion.Euler(12+4*c+tremor,-side*(47-67*c),-side*56):
                    Quaternion.Euler((beast?2:-8)+54*c+fan*4-(j==1?7:0),side*fan*((beast?19:11)-8*c),-side*fan*7);
                var mid=q*Quaternion.Euler(thumb?28:10+74*c+fan*5,0,0);
                var end=mid*Quaternion.Euler(thumb?15:7+44*c,0,0);
                var p1=start+q*Vector3.forward*len;
                var p2=p1+mid*Vector3.forward*len*.715f;
                var p3=p2+end*Vector3.forward*len*.64f;
                for(int k=0;k<Rings;k++){
                    float a=joint[k];
                    var p=a<1?Vector3.Lerp(start,p1,a):a<2?Vector3.Lerp(p1,p2,a-1):Vector3.Lerp(p2,p3,a-2);
                    var rot=a<1.5f?Quaternion.Lerp(q,mid,(a-.78f)/.44f):Quaternion.Lerp(mid,end,(a-1.78f)/.44f);
                    for(int l=0;l<Sides;l++){
                        float angle=l*(2*PI/Sides);
                        verts[(j*Rings+k)*Sides+l]=p+rot*V(Cos(angle),Sin(angle)*.95f,0)*w*radius[k];
                    }
                }
                nails[j].localPosition=Vector3.Lerp(p2,p3,.51f)+end*Vector3.up*w*.691f;
                nails[j].localRotation=end*Quaternion.Euler(95,0,0);
            }
            skin.vertices=verts;skin.RecalculateNormals();skin.RecalculateBounds();
        }
    }
}
