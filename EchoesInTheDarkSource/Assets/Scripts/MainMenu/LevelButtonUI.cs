using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LevelButtonUI : MonoBehaviour
{
    public enum LevelVisualState
    {
        Locked,
        Unlocked,
        Completed
    }

    [Header("Level Identity")]
    [SerializeField, Min(1)] private int levelNumber = 1;
    [SerializeField] private string sceneName;
    [SerializeField] private MainMenuController menuController;

    [Header("Overlay Icon Image & Sprites")]
    [SerializeField] private Image stateIconImage;
    [SerializeField] private Sprite lockedSprite;
    [SerializeField] private Sprite unlockedSprite;
    [SerializeField] private Sprite completedSprite;

    [Header("Editor Preview Only (uncheck after testing)")]
    [SerializeField] private bool useTestState = false;
    [SerializeField] private LevelVisualState testState = LevelVisualState.Locked;

    public const string CompletedPrefPrefix = "LevelCompleted_";
    private Button button;

    public static string GetCompletedKey(int level) => CompletedPrefPrefix + level;

    public static bool IsLevelCompleted(int level)
    {
        return PlayerPrefs.GetInt(GetCompletedKey(level), 0) == 1;
    }

    public static bool IsLevelUnlocked(int level)
    {
        return level <= 1 || IsLevelCompleted(level - 1);
    }

    public static void MarkLevelCompleted(int level)
    {
        PlayerPrefs.SetInt(GetCompletedKey(level), 1);
        PlayerPrefs.Save();
    }

    public static void ClearCompletion(int maxLevels)
    {
        for (int i = 1; i <= maxLevels; i++)
            PlayerPrefs.DeleteKey(GetCompletedKey(i));
        PlayerPrefs.Save();
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        if (menuController == null)
            menuController = FindFirstObjectByType<MainMenuController>();

        button.onClick.AddListener(OnLevelClicked);
    }

    private void OnEnable()
    {
        RefreshState();
    }

    public void RefreshState()
    {
        if (button == null)
            button = GetComponent<Button>();

        bool isCompleted;
        bool isUnlocked;

#if UNITY_EDITOR
        if (useTestState)
        {
            isCompleted = (testState == LevelVisualState.Completed);
            isUnlocked  = (testState != LevelVisualState.Locked);
        }
        else
#endif
        {
            isCompleted = IsLevelCompleted(levelNumber);
            isUnlocked  = isCompleted || IsLevelUnlocked(levelNumber);
        }

        if (isCompleted)
            ApplyVisual(completedSprite, true);
        else if (isUnlocked)
            ApplyVisual(unlockedSprite, true);
        else
            ApplyVisual(lockedSprite, false);
    }

    private void ApplyVisual(Sprite sprite, bool isInteractable)
    {
        if (button != null)
            button.interactable = isInteractable;

        if (stateIconImage != null)
        {
            stateIconImage.sprite = sprite;
            stateIconImage.enabled = (sprite != null);
            stateIconImage.preserveAspect = true;
            stateIconImage.raycastTarget = false;
        }
    }

    private void OnLevelClicked()
    {
        if (button == null || !button.interactable)
            return;

        if (menuController == null)
            menuController = FindFirstObjectByType<MainMenuController>();

        if (menuController != null)
            menuController.LoadLevel(sceneName);
        else
            Debug.LogWarning($"LevelButtonUI (Level {levelNumber}): No MainMenuController found in scene.");
    }

    [ContextMenu("Debug: Mark This Level Complete")]
    private void DebugMarkComplete()
    {
        MarkLevelCompleted(levelNumber);
        RefreshAllInScene();
    }

    [ContextMenu("Debug: Clear This Level Complete")]
    private void DebugClearComplete()
    {
        PlayerPrefs.DeleteKey(GetCompletedKey(levelNumber));
        PlayerPrefs.Save();
        RefreshAllInScene();
    }

    private void RefreshAllInScene()
    {
        LevelButtonUI[] allButtons = FindObjectsByType<LevelButtonUI>(FindObjectsSortMode.None);
        foreach (LevelButtonUI lb in allButtons)
            lb.RefreshState();
    }
}
