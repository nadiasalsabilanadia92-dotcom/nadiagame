using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main Menu: tombol Play, Settings, Exit + panel pengaturan
/// (volume, sensitivitas mouse, kualitas grafis, fullscreen).
/// Pengaturan disimpan dengan PlayerPrefs.
/// </summary>
public class MainMenu : MonoBehaviour
{
    public const string VolumeKey = "MasterVolume";
    public const string SensitivityKey = "MouseSensitivity";
    public const string QualityKey = "QualityLevel";
    public const string FullscreenKey = "Fullscreen";

    [Header("Scene")]
    public string gameSceneName = "Game";

    [Header("Panel")]
    public GameObject mainPanel;
    public GameObject settingsPanel;

    [Header("Kontrol Settings (opsional)")]
    public Slider volumeSlider;
    public Slider sensitivitySlider;
    public TMP_Dropdown qualityDropdown;
    public Toggle fullscreenToggle;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetupSettings();
        ShowMainPanel();
    }

    void SetupSettings()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        AudioListener.volume = volume;
        if (volumeSlider != null)
        {
            volumeSlider.minValue = 0f;
            volumeSlider.maxValue = 1f;
            volumeSlider.SetValueWithoutNotify(volume);
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.5f;
            sensitivitySlider.maxValue = 10f;
            sensitivitySlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(SensitivityKey, 3f));
            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        }

        int quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()),
            0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(quality);
        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
            qualityDropdown.SetValueWithoutNotify(quality);
            qualityDropdown.RefreshShownValue();
            qualityDropdown.onValueChanged.AddListener(SetQuality);
        }

        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        Screen.fullScreen = fullscreen;
        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }
    }

    // ---------- Tombol ----------
    public void PlayGame() => SceneManager.LoadScene(gameSceneName);

    public void OpenSettings()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        PlayerPrefs.Save();
        ShowMainPanel();
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ShowMainPanel()
    {
        if (mainPanel != null) mainPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    // ---------- Settings ----------
    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    public void SetSensitivity(float value) => PlayerPrefs.SetFloat(SensitivityKey, value);

    public void SetQuality(int index)
    {
        QualitySettings.SetQualityLevel(index);
        PlayerPrefs.SetInt(QualityKey, index);
    }

    public void SetFullscreen(bool value)
    {
        Screen.fullScreen = value;
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
    }
}
