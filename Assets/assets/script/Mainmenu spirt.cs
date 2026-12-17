using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    public SettingsPanelController settingsPanel;

    public void NewGame()
    {
        SceneManager.LoadScene("SampleScene");
    }

    public void Settings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.Open();
        }
    }

    public void ExitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
