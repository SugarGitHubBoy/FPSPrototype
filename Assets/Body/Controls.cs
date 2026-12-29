using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Prototype.FPS;

namespace Body {
    public enum KeyId { Forward, Back, Left, Right, Run, Jump, Slide, Dash, Turn, Shot, Hit, Hold, Bite, Finish, Use, Smoke, Reset, Arena, Duel }
    public struct Edge {
        public KeyId key;
        public bool down;
        public double time;
        public Edge(KeyId k,bool d,double t){key=k;down=d;time=t;}
    }
    [System.Serializable] public class Options {
        public float sensitivity=.105f,bank=1,field=1,shake=1,impact=1,flashes=1,body=.85f,world=.9f,pair=.8f;
        public bool toggle,automatic,extended,mono;
    }
    public sealed class Controls : System.IDisposable {
        public Options o;
        const string Pref="Pool.settings.1";
        public List<Edge> edges=new List<Edge>(24);
        public bool[] held=new bool[19];
        readonly string[] defaults={"w","s","a","d","leftShift","space","leftCtrl","leftAlt","q","/leftButton","/rightButton","g","r","f","e","x","f5","f6","f7"};
        readonly string[] labels={"Вперёд","Назад","Влево","Вправо","Бег","Прыжок","Подкат","Уход","За спину","Стрельба","Удар","Хват","Голод","Добивание","Поднять","Затяжка","За дверью","Волны","Поединок / дальше"};
        readonly InputAction[] keys=new InputAction[19];
        string[] bindings=new string[19];
        int listen=-1;
        public bool Binding=>listen>=0;
        public bool pause,review;
        bool settings,combos;
        int ignoreMouse;
        public Vector2 look;
        public Controls() {
            o=new Options();
            JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Pref,"{}"),o);
            o.sensitivity=Mathf.Clamp(o.sensitivity,.02f,.32f);
            for(int i=0;i<keys.Length;i++) Bind(i,PlayerPrefs.GetString(Pref+i,defaults[i]));
        }
        void Bind(int i,string value){
            keys[i]?.Dispose();
            bindings[i]=value;
            var a=keys[i]=new InputAction(type:InputActionType.Button,binding:value.StartsWith("/")?"<Mouse>"+value:"<Keyboard>/"+value);
            if(i==11)a.AddBinding("<Mouse>/backButton");
            if(i==12)a.AddBinding("<Mouse>/forwardButton");
            a.performed+=ctx=>Record(i,true,ctx.time);
            a.canceled+=ctx=>Record(i,false,ctx.time);
            a.Enable();
        }
        void Record(int i,bool pressed,double t) {
            if(pause||review)return;
            held[i]=pressed; edges.Add(new Edge((KeyId)i,pressed,t));
        }
        public void Clear() { edges.Clear(); System.Array.Clear(held,0,held.Length); look=Vector2.zero; }
        public void RestoreHeld(){
            if(review||pause)return;
            for(int i=0;i<keys.Length;i++)held[i]=keys[i].IsPressed();
        }
        public void Dispose(){ pause=true; foreach(var a in keys)a.Dispose(); }
        public void Pause(PlayerMotor m,bool value) {
            pause=value; m.Pause(value); AudioListener.pause=value; Time.timeScale=value?0:1;
            listen=-1;settings=combos=false; Clear();
            if(value)return;
            ignoreMouse=2;RestoreHeld();
            PlayerPrefs.SetString(Pref,JsonUtility.ToJson(o));PlayerPrefs.Save();
        }
        public bool Down(KeyId k){foreach(var e in edges)if(e.key==k && e.down)return true;return false;}
        public bool Is(KeyId k)=>held[(int)k];
        public void Poll(PlayerMotor m) {
            if(review)return;
            var k=Keyboard.current; var mouse=Mouse.current;
            if(k==null)return;
            if(k.escapeKey.wasPressedThisFrame) {
                if(listen>=0){listen=-1;return;}
                Pause(m,!pause);return;
            }
            if(pause && mouse!=null && listen>=0 && Time.frameCount>listened){
                string key=null;
                foreach(var b in k.allKeys)if(b.wasPressedThisFrame){key=b.name;break;}
                if(mouse.leftButton.wasPressedThisFrame)key="/leftButton";
                if(mouse.rightButton.wasPressedThisFrame)key="/rightButton";
                if(mouse.middleButton.wasPressedThisFrame)key="/middleButton";
                if(key!=null){
                    int j=System.Array.IndexOf(bindings,key);
                    if(j>=0){ Bind(j,bindings[listen]); PlayerPrefs.SetString(Pref+j,bindings[j]); }
                    Bind(listen,key); PlayerPrefs.SetString(Pref+listen,key); listen=-1;
                }
            }
            if(!pause){
                if(Application.isFocused && (Cursor.lockState!=CursorLockMode.Locked || m.Paused)){
                    m.Pause(false);ignoreMouse=1;
                }
                look=mouse==null||ignoreMouse>0?Vector2.zero:mouse.delta.ReadValue()*o.sensitivity;
                if(ignoreMouse>0)ignoreMouse--;
                if(k.tKey.wasPressedThisFrame)o.toggle=!o.toggle;
            }
        }
        public void Move(PlayerMotor m,float dt) {
            float Axis(KeyId k)=>Is(k)?1:0;
            var v=new Vector2(Axis(KeyId.Right)-Axis(KeyId.Left),Axis(KeyId.Forward)-Axis(KeyId.Back));
            m.inertia=o.shake;m.fieldStrength=o.field;m.bankStrength=o.bank;m.impactStrength=o.impact;
            m.Drive(dt,Vector2.ClampMagnitude(v,1),look,Is(KeyId.Turn),Is(KeyId.Run)||o.automatic,Is(KeyId.Slide),
                Down(KeyId.Slide),Down(KeyId.Jump),Down(KeyId.Dash));
        }

        Font font;
        int listened;
        static readonly Color paper=new Color32(234,219,192,255), orange=new Color32(255,132,72,255),
            ink=new Color32(16,15,33,255), blue=new Color32(29,43,161,255);
        void Paint(Rect r,Color col){GUI.color=col;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
        void Text(Rect r,string value,int size,Color c,bool bold=false) {
            GUI.Label(r,value,new GUIStyle {font=font,fontSize=size,alignment=TextAnchor.MiddleLeft,
                fontStyle=bold?FontStyle.Bold:FontStyle.Normal,normal={textColor=c}});
        }
        bool Button(float x,float y,float width,string title,string hint="",bool sel=false){
            Rect r=new Rect(x,y,width,31);bool hover=r.Contains(Event.current.mousePosition);
            if(hover||sel)Paint(r,blue);
            Text(new Rect(x+6,y,width-6,31),title,17,hover?Color.white:paper);
            Text(new Rect(x+width-117,y,120,31),hint,16,sel?Color.white:orange,true);
            return GUI.Button(r,"",GUIStyle.none);
        }
        void Scale(float y,string label,ref float value,float max=1,float min=0) {
            Text(new Rect(104,y,200,30),label,17,paper);
            var r=new Rect(304,y,191,30);
            var mouse=Event.current.mousePosition;
            if(r.Contains(mouse)&&InputMouse()) value=Mathf.Lerp(min,max,(mouse.x-r.x)/r.width);
            Paint(new Rect(304,y+14,191,3),blue);
            Paint(new Rect(304,y+13,191*(value-min)/(max-min),5),orange);
        }
        bool InputMouse()=>Mouse.current!=null&&Mouse.current.leftButton.isPressed;
        string Name(int i) => bindings[i] switch {
            "/leftButton"=>"ЛКМ", "/rightButton"=>"ПКМ", "/middleButton"=>"СКМ", "leftShift"=>"Shift",
            "leftAlt"=>"Alt","leftCtrl"=>"Ctrl","space"=>"Пробел", _=>bindings[i].ToUpperInvariant()
        };
        void Row(int index,string act,string line) {
            float y=171+index*68;
            Text(new Rect(100,y,480,26),act,19,orange,true);
            Text(new Rect(100,y+26,490,30),line,17,paper);
        }
        public bool Menu(PlayerMotor m,string mode) {
            if(!pause)return false;
            if(!font)font=Font.CreateDynamicFontFromOSFont(new[]{"Noto Sans","Open Sans","DejaVu Sans","Arial"},19);
            float s=Mathf.Min(Screen.width/1160f,Screen.height/760f);
            var old=GUI.matrix; GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1160*s)*.5f,(Screen.height-760*s)*.5f,0),Quaternion.identity,Vector3.one*s);
            Paint(new Rect(-4000,-4000,8000,8000),new Color(.025f,.02f,.08f,.86f));
            Paint(new Rect(40,40,1080,680),ink);Paint(new Rect(40,40,14,680),blue);
            Text(new Rect(100,58,530,74),settings?"НАСТРОЙКИ":combos?"ПРИЁМЫ":"ЧЬЁ ЭТО ТЕЛО?",43,paper,true);
            if(!settings)Text(new Rect(100,122,535,32),mode,16,paper);
            if(!settings && combos){
                string finish=Name(13), grip=Name(11), bite=Name(12);
                Row(0,Name(7)+"   →   "+finish+"      Обратный ход","Уйди в момент удара. У тебя полсекунды на ответ.");
                Row(1,Name(6)+"   +   "+Name(10)+"      Подсечка","С разбега ударь в подкате. Враг встанет на колено.");
                Row(2,finish+"   /   "+bite+"      Продолжить подсечку","Добей коленом или отдай цель семи пластинам.");
                Row(3,Name(5)+"   +   "+finish+"      На весу","Прыгни на пошатнувшегося и обрушь его на пол.");
                Row(4,grip+"   →   "+finish+"      Хват","Дожми на месте или рвани вперёд за головой.");
                Row(5,bite+"   →   "+Name(1)+"   +   "+finish+"      Не тяни","Открой цель укусом, отступи и сорви маску.");
                Text(new Rect(100,587,530,40),"Перехвати врага рядом со вторым, чтобы сбить обоих.",17,paper);
            }else if(!settings){
                Row(0,Name(9)+"  /  "+Name(10)+"     Атаковать","Встреть рывок кулаком, чтобы отбросить врага.");
                Row(1,Name(13)+"     Добить","Лови момент, когда враг согнулся и опустил голову.");
                Row(2,Name(11)+"     Схватить","Держи цель левой рукой. Правой можно бить.");
                Row(3,Name(12)+"     Дать Голоду укусить","Первый укус оглушает. Второй забирает врага.");
                Row(4,Name(11)+"  +  "+Name(10)+"  →  "+Name(12)+"     Уступить","Пока обе твари заняты, жми "+Name(13)+", чтобы перехватить.");
                Row(5,"ВЫХОД","Убери троих в глубине зала и пройди на свет.");
                Text(new Rect(100,587,505,40),Name(16)+"  Маршрут      "+Name(17)+"  Волны      "+Name(18)+"  Поединок",17,paper);
            }
            if(!settings && Button(472,82,134,combos?"К основам":"Приёмы"))combos=!combos;
            Text(new Rect(652,80,440,40),"УПРАВЛЕНИЕ",20,orange,true);
            if(settings){
            Scale(152,"Чувствительность",ref o.sensitivity,.32f,.02f);
            Scale(188,"Крен",ref o.bank);Scale(224,"Поле зрения в беге",ref o.field);
            Scale(260,"Инерция",ref o.shake);Scale(296,"Отдача",ref o.impact);
            Scale(332,"Вспышки",ref o.flashes);Scale(368,"Тело",ref o.body);
            Scale(404,"Окружение",ref o.world);Scale(440,"Сущность",ref o.pair);
            if(Button(98,486,398,"Автобег",o.automatic?"Да":"Нет"))o.automatic=!o.automatic;
            if(Button(98,519,398,"Хват одним нажатием",o.toggle?"Да":"Нет"))o.toggle=!o.toggle;
            if(Button(98,552,398,"Время на перехват",o.extended?"650 мс":"400 мс"))o.extended=!o.extended;
            if(Button(98,585,398,"Звук",o.mono?"Моно":"Стерео"))o.mono=!o.mono;
            }
            for(int i=0;i<keys.Length;i++)
                if(Button(646,127+30*i,412,labels[i],listen==i?"…":Name(i),listen==i)){listen=i;listened=Time.frameCount;}
            bool restart=Button(252,650,100,"В бой");
            if(Button(351,650,146,settings?"Как играть":"Настройки")){settings=!settings;listen=-1;}
            if(Button(98,650,144,"Продолжить")||restart)Pause(m,false);
            if(Button(510,650,87,"Выйти")){Pause(m,false);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
            GUI.matrix=old;return restart;
        }
    }
}
