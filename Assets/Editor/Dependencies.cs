using UnityEditor;
using UnityEditor.PackageManager;
public static class Dependencies {
 public static void Install() {
    var op=Client.AddAndRemove(new[]{"com.unity.cinemachine@6.7.0","com.unity.test-framework@1.9.0"},new string[0]);
    EditorApplication.update+=Check;
    void Check(){
        if(!op.IsCompleted) return;
        if(op.Error!=null) UnityEngine.Debug.LogError(op.Error.message);
        EditorApplication.Exit(op.Error==null?0:1);
    }
 }
}
