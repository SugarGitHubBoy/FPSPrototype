using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Cinemachine;
using Prototype.FPS;
using static Body.Pigment;
using Object=UnityEngine.Object;

namespace Body.Editor {
    public sealed class PoolBuilder {
        public const string scenePath="Assets/Scenes/Pool.unity";
        const string folder="Assets/Body/";
        Pool pool;
        Transform parent;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Transform Group(string name,Transform root=null) {
            var t=new GameObject(name).transform;t.SetParent(root,false);return t;
        }
        Transform Box(string name,Vector3 p,Vector3 size,Pigment ink,bool solid=false,bool cast=true) {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=name;var t=g.transform;t.SetParent(parent,false);t.localPosition=p;t.localScale=size;
            if(!solid)Object.DestroyImmediate(g.GetComponent<BoxCollider>());
            var r=g.GetComponent<Renderer>();r.sharedMaterial=pool.Ink(ink);
            if(!cast)r.shadowCastingMode=ShadowCastingMode.Off;
            return t;
        }
        void BeamLine(Vector3 a,Vector3 b,float w,Pigment c) {
            var t=Box("Кромка",(a+b)*.5f,V(w,w,Vector3.Distance(a,b)),c);
            t.forward=(b-a).normalized;
        }
        void Rail(Vector3 a,Vector3 b,int count) {
            for(int j=0;j<=count;j++) {
                Vector3 p=Vector3.Lerp(a,b,(float)j/count);
                BeamLine(p,p+Vector3.up*.92f,.043f,Gold);
            }
            foreach(float y in new[]{.38f,.9f})BeamLine(a+Vector3.up*y,b+Vector3.up*y,.044f,Gold);
        }
        void Materials(){
            string[] colors={"100F21","1726AE","CDC4AD","1D319E","AA6999","A0743C","FFE3B7","343054","65577A","F6E1BD",
                "C6876A","673F48","A75853","EDDBB2","34283F","302A45","FFAC31","D02D37","781F39","FF783E","A98B77","110E23","493941","0C0B19","B16E59"};
            pool.inks=new Material[colors.Length];
            Directory.CreateDirectory(folder+"Pigments");
            var shader=Shader.Find("Body/Tempera");
            if(!shader)throw new Exception("Tempera missing");
            for(int i=0;i<colors.Length;i++){
                var c=(Pigment)i;string file=folder+"Pigments/"+c+".mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(file);
                if(!m){
                    m=new Material(shader);
                    ColorUtility.TryParseHtmlString("#"+colors[i],out var rgb);
                    m.SetColor("_BaseColor",rgb);
                    m.SetFloat("_Actor",i>=10?1:0);
                    m.SetFloat("_Gloss",c==Blood||c==Eye||c==Iris||c==Honey?1:c==Horn||c==Gold?.31f:0);
                    m.SetFloat("_Tile",c==Tile||c==Stripe?1.38f:0);
                    m.SetFloat("_Glow",c==Window?2.45f:c==Fire?2:c==Honey||c==Iris?.72f:c==White?.44f:c==Blue?.28f:0);
                    AssetDatabase.CreateAsset(m,file);
                }
                pool.inks[i]=m;
            }
        }
        [MenuItem("Tools/Body/Обновить каталог")]
        public static void Import(){
            Directory.CreateDirectory(folder+"Cues");
            var raw=JsonUtility.FromJson<Catalog>(File.ReadAllText(folder+"Finishers.json"));
            if(raw.entries.Select(e=>e.id).Distinct().Count()!=64 || raw.entries.Count(e=>e.firstPass)!=8)throw new Exception("Catalog mismatch");
            foreach(var e in raw.entries){
                string file=folder+"Cues/"+e.id+".asset";
                var cue=AssetDatabase.LoadAssetAtPath<Cue>(file);
                if(!cue){cue=ScriptableObject.CreateInstance<Cue>();AssetDatabase.CreateAsset(cue,file);}
                cue.source=e;EditorUtility.SetDirty(cue);
            }
            AssetDatabase.SaveAssets();
        }
        void Entrance(){
            parent=Group("01   /   Комната");
            Box("Плита",V(0,-.2f,0),V(6,.4f,8),Tile,true);
            Box("Перекрытие",V(0,3.8f,0),V(6,.3f,8),Ink,true,false);
            Box("Спина",V(0,1.9f,-4),V(6,4,.28f),Blue,true,false);
            for(int s=-1;s<=1;s+=2){
                Box("Стена",V(3*s,1.85f,0),V(.23f,4,8),s<0?Blue:Tile,true,false);
                Box("Порог",V(2*s,1.85f,4),V(2,4,.25f),Tile,true,false);
                Box("Косяк",V(1.02f*s,1.42f,3.82f),V(.13f,2.84f,.14f),Gold);
                Box("Просвет",V(.96f*s,1.38f,3.78f),V(.026f,2.7f,.06f),Window,false,false);
            }
            Box("Бетон",V(0,3.3f,4),V(2,1.13f,.3f),Tile,true,false);
            pool.door=Box("Створка",V(0,1.37f,4),V(1.92f,2.74f,.17f),Blue,true);
            parent=pool.door;
            Box("Шов",V(0,0,-.51f),V(.009f,1,.04f),Ink);
            Box("Грань",V(0,-.48f,-.52f),V(1,.018f,.08f),Window);
            parent=Group("Пачка и нож");parent.position=V(0,.01f,2.2f);pool.kit=parent.gameObject;
            Box("Пачка",V(.13f,.046f,0),V(.17f,.09f,.255f),Blood);
            Box("Бумага",V(.13f,.092f,.052f),V(.17f,.008f,.107f),White);
            Box("Фольга",V(.13f,.098f,.025f),V(.171f,.004f,.02f),Gold);
            Box("Рукоять",V(-.19f,.032f,-.075f),V(.067f,.058f,.185f),Ink);
            Box("Сталь",V(-.19f,.021f,.139f),V(.059f,.027f,.265f),Ash);
            Box("Блик",V(-.218f,.035f,.138f),V(.009f,.004f,.26f),White);
            parent.localEulerAngles=V(0,21,0);
            parent=Group("02   /   Разгон");
            Box("Бетон",V(.62f,-.2f,8),V(4.5f,.4f,8),Tile,true);
            Box("Крыша",V(.6f,4.35f,8),V(4.5f,.3f,8),Blue,true,false);
            Box("Слева",V(-1.6f,2,8),V(.25f,4.5f,8),Blue,true,false);
            Box("Справа",V(2.82f,2,8),V(.25f,4.5f,8.2f),Stripe,true,false);
            for(int j=0;j<4;j++)Box("Шов",V(-1.43f,2.3f,5+2*j),V(.046f,3,.055f),j==3?Fire:Window);
        }
        void Architecture(){
            parent=Group("03   /   Бассейн   •   36 × 22");
            Box("Дно",V(10.36f,-3.22f,30),V(22,.44f,36),Tile,true);
            for(int j=0;j<6;j++){
                float x=3.85f+2.17f*j;
                Box("Дорожка",V(x,-2.992f,30),V(.22f,.01f,34),Stripe,false,false);
                for(int s=-1;s<=1;s+=2){
                    Box("Финиш",V(x,-2.988f,30+16*s),V(1.18f,.012f,.21f),Stripe,false,false);
                    Box("Ось",V(x,-1.7f,30+17.83f*s),V(.19f,2.5f,.032f),Stripe);
                    Box("Торец",V(x,-1.25f,30+17.82f*s),V(.92f,.24f,.043f),Stripe);
                }
            }
            Box("Левый борт",V(1.08f,-1.5f,30),V(3.44f,3,36),Tile,true);
            Box("Стык",V(2.72f,.018f,30),V(.15f,.036f,36),Gold);
            Box("Полоса",V(.14f,.011f,18),V(.15f,.02f,12),White);
            Box("Откос",V(-1.095f,2.14f,12.02f),V(.905f,4.35f,.2f),Stripe,true,false);
            Box("Заглушка",V(-1.13f,2.32f,24.01f),V(.37f,5.94f,.18f),Blue,true,false);
            Box("Торец борта",V(-1.21f,2.31f,47.99f),V(1.33f,6,.35f),Blue,true,false);
            Box("Стена 12 м",V(-.84f,2.68f,18),V(.4f,5.6f,12),Stripe,true,false);
            Box("Линия",V(-.628f,1.16f,18),V(.015f,.22f,11.98f),White);
            Box("Стена после прыжка",V(-1.48f,2.6f,36),V(.38f,5.5f,24),Blue,true,false);
            Box("Расширение",V(-.98f,-1.5f,36),V(.68f,3,24),Tile,true);
            Box("Проём 1,12",V(.75f,3.15f,30.6f),V(4.1f,4.06f,.65f),Beam,true);
            Box("Нижняя грань",V(.75f,1.18f,30.25f),V(4.1f,.107f,.06f),Fire);
            Box("Труба",V(.75f,2.72f,30.23f),V(4,.25f,.12f),Gold);
            Box("Входная стена",V(12.12f,6,11.96f),V(18.86f,18.1f,.28f),Blue,true,false);
            Box("Входная стена",V(.57f,10,11.96f),V(4.65f,11.4f,.3f),Blue,true,false);
            Box("Бетон под входом",V(10.36f,-1.51f,11.95f),V(22,3,.35f),Tile,true);
            Box("Правый борт",V(19.86f,-1.5f,30),V(3,3,36),Tile,true);
            Box("Обратный путь",V(10.36f,-1.5f,46.6f),V(22,3,2.8f),Tile,true);
            Ramp(16.85f,33.2f,41.2f,3.05f);
            Box("Поворот",V(16.86f,-1.51f,43.2f),V(3.07f,3.02f,4.04f),Tile,true);
            Ramp(5,37,45.2f,3.6f);
            Ramp(16.85f,24,16,3.05f);
            Box("Поворот",V(16.86f,-1.51f,14),V(3.07f,3.02f,4),Tile,true);
            Box("Простенок",V(6.41f,5.9f,48.15f),V(16.1f,18,.3f),Blue,true,false);
            Box("Простенок",V(19.55f,5.9f,48.15f),V(4.04f,18,.3f),Blue,true,false);
            Box("Арка",V(16,9,48.15f),V(3.2f,11.4f,.3f),Blue,true,false);
            Box("Выход",V(16,-.18f,50),V(4,.36f,5),Tile,true);
            for(int i=-1;i<=1;i+=2)Box("Рама выхода",V(16+i*1.76f,1.71f,49.5f),V(.33f,3.54f,3.3f),Tile,true,false);
            Box("Рама выхода",V(16,3.43f,49.5f),V(4,.3f,3.3f),Tile,true,false);
            Box("Дневной свет",V(16,2,51),V(6,6,.45f),Window,true);
            pool.gate=Box("Заслон",V(16,1.65f,48),V(3.1f,3.35f,.2f),White,true);
            for(int s=-1;s<=1;s+=2)Box("Свет",V(16+1.57f*s,1.75f,47.87f),V(.13f,3.5f,.12f),Window);
        }
        void Ramp(float x,float a,float b,float w){
            float angle=-Mathf.Atan(3/(b-a))*Mathf.Rad2Deg;
            var q=Quaternion.Euler(angle,0,0);
            var p=V(x,-1.5f,(a+b)*.5f);
            var t=Box("Уклон",p-q*Vector3.up*.22f,V(w,.44f,Mathf.Sqrt(9+(b-a)*(b-a))),Tile,true);
            t.rotation=q;
            BeamLine(V(x-w*.46f,-2.98f,a),V(x-w*.46f,.02f,b),.082f,Gold);
        }
        void Gallery(){
            parent=Group("04   /   Трибуны и свет");
            Box("Крыша",V(10,15,30),V(24,.32f,36.4f),Blue,true,false);
            Box("Трибуны",V(21.54f,6,30),V(.36f,18,36),Blue,true,false);
            Box("Окна",V(-1.39f,10,30),V(.28f,10,36.5f),Blue,true,false);
            Box("Галерея",V(-.73f,5.3f,30),V(1.52f,.37f,36),Tile,true,false);
            Rail(V(.015f,5.45f,12),V(.015f,5.45f,48),26);
            for(int i=0;i<12;i++){
                float z=13.5f+i*3;
                Box("Свет",V(-1.2f,9.43f,z),V(.08f,6.34f,2.79f),Window,false,false);
                Box("Рама",V(-1.08f,9.43f,z),V(.14f,6.4f,.075f),Beam);
                Box("Пилон",V(-1.04f,10,z+1.46f),V(.58f,10,.21f),Beam);
                if(i%2==0){
                    Box("Ферма",V(10.1f,14.4f,z),V(22,.85f,.48f),Beam,false,false);
                    Box("Розовый бетон",V(21.29f,7.8f,z+1.5f),V(.12f,2,5.28f),i%3==0?Rose:Stripe,false,false);
                    Box("Стойка",V(21.1f,7.5f,z-1.42f),V(.64f,15,.36f),Beam,false,false);
                }
            }
            for(int i=0;i<3;i++)Box("Переплёт",V(-1.08f,7.8f+1.55f*i,30),V(.17f,.1f,36),Beam);
            for(int i=0;i<10;i++){
                float y=1+i*.48f,x=18.94f+i*.244f;
                Box("Ступень",V(x,y,30),V(.52f,.56f,36),i%3==0?Blue:Stripe,true,false);
                Box("Край",V(x-.24f,y+.26f,30),V(.08f,.045f,36),Ash,false,false);
                for(int k=0;k<4;k++)Box("Проход",V(x-.03f,y+.02f,13.4f+10*k),V(.54f,.56f,1.35f),Tile);
            }
            Rail(V(18.38f,.08f,17),V(18.38f,.08f,40),16);
            Tower(V(11,-3,32),1);Tower(V(7.7f,14.95f,23),-1);
        }
        void Tower(Vector3 p,int s) {
            parent=Group(s==1?"05   /   Вышка":"06   /   Отражение");
            parent.position=p;parent.rotation=Quaternion.Euler(0,0,s==1?0:180);
            Box("Опора",V(0,5.5f,0),V(1.33f,11,1.82f),Tile,true);
            Box("Врез",V(-.684f,5.5f,0),V(.062f,11,.33f),Stripe);
            for(int i=0;i<3;i++){
                int sign=i==1?1:-1;float y=4.9f+3*i;
                Box("Балкон",V(1.18f*sign,y,0),V(4.34f,.3f,2.22f),Tile,true);
                Box("Доска",V(3.42f*sign,y+.19f,0),V(2.01f,.098f,.78f),White,true);
                for(int j=-1;j<=1;j+=2)Rail(V(-.92f*sign,y+.17f,1.06f*j),V(3.24f*sign,y+.17f,1.06f*j),5);
                BeamLine(V(.46f*sign,y-1.43f,0),V(2.34f*sign,y,0),.32f,Tile);
            }
            for(int i=0;i<31;i++)Box("Скоба",V(0,.16f+i*.35f,-1.04f),V(.59f,.052f,.22f),Gold);
        }
        void SetStage(){
            var key=Group("Солнце").gameObject.AddComponent<Light>();key.type=LightType.Directional;
            key.transform.forward=V(.74f,-.87f,.52f).normalized; key.intensity=1.28f;
            key.color=new Color(1,.928f,.85f);key.shadows=LightShadows.Hard;key.shadowBias=.014f; key.shadowNormalBias=.23f;
            RenderSettings.sun=key;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.18f,.18f,.52f);
            var main=Group("Камера").gameObject;main.tag="MainCamera";
            pool.lens=main.AddComponent<Camera>();pool.lens.backgroundColor=new Color(.055f,.076f,.42f);
            pool.lens.clearFlags=CameraClearFlags.SolidColor;
            main.AddComponent<AudioListener>();main.AddComponent<CinemachineBrain>();
            var eye=Group("Взгляд").gameObject.AddComponent<CinemachineCamera>();
            eye.Lens.FieldOfView=75;eye.Lens.NearClipPlane=.034f;eye.Lens.FarClipPlane=90;
            eye.transform.position=main.transform.position=V(0,1.61f,0);
            var actor=Group("Тело").gameObject;actor.layer=2;
            pool.motor=actor.AddComponent<PlayerMotor>();pool.motor.eye=eye;
            parent=Group("07   /   Позиции");
            Vector3[] spawns={V(.2f,0,9),V(3.9f,-3,19),V(1.7f,0,31.9f),V(10,-3,37),V(5.3f,-3,34.8f),V(15.7f,0,43.2f)};
            pool.places=spawns.Select((p,i)=>{
                var t=Group(new[]{"Быстрый","Нижний","Верхний","Тяжёлый","Быстрый","Верхний"}[i],parent);
                t.position=p; return t;
            }).ToArray();
        }
        public static void Create()=>new PoolBuilder().CreateScene();
        void CreateScene(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Use bootstrap.sh");
            Prototype.FPS.Editor.CombatLab.Create();
            Import();
            var stamp=AssetDatabase.LoadAssetAtPath<Cue>(folder+"Cues/H01.asset");
            var id=stamp.GetEntityId();var status=stamp.production;var sound=stamp.sound;
            Import();
            if(stamp.GetEntityId()!=id || stamp.production!=status || stamp.sound!=sound)throw new Exception("Reimport lost data");
            Debug.Log("64 cues imported twice. References retained.");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            pool=Group("Чьё это тело").gameObject.AddComponent<Pool>();
            pool.cues=AssetDatabase.FindAssets("t:Cue",new[]{folder+"Cues"}).Select(g=>AssetDatabase.LoadAssetAtPath<Cue>(AssetDatabase.GUIDToAssetPath(g))).Where(c=>c.Playable).ToArray();
            if(pool.cues.Length!=16)throw new Exception("Missing cue");
            Materials();Entrance();Architecture();Gallery();SetStage();
            Directory.CreateDirectory(folder+"Prefabs");
            PrefabUtility.SaveAsPrefabAssetAndConnect(pool.kit,folder+"Prefabs/Kit.prefab",InteractionMode.AutomatedAction);
            foreach(string item in new[]{"05   /   Вышка","06   /   Отражение"}){
                var root=scene.GetRootGameObjects().First(g=>g.name==item);
                PrefabUtility.SaveAsPrefabAssetAndConnect(root,folder+"Prefabs/Tower"+item.Substring(0,2)+".prefab",InteractionMode.AutomatedAction);
            }
            if(!EditorSceneManager.SaveScene(scene,scenePath))throw new IOException(scenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true),new EditorBuildSettingsScene("Assets/CombatLab.unity",true)};
            PlayerSettings.productName="Whose Body";PlayerSettings.companyName="Pool";
            PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=810;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
            PlayerSettings.SplashScreen.show=false;
            AssetDatabase.SaveAssets();
        }
        public static void Build(){
            GraphicsSettings.defaultRenderPipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            AssetDatabase.SaveAssets();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{scenePath,"Assets/CombatLab.unity"},target=BuildTarget.StandaloneLinux64,
                locationPathName="Build/Linux/Body.x86_64",options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Player build failed");
        }
    }
}
