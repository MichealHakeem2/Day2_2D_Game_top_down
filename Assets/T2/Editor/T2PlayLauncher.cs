using UnityEditor;
using UnityEditor.SceneManagement;

public static class T2PlayLauncher
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }
}
