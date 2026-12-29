using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor.SceneManagement;
using UnityEngine;
using Prototype.FPS;
using UnityEngine.Rendering;

namespace Body.Editor {
    [InitializeOnLoad] public static class Review {
        const string Active="Body.Review";
        static Review(){ if(SessionState.GetBool(Active,false)) Watch(); }
        public static void Lab()=>ReviewScene(CombatPath);
        public static void Pool()=>ReviewScene("Assets/Scenes/Pool.unity");
        const string CombatPath="Assets/CombatLab.unity";
        static void ReviewScene(string scene){
            EditorSceneManager.OpenScene(scene);
            SessionState.SetBool(Active,true);Watch(); EditorApplication.EnterPlaymode();
        }
        static void Watch(){ EditorApplication.update-=Check; EditorApplication.update+=Check; }
        static bool InputCheck(Body.Pool pool){
            // In-process test devices only. No desktop key or pointer injection.
            var settings=InputSystem.settings;
            var oldFocus=settings.editorInputBehaviorInPlayMode;
            var background=settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            try {
                var c=pool.controls;
                c.Clear();
                Debug.Log($"Input test keyboard={keyboard.enabled}, mouse={mouse.enabled}, paused={c.pause}, devices={InputSystem.devices.Count} step={InputState.currentUpdateType}");

                InputState.Change(keyboard,new KeyboardState(Key.W,Key.LeftShift,Key.G,Key.R,Key.F,Key.E,Key.LeftCtrl,Key.LeftAlt,Key.Space,Key.Q));
                InputState.Change(mouse,new MouseState().WithButton(MouseButton.Left).WithButton(MouseButton.Right));

                bool ok=true;
                foreach(var k in new[]{KeyId.Forward,KeyId.Run,KeyId.Hold,KeyId.Bite,KeyId.Finish,KeyId.Use,
                    KeyId.Slide,KeyId.Dash,KeyId.Jump,KeyId.Turn,KeyId.Shot,KeyId.Hit}){
                    if(!c.Down(k)){Debug.Log("Missing input "+k);ok=false;}
                }
                InputState.Change(keyboard,new KeyboardState());
                InputState.Change(mouse,new MouseState());

                ok=ok&&!c.Is(KeyId.Hold)&&!c.Is(KeyId.Dash)&&!c.Is(KeyId.Hit);
                Debug.Log($"INPUT default bindings, mouse, press and release pass={ok}");
                return ok;
            } finally { InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);
                settings.editorInputBehaviorInPlayMode=oldFocus;settings.backgroundBehavior=background;
            }
        }
        static void Check(){
            if(!EditorApplication.isPlaying || Time.time<1.2f)return;
            var pawn=Object.FindAnyObjectByType<PlayerMotor>();
            int invalid=0;
            foreach(var r in Object.FindObjectsByType<Renderer>())
                if(!r.sharedMaterial || r.sharedMaterial.name=="Default-Material" || !r.sharedMaterial.shader.isSupported)invalid++;
            var pipeline=GraphicsSettings.currentRenderPipeline;
            var ok=pipeline && pawn && Camera.allCamerasCount==1 && invalid==0;
            Debug.Log($"PLAY CHECK scene={EditorSceneManager.GetActiveScene().name} pawn={pawn} cameras={Camera.allCamerasCount} pipeline={pipeline} badMaterials={invalid}");
            if(ok)ok=Routes.Run(pawn,EditorSceneManager.GetActiveScene().name=="Pool");
            var pool=Object.FindAnyObjectByType<Body.Pool>();
            if(pool && ok)ok=pool.VerifyStages();
            SessionState.SetBool(Active,false);EditorApplication.update-=Check;
            if(pool && ok)pool.StartCoroutine(CheckPlayerInput(pool));
            else EditorApplication.Exit(ok?0:1);
        }
        static System.Collections.IEnumerator CheckPlayerInput(Body.Pool pool){
            // InputActions deliberately ignore the Editor update. Run during
            // the next player loop so the gameplay state buffer is active.
            yield return null;
            bool ok=false;
            try { ok=InputCheck(pool); }
            finally { EditorApplication.Exit(ok?0:1); }
        }
    }
}
