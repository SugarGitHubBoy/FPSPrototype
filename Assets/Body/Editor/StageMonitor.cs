using UnityEditor;
using UnityEngine;
using System.Linq;
namespace Body.Editor {
    public sealed class StageMonitor : EditorWindow {
        Cue[] catalog;
        int choice;
        Vector2 scroll;
        [MenuItem("Tools/Body/Постановки")]
        static void ShowCues()=>GetWindow<StageMonitor>("Постановки");
        void OnEnable(){
            catalog=AssetDatabase.FindAssets("t:Cue",new[]{"Assets/Body/Cues"})
                .Select(g=>AssetDatabase.LoadAssetAtPath<Cue>(AssetDatabase.GUIDToAssetPath(g)))
                .OrderByDescending(c=>c.Playable).ThenBy(c=>c.source.id).ToArray();
        }
        void OnInspectorUpdate(){if(EditorApplication.isPlaying)Repaint();}
        void OnGUI(){
            if(catalog==null||catalog.Length==0){if(GUILayout.Button("Импорт")){PoolBuilder.Import();OnEnable();}return;}
            scroll=EditorGUILayout.BeginScrollView(scroll);
            choice=EditorGUILayout.Popup(choice,catalog.Select(c=>c.source.id+"    "+c.source.title).ToArray());
            Cue q=catalog[choice];var e=q.source;
            EditorGUILayout.LabelField(e.trigger+"    /    "+e.input,EditorStyles.boldLabel);
            EditorGUILayout.LabelField(e.action,EditorStyles.wordWrappedLabel);
            EditorGUILayout.ObjectField("Постановка",q,typeof(Cue),false);
            EditorGUILayout.ObjectField("Звук",q.sound,typeof(AudioClip),false);
            EditorGUILayout.ObjectField("Клип",q.clip,typeof(AnimationClip),false);
            if(GUILayout.Button("Открыть настройки"))Selection.activeObject=q;
            if(q.Playable){
                EditorGUILayout.LabelField($"Контакт {q.Timing.x}     Разрыв {q.Timing.y}     Выход {q.Timing.z} мс");
                var game=Application.isPlaying?Object.FindAnyObjectByType<Pool>():null;
                if(game==null||game.fight==null)EditorGUILayout.HelpBox("Войдите в Play Mode сцены Pool.",MessageType.Info);
                else {
                    var c=game.fight;
                    string msg=c.Locked?"Цель уже занята":!game.picked?"Нужна первая затяжка":
                        game.Nearby>2.42f?"Вне досягаемости":c.Pick(2.42f,true)==null?"Нет видимой открытой цели":e.trigger;
                    EditorGUILayout.LabelField("Сейчас",c.pose+"   "+c.route);
                    EditorGUILayout.LabelField("Условие",msg);
                    EditorGUILayout.LabelField("Замена",c.fallback);
                    EditorGUILayout.LabelField($"Попытка {c.attempt}   цель {c.focus?.id}   ввод {c.input}   контакт {c.serial}");
                    EditorGUILayout.LabelField($"Память    {c.oldest}    {c.prior}    {c.last}");
                    if(GUILayout.Button("Сбросить попытку и воспроизвести"))game.StagePreview(e.id);
                }
            }else EditorGUILayout.HelpBox("Каталог. Движение ещё не поставлено.",MessageType.Info);
            EditorGUILayout.EndScrollView();
        }
    }
}
