using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject levelsPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Scene Loading")]
    [SerializeField] private string firstLevelSceneName = "";
    [SerializeField] private bool continueFromLastLevel = true;
    [SerializeField] private int totalLevels = 10;

    [Header("Settings Controls (0 to 100 Sliders)")]
    [SerializeField] private Slider soundsVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;

    public const string LastLevelPrefKey = "LastLevelScene";
    public const string SoundsPrefKey = "SoundsVolume";
    public const string MusicPrefKey = "MusicVolume";

    private float currentSoundsVolume = 1f;
    private float currentMusicVolume = 1f;

    public static float GetSoundsVolume() => PlayerPrefs.GetFloat(SoundsPrefKey, 1f);
    public static float GetMusicVolume()  => PlayerPrefs.GetFloat(MusicPrefKey, 1f);

    private void Start()
    {
        Time.timeScale = 1f;

        currentSoundsVolume = PlayerPrefs.GetFloat(SoundsPrefKey, 1f);
        currentMusicVolume  = PlayerPrefs.GetFloat(MusicPrefKey, 1f);
        ApplyFallbackVolume();

        if (soundsVolumeSlider != null)
            soundsVolumeSlider.SetValueWithoutNotify(Mathf.Round(currentSoundsVolume * 100f));
        if (musicVolumeSlider != null)
            musicVolumeSlider.SetValueWithoutNotify(Mathf.Round(currentMusicVolume * 100f));

        if (mainMenuPanel != null)
            ShowMainMenu();
        else
            Debug.LogError("MainMenuController: Main Menu Panel is not assigned on MenuManager.");
    }

    // --- Panel Switching ---
    public void ShowMainMenu() => SetActivePanel(mainMenuPanel, "Main Menu Panel");
    public void ShowLevels()   => SetActivePanel(levelsPanel, "Levels Panel");
    public void ShowSettings() => SetActivePanel(settingsPanel, "Settings Panel");

    private void SetActivePanel(GameObject target, string slotName)
    {
        if (target == null)
        {
            Debug.LogError($"MainMenuController: '{slotName}' is not assigned on MenuManager.");
            return;
        }

        if (mainMenuPanel != null) mainMenuPanel.SetActive(target == mainMenuPanel);
        if (levelsPanel != null)   levelsPanel.SetActive(target == levelsPanel);
        if (settingsPanel != null) settingsPanel.SetActive(target == settingsPanel);
    }

    // --- Scene Loading ---
    public void PlayGame()
    {
        string targetScene = firstLevelSceneName;

        if (continueFromLastLevel)
        {
            string savedScene = PlayerPrefs.GetString(LastLevelPrefKey, "");
            if (!string.IsNullOrEmpty(savedScene) && Application.CanStreamedLevelBeLoaded(savedScene))
                targetScene = savedScene;
        }

        LoadLevel(targetScene);
    }

    public void LoadLevel(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("MainMenuController: Scene name is empty. Set First Level Scene Name on MenuManager.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"MainMenuController: Scene '{sceneName}' is not in File -> Build Profiles -> Scene List.");
            return;
        }

        PlayerPrefs.SetString(LastLevelPrefKey, sceneName);
        PlayerPrefs.Save();

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void ResetProgress()
    {
        PlayerPrefs.DeleteKey(LastLevelPrefKey);
        LevelButtonUI.ClearCompletion(totalLevels);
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

    private void ApplyFallbackVolume()
    {
        // Prevents dragging one slider to 0 from muting the entire game until separate SFX/Music buses are connected
        AudioListener.volume = Mathf.Max(currentSoundsVolume, currentMusicVolume);
    }
}
