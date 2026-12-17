using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsPanelController : MonoBehaviour
{
    [Header("Panel")]
    public GameObject settingsPanel;
    public Button displayTabButton;
    public Button audioTabButton;
    public Button controlsTabButton;
    public Button backButton;

    [Header("Pages")]
    public GameObject displayPage;
    public GameObject audioPage;
    public GameObject controlsPage;

    [Header("Display")]
    public TMP_Dropdown resolutionDropdown;
    public Toggle windowModeToggle;

    [Header("Audio")]
    public Slider musicSlider;
    public Slider sfxSlider;
    public Toggle voiceOverToggle;
    public TMP_Text musicValueText;
    public TMP_Text sfxValueText;

    [Header("Controls")]
    public ScrollRect controlsScroll;

    private readonly Vector2Int[] resolutions =
    {
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720),
        new Vector2Int(1024, 768),
        new Vector2Int(800, 600),
        new Vector2Int(640, 480),
    };

    private void Awake()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        if (displayTabButton != null) displayTabButton.onClick.AddListener(ShowDisplay);
        if (audioTabButton != null) audioTabButton.onClick.AddListener(ShowAudio);
        if (controlsTabButton != null) controlsTabButton.onClick.AddListener(ShowControls);
        if (backButton != null) backButton.onClick.AddListener(Close);

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("MusicVolume", 1f));
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("SfxVolume", 1f));
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        if (voiceOverToggle != null)
        {
            voiceOverToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("VoiceOver", 1) == 1);
            voiceOverToggle.onValueChanged.AddListener(OnVoiceOverChanged);
        }

        if (windowModeToggle != null)
        {
            windowModeToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("Windowed", Screen.fullScreen ? 0 : 1) == 1);
            windowModeToggle.onValueChanged.AddListener(OnWindowModeChanged);
        }

        if (resolutionDropdown != null)
        {
            int savedIndex = Mathf.Clamp(PlayerPrefs.GetInt("ResolutionIndex", 0), 0, resolutions.Length - 1);
            resolutionDropdown.SetValueWithoutNotify(savedIndex);
            resolutionDropdown.RefreshShownValue();
            resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
        }

        AudioListener.volume = PlayerPrefs.GetFloat("MusicVolume", 1f);
        RefreshAudioLabels();
    }

    public void Open()
    {
        if (settingsPanel == null) return;

        settingsPanel.SetActive(true);
        ShowTab(0);
    }

    public void Close()
    {
        PlayerPrefs.Save();

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }

    public void ShowDisplay()
    {
        ShowTab(0);
    }

    public void ShowAudio()
    {
        ShowTab(1);
    }

    public void ShowControls()
    {
        ShowTab(2);
    }

    public void ShowTab(int index)
    {
        if (displayPage != null) displayPage.SetActive(index == 0);
        if (audioPage != null) audioPage.SetActive(index == 1);
        if (controlsPage != null) controlsPage.SetActive(index == 2);

        if (index == 2 && controlsScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            controlsScroll.verticalNormalizedPosition = 1f;
        }
    }

    private void OnMusicChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("MusicVolume", value);
        RefreshAudioLabels();
    }

    private void OnSfxChanged(float value)
    {
        PlayerPrefs.SetFloat("SfxVolume", value);
        RefreshAudioLabels();
    }

    private void OnVoiceOverChanged(bool enabled)
    {
        PlayerPrefs.SetInt("VoiceOver", enabled ? 1 : 0);
    }

    private void OnWindowModeChanged(bool windowed)
    {
        PlayerPrefs.SetInt("Windowed", windowed ? 1 : 0);
        ApplyResolution();
    }

    private void OnResolutionChanged(int index)
    {
        PlayerPrefs.SetInt("ResolutionIndex", index);
        ApplyResolution();
    }

    private void ApplyResolution()
    {
        if (resolutionDropdown == null) return;

        int index = Mathf.Clamp(resolutionDropdown.value, 0, resolutions.Length - 1);
        Vector2Int size = resolutions[index];
        bool windowed = windowModeToggle != null && windowModeToggle.isOn;
        Screen.SetResolution(size.x, size.y, windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
    }

    private void RefreshAudioLabels()
    {
        if (musicValueText != null && musicSlider != null)
        {
            musicValueText.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
        }

        if (sfxValueText != null && sfxSlider != null)
        {
            sfxValueText.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";
        }
    }
}
