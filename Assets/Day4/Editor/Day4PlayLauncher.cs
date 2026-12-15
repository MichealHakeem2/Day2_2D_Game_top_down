using UnityEditor;
using UnityEditor.SceneManagement;

public static class Day4PlayLauncher
{
    public static void Run()
    {
        System.Environment.SetEnvironmentVariable("DAY4PLAY", "1");
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }
}
