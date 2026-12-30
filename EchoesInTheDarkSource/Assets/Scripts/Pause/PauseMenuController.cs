using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Settings Controls (0 to 100 Sliders)")]
    [SerializeField] private Slider soundsVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;

    [Header("Quit Behavior")]
    [SerializeField] private bool quitReturnsToMainMenu = true;
    [SerializeField] private string mainMenuSceneName = "main_menu";

    // Matches MainMenuController so volume stays synced across both scenes
    public const string SoundsPrefKey = "SoundsVolume";
    public const string MusicPrefKey = "MusicVolume";

    // Gameplay scripts can check PauseMenuController.IsPaused to ignore input while paused
    public static bool IsPaused { get; private set; }

    private float currentSoundsVolume = 1f;
    private float currentMusicVolume = 1f;
    private bool isSettingsOpen;

    private void Awake()
    {
        IsPaused = false;
        isSettingsOpen = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        SyncSlidersFromPrefs();
    }

    private void Update()
    {
        if (!WasEscapePressed())
            return;

        if (isSettingsOpen)
            ShowPausePanel();
        else if (IsPaused)
            Resume();
        else
            Pause();
    }

    private bool WasEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
            return true;
#endif
        return false;
    }

    public void Pause()
    {
        IsPaused = true;
        isSettingsOpen = false;
        Time.timeScale = 0f;

        SyncSlidersFromPrefs();

        if (pausePanel != null) pausePanel.SetActive(true);
        else Debug.LogError("PauseMenuController: Pause Panel is not assigned.");

        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void Resume()
    {
        IsPaused = false;
        isSettingsOpen = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void ShowSettings()
    {
        if (settingsPanel == null)
        {
            Debug.LogError("PauseMenuController: Settings Panel is not assigned.");
            return;
        }

        IsPaused = true;
        isSettingsOpen = true;
        Time.timeScale = 0f;

        SyncSlidersFromPrefs();

        if (pausePanel != null) pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void ShowPausePanel()
    {
        IsPaused = true;
        isSettingsOpen = false;
        Time.timeScale = 0f;

        if (pausePanel != null) pausePanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void QuitGame()
    {
        // Always restore timeScale before leaving the scene or closing
        IsPaused = false;
        isSettingsOpen = false;
        Time.timeScale = 1f;

        if (quitReturnsToMainMenu)
        {
            if (string.IsNullOrEmpty(mainMenuSceneName) || !Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                Debug.LogError($"PauseMenuController: Scene '{mainMenuSceneName}' is not in File -> Build Profiles -> Scene List.");
                return;
            }
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            Application.Quit();
#if UNITY_EDITOR
            Debug.Log("PauseMenuController: Application.Quit() called (ignored inside Editor Play Mode).");
#endif
        }
    }

    // --- Settings (expects Slider Min 0, Max 100) ---
    public void SetSoundsVolume(float value)
    {
        currentSoundsVolume = Mathf.Clamp01(value / 100f);
        PlayerPrefs.SetFloat(SoundsPrefKey, currentSoundsVolume);
        PlayerPrefs.Save();
        ApplyFallbackVolume();
    }

    public void SetMusicVolume(float value)
    {
        currentMusicVolume = Mathf.Clamp01(value / 100f);
        PlayerPrefs.SetFloat(MusicPrefKey, currentMusicVolume);
        PlayerPrefs.Save();
        ApplyFallbackVolume();
    }

    private void SyncSlidersFromPrefs()
    {
        currentSoundsVolume = PlayerPrefs.GetFloat(SoundsPrefKey, 1f);
        currentMusicVolume = PlayerPrefs.GetFloat(MusicPrefKey, 1f);
        ApplyFallbackVolume();

        if (soundsVolumeSlider != null)
            soundsVolumeSlider.SetValueWithoutNotify(Mathf.Round(currentSoundsVolume * 100f));
        if (musicVolumeSlider != null)
            musicVolumeSlider.SetValueWithoutNotify(Mathf.Round(currentMusicVolume * 100f));
    }

    private void ApplyFallbackVolume()
    {
        // Temporary fallback until separate FMOD SFX/Music buses are wired
        AudioListener.volume = Mathf.Max(currentSoundsVolume, currentMusicVolume);
    }

    private void OnDestroy()
    {
        if (IsPaused)
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }
}
