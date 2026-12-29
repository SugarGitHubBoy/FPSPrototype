using UnityEngine;
using Unity.Cinemachine;
using System.Collections.Generic;

namespace Prototype.FPS
{
    // Single-scene combat blockout. No scene search, custom layers or imported meshes.
    public sealed partial class Arena : MonoBehaviour
    {
        public Shader brushShader;
        readonly Dictionary<string, Material> inks = new Dictionary<string, Material>();
        const string Ink = "100F21", Blue = "1726AE", Rose = "AA6999", Chalk = "CDC4AD",
            Ochre = "A0743C", Red = "781F39", Ember = "FF783E";
        GameObject hall, door, kit, gate, ember, hand, cuff, cigarette;
        bool burning, trackingSmoke;
        float smokeHeld, puff;
        PlayerMotor runner;
        AudioSource audioOut;
        AudioClip rip, tap, boom;
        float finishBuffer, clock, latch, lift, cooldown, hitTimer, swing, end, hurt;
        int health;
        readonly List<Fighter> fighters = new List<Fighter>();
        readonly List<GameObject> debris = new List<GameObject>();
        bool lit, won;
        static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);

        GameObject Shape(string id, Vector3 pos, Vector3 size, string ink,
            bool solid = false, Transform parent = null, bool sphere = false)
        {
            var o = GameObject.CreatePrimitive(sphere ? PrimitiveType.Sphere : PrimitiveType.Cube);
            o.name = id;
            o.transform.SetParent(parent ? parent : hall.transform, false);
            o.transform.localPosition = pos;
            o.transform.localScale = size;
            if (!solid) { o.GetComponent<Collider>().enabled = false; o.layer = 2; }
            if (!inks.TryGetValue(ink, out Material mat))
            {
                ColorUtility.TryParseHtmlString("#" + ink, out Color c);
                mat = new Material(brushShader);
                mat.SetColor("_BaseColor", c);
                inks.Add(ink, mat);
            }
            o.GetComponent<Renderer>().sharedMaterial = mat;
            return o;
        }
        GameObject Group(string id, Vector3 pos)
        {
            var o = new GameObject(id);
            o.transform.SetParent(hall.transform, false);
            o.transform.localPosition = pos;
            return o;
        }

        void Start()
        {
            hall = new GameObject("Concrete");
            hall.transform.SetParent(transform, false);
            var main = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            main.transform.SetParent(transform, false);
            main.tag = "MainCamera";
            Camera cam = main.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            main.AddComponent<CinemachineBrain>();
            var view = new GameObject("Sight").AddComponent<CinemachineCamera>();
            view.transform.SetParent(transform, false);
            var lens = view.Lens;
            lens.FieldOfView = 75;
            lens.NearClipPlane = .03f;
            lens.FarClipPlane = 110;
            view.Lens = lens;
            var pawn = new GameObject("Player");
            pawn.transform.SetParent(transform, false);
            pawn.SetActive(false);
            pawn.layer = 2;
            runner = pawn.AddComponent<PlayerMotor>();
            runner.eye = view;
            pawn.SetActive(true);
            audioOut = main.AddComponent<AudioSource>();
            tap = Noise(.095f,.46f,14);
            rip = Noise(.46f,.85f,21);
            boom = Noise(.64f,.08f,42);
            MakeRoom();
            CreatePair();
            ResetRun();
        }

        static AudioClip Noise(float duration, float edge, int seed)
        {
            int n = (int)(24000 * duration);
            var data = new float[n];
            var rand = new System.Random(seed);
            float last = 0;
            for (int i=0; i<n; i++)
            {
                float t = (float)i/n;
                last = Mathf.Lerp(last, (float)rand.NextDouble()*2-1, edge);
                data[i] = last * (1-t)*(1-t) * Mathf.Min(1, i/14f) * .68f;
            }
            var clip = AudioClip.Create("Impact " + seed, n, 1, 24000, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Layer 0 is architecture. Breakable silhouettes are queried analytically.
        sealed class Fighter
        {
            public Transform root;
            public Transform[] parts = new Transform[6];
            public Vector3[] rest = new Vector3[6];
            public int hp;
            public float stun, wind, wait, phase, counter, hungerOpen;
            public Vector3 intent;
            public bool lastRoom;
            public Vector3 Pos => root.position;
        }

        void MakeRoom()
        {
            Shape("Floor",V(0,-.25f,22),V(16,.5f,52),Chalk,true);
            Shape("Ceiling",V(0,3.8f,0),V(7,.25f,8),Chalk,true);
            Shape("Back",V(0,1.9f,-3.9f),V(7,4,.2f),Blue,true);
            Shape("Lintel",V(0,3.32f,4),V(2,1.2f,.25f),Chalk,true);
            for (int i=-1; i<=1; i+=2)
            {
                Shape("Room",V(i*3.4f,1.9f,0),V(.2f,4,8),Chalk,true);
                Shape("Jamb",V(i*2.15f,1.9f,4),V(2.5f,4,.24f),Chalk,true);
                Shape("Wall",V(i*7.9f,4,25),V(.2f,8,43),Blue,true);
                Shape("Front",V(i*5.5f,4,4),V(5,8,.25f),Blue,true);
                Shape("Exit frame",V(i*4.5f,4,43),V(7,8,.36f),Blue,true);
                for (int j=0; j<10; j++)
                {
                    Shape("Slab",V(i*7.55f,3.9f,6+j*4),V(.52f,7.8f,.28f),Ink,true);
                    Shape("Light",V(i*7.23f,4.7f,6+j*4),V(.11f,2.4f,.12f),j%3==0?Ember:Chalk);
                }
            }
            Shape("Above room",V(0,5.9f,4),V(6,4.6f,.25f),Ink,true);
            Shape("Roof",V(0,8,25),V(16,.5f,44),Ink,true);
            Shape("Run wall",V(4.32f,2.75f,16.75f),V(7.36f,5.5f,9.5f),Blue,true);
            Shape("Paint",V(.63f,1.1f,16.75f),V(.012f,.28f,9.48f),Ochre);
            Shape("Steel",V(0,3.6f,27.5f),V(16,4.96f,.52f),Ink,true);
            Shape("Edge",V(0,1.18f,27.22f),V(16,.12f,.05f),Ochre);
            Shape("Light",V(0,3,46),V(16,9,.2f),Chalk,true);
            door = Shape("Door",V(0,1.38f,4),V(1.84f,2.8f,.18f),Ink,true);
            gate = Shape("Exit",V(0,1.8f,43),V(2,3.6f,.2f),Ochre,true);
            kit = Group("Kit", V(0,.085f,2.45f));
            Shape("Pack",V(.08f,0,0),V(.24f,.16f,.34f),Red,false,kit.transform);
            Shape("Band",V(.08f,.083f,.06f),V(.24f,.01f,.09f),Chalk,false,kit.transform);
            Shape("Knife prop",V(-.22f,-.04f,-.12f),V(.08f,.08f,.23f),Ink,false,kit.transform);
            Shape("Metal",V(-.22f,-.06f,.15f),V(.072f,.035f,.31f),Ochre,false,kit.transform);
            hand = new GameObject("Hand proxy");
            hand.transform.SetParent(runner.eye.transform,false);
            cuff = Shape("Wrist",V(0,0,-.06f),V(.115f,.135f,.26f),Ink,false,hand.transform,true);
            Shape("Glove",V(0,.036f,.065f),V(.125f,.12f,.15f),Ochre,false,hand.transform,true);
            cigarette = Shape("Cigarette",V(-.035f,.10f,.11f),V(.011f,.011f,.09f),Chalk,false,hand.transform);
            ember = Shape("Ember",V(0,0,.51f),V(1.05f,1.05f,.12f),Ember,false,cigarette.transform,true);
        }

        void Spawn(float x,float z,bool last)
        {
            var f = new Fighter {root=Group("Target",V(x,0,z)).transform,
                lastRoom=last, hp=3, wait=.24f+fighters.Count*.09f};
            fighters.Add(f);
            void Part(int index,Vector3 centre,Vector3 size,string ink)
            {
                f.rest[index]=centre;
                f.parts[index]=Shape("Zone "+index,centre,size,ink,false,f.root,true).transform;
            }
            Part(0,V(0,1.17f,0),V(.65f,.91f,.42f),Ink);
            Part(1,V(0,1.75f,0),V(.36f,.42f,.38f),Chalk);
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                Part(2+i,V(side*.396f,1.18f,0),V(.22f,.8f,.24f),Red);
                Part(4+i,V(side*.175f,.46f,0),V(.27f,.92f,.33f),Ink);
            }
        }

        void ResetRun(bool intro=true)
        {
            foreach(var f in fighters) { f.root.gameObject.SetActive(false); Destroy(f.root.gameObject); }
            ResetPair();
            fighters.Clear();
            foreach(var d in debris) if(d) { d.SetActive(false); Destroy(d); }
            debris.Clear();
            finishBuffer = clock = latch = lift = cooldown = hitTimer = swing = end = hurt = 0;
            health=4;
            smokeHeld=puff=0;
            trackingSmoke=false; burning=!intro;
            cigarette.SetActive(false);
            lit = !intro;
            won = false;
            hall.SetActive(!intro);
            kit.SetActive(intro);
            hand.SetActive(!intro);
            ember.SetActive(false);
            if(!intro) { clock=2; latch=2; }
            door.transform.position = V(0,intro?1.38f:4.7f,4);
            gate.transform.position = V(0,1.8f,43);
            Spawn(0,8,false);
            Spawn(-3.3f,13,false);
            Spawn(-.95f,19,false);
            Spawn(.2f,32,true);
            Spawn(-3,36,true);
            Spawn(3,39,true);
            runner.Respawn(V(0,.05f,intro?0:4.9f));
        }

        void Sound(AudioClip clip,float volume=1f) { audioOut.PlayOneShot(clip,volume); }
        static Vector3 Flat(Vector3 v) => V(v.x,0,v.z);

        void Approach(Fighter f, Vector3 delta)
        {
            var p=f.Pos+delta;
            p.z=Mathf.Clamp(p.z,f.lastRoom?28.7f:5.1f,f.lastRoom?42:26.3f);
            float maxX=f.lastRoom?6.65f:.1f;
            p.x=Mathf.Clamp(p.x,-6.65f,maxX);
            f.root.position=p;
        }

        void Separate()
        {
            for(int i=0;i<fighters.Count;i++)
            for(int j=i+1;j<fighters.Count;j++)
            {
                var a=fighters[i];
                var b=fighters[j];
                if(a==held || b==held || a.hp<=0 || b.hp<=0 || a.lastRoom!=b.lastRoom) continue;
                Vector3 off=Flat(a.Pos-b.Pos);
                float d=off.magnitude;
                if(d>=.87f) continue;
                Vector3 move=(d>.001f?off/d:Vector3.right)*((.87f-d)*.5f);
                Approach(a,move);
                Approach(b,-move);
            }
        }

        void Think(Fighter f,Vector3 p,float dt)
        {
            if(f.hp<=0) return;
            Vector3 diff=Flat(p-f.Pos);
            float distance=diff.magnitude;
            f.stun-=dt; f.wait-=dt; f.counter-=dt; f.hungerOpen-=dt;
            bool active=f!=held && (f.lastRoom ? p.z>27.8f : p.z>4.25f && p.z<27.25f) && distance<12;
            bool limping=!f.parts[4].gameObject.activeSelf || !f.parts[5].gameObject.activeSelf;
            if(active && !IsOpen(f) && f.wind<=0)
            {
                f.root.rotation=Quaternion.LookRotation(distance>.01f?diff:Vector3.forward);
                if(distance>1.3f)
                {
                    Approach(f,diff.normalized*dt*(limping?1.4f:3.65f));
                    f.phase+=dt*(limping?6:11);
                }
                else if(f.wait<=0 && p.y<1.3f)
                {
                    f.intent=p;
                    f.wind=.46f;
                    Sound(tap,.45f);
                }
            }
            if(f.wind>0)
            {
                f.wind-=dt;
                if(f.wind<=0)
                {
                    f.wait=.83f;
                    if(active && runner.JustDodged && Vector3.Distance(p,f.intent)>=.86f)
                        f.counter=.5f;
                    if(active && hurt<=0 && Vector3.Distance(p,f.intent)<.86f && distance<1.95f)
                    {
                        hurt=.55f; health--; runner.Impact(-.05f); Sound(boom);
                        cuff.GetComponent<Renderer>().sharedMaterial=inks[Red];
                    }
                }
            }
            float dip=(limping ? .19f:0)+(IsOpen(f) ? .36f:0);
            for(int i=0;i<6;i++)
            {
                Transform part=f.parts[i];
                var pos=f.rest[i];
                pos.y-=dip*(i>=4 ? .34f:1);
                if(i==1 && IsOpen(f)) pos.z+=.27f;
                if(i>=2) pos.z+=Mathf.Sin(f.phase)*(i==2||i==5?1:-1)*.16f;
                if((i==2||i==3) && f.wind>0) {pos.y+=.36f;pos.z+=.52f-f.wind*1.6f;}
                part.localPosition=pos;
            }
        }

        void Stain(Vector3 p,float size)
        {
            var mark=Shape("Blood",V(p.x,.012f+debris.Count*.00009f,p.z),
                V(size,.016f,size*.61f),Red,false,null,true);
            mark.transform.rotation=Quaternion.Euler(0,Random.Range(0,180),0);
            debris.Add(mark);
        }

        void Break(Fighter f,int i,Vector3 impulse)
        {
            var part=f.parts[i];
            if(!part.gameObject.activeSelf) return;
            var obj=Shape("Fragment",part.position,part.localScale,i<2?Red:Ink,false,null,true);
            part.gameObject.SetActive(false);
            // Physical fragments on the Ignore Raycast layer, with simple box colliders.
            var box=obj.AddComponent<BoxCollider>();
            var rb=obj.AddComponent<Rigidbody>();
            Physics.IgnoreCollision(box,runner.GetComponent<CharacterController>());
            rb.AddForce(impulse,ForceMode.VelocityChange);
            rb.AddTorque(Random.onUnitSphere*9,ForceMode.VelocityChange);
            debris.Add(obj);
        }

        void Strike(bool finish,bool melee)
        {
            Ray ray=runner.Sight;
            Fighter selected=null;
            int zone=0;
            float best=float.PositiveInfinity;
            foreach(var f in fighters)
            {
                if(f.hp<=0) continue;
                if(finish && (!IsOpen(f) || f==held)) continue;
                if(melee || finish)
                {
                    Vector3 d=f.Pos+Vector3.up-ray.origin;
                    if(runner.RunningWall) d.y=(f.Pos.y+1.6f)-(runner.transform.position.y+.45f);
                    float dist=d.magnitude;
                    float dot=Vector3.Dot(ray.direction,d.normalized);
                    if(dist>2.42f || dot<(dist<=1.05f ? .05f : .36f)) continue;
                    if(Physics.Linecast(ray.origin,f.Pos+Vector3.up*1.35f,1)) continue;
                    float score=dist*.06f-dot;
                    if(score<best) { best=score; selected=f; zone=0; }
                }
                else
                {
                    for(int i=0;i<6;i++)
                    {
                        Transform part=f.parts[i];
                        if(!part.gameObject.activeSelf) continue;
                        var bounds=new Bounds(part.position,part.localScale+Vector3.one*.055f);
                        if(bounds.IntersectRay(ray,out float t) && t<best && !Physics.Raycast(ray,t,1))
                        {best=t;selected=f;zone=i;}
                    }
                }
            }
            if(finish && (selected==null || swing>.24f)) return;
            if(finish) finishBuffer=0;
            if(!finish) cooldown=melee ? .23f:.145f;
            swing=finish ? .29f:melee ? .19f:.08f;
            Sound(melee||finish?rip:tap,.68f);
            runner.Impact(finish ? .048f:.022f);
            if(selected==null) return;
            var target=selected;
            target.wind=0;
            target.stun=.95f;
            target.wait=1.02f;
            target.hp-=finish?3:melee?2:1;
            var dir=ray.direction;
            Stain(target.Pos,.55f);
            Sound(boom,finish?1:.6f);
            if(target.hp>0)
            {
                if(zone>=2) Break(target,zone,dir*4+Vector3.up*2);
                Approach(target,Flat(dir)*.33f);
                return;
            }
            bool slide=finish&&runner.Sliding, wall=finish&&runner.RunningWall;
            bool counter=finish&&!slide&&!wall&&target.counter>0;
            Vector3 along=Flat(runner.Velocity).normalized;
            if(along.sqrMagnitude<.1f) along=Flat(dir).normalized;
            Vector3 across=Vector3.Cross(Vector3.up,along);
            for(int i=0;i<6;i++)
            {
                float side=i%2==0?1:-1;
                Vector3 v=dir*3+Vector3.up*2;
                if(slide) v=i>=4?across*side*3:along*6+Vector3.up*5;
                else if(wall) v=along*7+across*side*3+Vector3.up;
                else if(counter) v=across*side*6+Vector3.up*3;
                else if(finish) v=dir*6+Vector3.up*(i==1?6:1);
                Break(target,i,v+Random.insideUnitSphere*1.3f);
            }
            Stain(target.Pos,1.65f);
            if(finish)
            {
                Remember(target.hungerOpen>0 ? 'P' : 'H');
                runner.Carry();
                if(hitTimer>0) health=Mathf.Min(4,health+1);
                hitTimer=0;
            }
        }
        void Smoke(float dt)
        {
            puff=Mathf.Max(0,puff-dt);
            bool busy=runner.Dodging || runner.RunningWall || runner.Sliding || held!=null ||
                runner.Fire || runner.Melee || runner.Snap || runner.Finish || runner.Grip || swing>0;
            if(runner.SmokePress) { smokeHeld=0; trackingSmoke=true; }
            if(trackingSmoke)
            {
                if(runner.SmokeHeld) smokeHeld+=dt;
                if(smokeHeld>=.55f)
                {
                    puff=0; burning=false; trackingSmoke=false;
                }
                else if(runner.SmokeRelease)
                {
                    trackingSmoke=false;
                    if(!busy)
                    {
                        Sound(tap,.17f);
                        puff=burning ? .65f : 1.12f;
                        burning=true;
                    }
                }
                else if(!runner.SmokeHeld) trackingSmoke=false;
            }
            if(busy) puff=0;
            cigarette.SetActive(burning && (puff>0 || latch<1.24f) && !busy);
            ember.SetActive(burning);
        }
        void Update()
        {
            if(!runner) return;
            float dt=Mathf.Min(.06f,Time.deltaTime);
            runner.Tick(dt,clock>=.7f);
            if(runner.Paused) return;
            if(runner.Retry) { ResetRun(!lit); return; }
            clock+=dt;
            if(clock<.7f) return;
            if(!hall.activeSelf) { hall.SetActive(true); Sound(tap); }
            Vector3 p=runner.transform.position;
            if(health<=0 || won)
            {
                end+=dt;
                if(end>.72f) ResetRun(false);
                return;
            }
            if(!lit && runner.Touch && Vector3.Distance(p,kit.transform.position)<2.9f)
            {
                lit=true; burning=true;
                kit.SetActive(false);
                hand.SetActive(true);
                ember.SetActive(true);
                Sound(tap);
            }
            if(!lit) return;
            float old=latch;
            latch+=dt;
            if(old<.88f && latch>=.88f) Sound(boom,.6f);
            door.transform.position=V(0,1.38f+3.3f*Mathf.SmoothStep(0,1,(latch-.88f)*1.8f),4);
            Smoke(dt);
            cooldown-=dt; hurt-=dt; hitTimer-=dt; swing-=dt;
            float gesture=Mathf.Clamp01(swing/.22f);
            float inhale=Mathf.Clamp01(Mathf.Max(1.34f-latch,puff*1.6f));
            hand.transform.localPosition=V(.23f-.12f*gesture-.13f*inhale,
                -.22f+.12f*gesture+.1f*inhale,.36f+gesture*.23f-.12f*inhale);
            if(latch<.9f) return;
            int before=health;
            bool cleared=true;
            foreach(var f in fighters)
            {
                Think(f,p,dt);
                if(f.lastRoom && f.hp>0) cleared=false;
            }
            Separate();
            if(health<before) hitTimer=2.2f;
            if(health<=0) return;
            finishBuffer = runner.Finish ? .12f : finishBuffer-dt;
            if(p.z>4.02f) TickPair(dt); else if(held!=null) Drop();
            if(finishBuffer>0)
            {
                if(!JoinGrab() && closing<=0) Strike(true,true);
            }
            if(cooldown<=0 && (runner.Melee||runner.Fire) && swing<=.24f)
                Strike(false,runner.Melee);
            if(held!=null && held.hp<=0) Drop();
            PosePair(dt);
            cuff.GetComponent<Renderer>().sharedMaterial=inks[health<=1||hitTimer>0?Red:Ink];
            if(cleared)
            {
                if(lift==0) Sound(boom);
                lift=Mathf.Min(1,lift+dt*1.6f);
                gate.transform.position=V(0,1.8f+4*lift,43);
                if(p.z>43.6f) { won=true; Sound(tap); }
            }
        }

        void OnDestroy()
        {
            foreach(var m in inks.Values) Destroy(m);
            if(tap) Destroy(tap);
            if(rip) Destroy(rip);
            if(boom) Destroy(boom);
        }
    }
}
