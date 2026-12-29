using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Prototype.FPS.Editor
{
    public static class CombatLab
    {
        public const string Path = "Assets/CombatLab.unity";

        [MenuItem("Tools/FPS/Create Combat Lab")]
        public static void Create()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play Mode first.");
            var ink = Shader.Find("Prototype/DryBrush");
            if (!ink || ShaderUtil.ShaderHasError(ink))
                throw new System.InvalidOperationException("Import and verify DryBrush.shader first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Path) != null)
            {
                Debug.Log("Combat lab exists at " + Path);
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                var root = new GameObject("Combat lab");
                SceneManager.MoveGameObjectToScene(root, scene);
                root.AddComponent<Arena>().brushShader = ink;
                if (!EditorSceneManager.SaveScene(scene, Path))
                    throw new System.IO.IOException("Could not save " + Path);
                Debug.Log("Open " + Path + " by itself and press Play.");
            }
            finally { if(!Application.isBatchMode) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
