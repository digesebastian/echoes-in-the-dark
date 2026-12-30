using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelCompleteController : MonoBehaviour
{
    [Header("Root & Sequential Groups")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private CanvasGroup congratulationsGroup;
    [SerializeField] private CanvasGroup escapedAndGemGroup;
    [SerializeField] private CanvasGroup buttonsGroup;

    [Header("Gem Glow (Optional)")]
    [SerializeField] private Image gemGlowImage;
    [SerializeField] private bool pulseGlow = true;
    [SerializeField] private float glowPulseSpeed = 2.4f;
    [SerializeField, Range(0f, 1f)] private float glowMinAlphaFactor = 0.6f;
    [SerializeField, Range(0f, 0.2f)] private float glowScalePulse = 0.06f;

    [Header("Buttons & Scene Flow")]
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private bool hideNextLevelButton = false;
    [SerializeField, Min(1)] private int currentLevelNumber = 1;
    [SerializeField] private bool markLevelCompleteOnShow = true;
    [SerializeField] private string nextLevelSceneName = "";
    [SerializeField] private string mainMenuSceneName = "main_menu";

    [Header("Pop-In Timing (Seconds, Unscaled)")]
    [SerializeField] private bool freezeTimeOnShow = true;
    [SerializeField] private float initialDelay = 0.15f;
    [SerializeField] private float popDuration = 0.45f;
    [SerializeField] private float delayBeforeEscaped = 0.35f;
    [SerializeField] private float delayBeforeButtons = 0.45f;
    [SerializeField, Range(0.5f, 1f)] private float startScale = 0.85f;

    [Header("Testing Only (Uncheck Before Saving Prefab)")]
    [SerializeField] private bool triggerOnStartForTesting = false;

    public static bool IsShowing { get; private set; }

    private Coroutine sequenceCoroutine;
    private Texture2D generatedGlowTexture;
    private Sprite generatedGlowSprite;
    private Color glowBaseColor = new Color(0.36f, 0.88f, 0.90f, 0.65f);
    private Vector3 glowBaseScale = Vector3.one;

    private void Awake()
    {
        IsShowing = false;

        if (gemGlowImage != null)
        {
            glowBaseColor = gemGlowImage.color;
            glowBaseScale = gemGlowImage.rectTransform.localScale;
            EnsureGlowSprite();
        }

        ResetGroupsHidden();

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void Start()
    {
        if (triggerOnStartForTesting)
            Show();
    }

    private void Update()
    {
        if (!IsShowing || !pulseGlow || gemGlowImage == null)
            return;

        float wave = (Mathf.Sin(Time.unscaledTime * glowPulseSpeed) + 1f) * 0.5f;
        Color c = glowBaseColor;
        c.a = glowBaseColor.a * Mathf.Lerp(glowMinAlphaFactor, 1f, wave);
        gemGlowImage.color = c;

        float scaleFactor = 1f + glowScalePulse * wave;
        gemGlowImage.rectTransform.localScale = glowBaseScale * scaleFactor;
    }

    [ContextMenu("Debug: Show Level Complete")]
    public void Show()
    {
        if (panelRoot == null)
        {
            Debug.LogError("LevelCompleteController: Panel Root is not assigned.");
            return;
        }

        IsShowing = true;

        if (freezeTimeOnShow)
            Time.timeScale = 0f;

        if (markLevelCompleteOnShow && currentLevelNumber >= 1)
            LevelButtonUI.MarkLevelCompleted(currentLevelNumber);

        if (nextLevelButton != null)
            nextLevelButton.gameObject.SetActive(!hideNextLevelButton);

        ResetGroupsHidden();
        panelRoot.SetActive(true);

        if (sequenceCoroutine != null)
            StopCoroutine(sequenceCoroutine);
        sequenceCoroutine = StartCoroutine(PlaySequence());
    }

    private IEnumerator PlaySequence()
    {
        if (initialDelay > 0f)
            yield return new WaitForSecondsRealtime(initialDelay);

        yield return AnimateGroup(congratulationsGroup, popDuration, startScale);

        if (delayBeforeEscaped > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeEscaped);

        yield return AnimateGroup(escapedAndGemGroup, popDuration, startScale);

        if (delayBeforeButtons > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeButtons);

        yield return AnimateGroup(buttonsGroup, popDuration, startScale);

        // Enable clicks only after buttons finish popping in
        if (buttonsGroup != null)
        {
            buttonsGroup.interactable = true;
            buttonsGroup.blocksRaycasts = true;
        }

        sequenceCoroutine = null;
    }

    private IEnumerator AnimateGroup(CanvasGroup group, float duration, float fromScale)
    {
        if (group == null)
            yield break;

        RectTransform rt = group.transform as RectTransform;
        if (duration <= 0f)
        {
            group.alpha = 1f;
            if (rt != null) rt.localScale = Vector3.one;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Mathf.Clamp01(elapsed / duration);

            group.alpha = t;
            if (rt != null)
            {
                float s = Mathf.LerpUnclamped(fromScale, 1f, EaseOutBack(t));
                rt.localScale = new Vector3(s, s, 1f);
            }

            yield return null;
        }

        group.alpha = 1f;
        if (rt != null) rt.localScale = Vector3.one;
    }

    private void ResetGroupsHidden()
    {
        HideGroup(congratulationsGroup);
        HideGroup(escapedAndGemGroup);
        HideGroup(buttonsGroup);
    }

    private void HideGroup(CanvasGroup group)
    {
        if (group == null)
            return;

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        if (group.transform is RectTransform rt)
            rt.localScale = Vector3.one * startScale;
    }

    private void EnsureGlowSprite()
    {
        // Generates a smooth soft radial glow automatically if no custom sprite is assigned
        if (gemGlowImage.sprite != null)
            return;

        const int size = 128;
        generatedGlowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        generatedGlowTexture.wrapMode = TextureWrapMode.Clamp;

        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) / center;
                float dy = (y - center) / center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha *= alpha;
                generatedGlowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        generatedGlowTexture.Apply();

        generatedGlowSprite = Sprite.Create(
            generatedGlowTexture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );
        gemGlowImage.sprite = generatedGlowSprite;
        gemGlowImage.raycastTarget = false;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = t - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }

    public void LoadNextLevel()
    {
        if (string.IsNullOrEmpty(nextLevelSceneName))
        {
            Debug.LogWarning("LevelCompleteController: Next Level Scene Name is empty.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextLevelSceneName))
        {
            Debug.LogError($"LevelCompleteController: Scene '{nextLevelSceneName}' is not in File -> Build Profiles -> Scene List.");
            return;
        }

        IsShowing = false;
        Time.timeScale = 1f;
        PlayerPrefs.SetString(MainMenuController.LastLevelPrefKey, nextLevelSceneName);
        PlayerPrefs.Save();
        SceneManager.LoadScene(nextLevelSceneName);
    }

    public void ReturnToMainMenu()
    {
        if (string.IsNullOrEmpty(mainMenuSceneName) || !Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError($"LevelCompleteController: Scene '{mainMenuSceneName}' is not in File -> Build Profiles -> Scene List.");
            return;
        }

        IsShowing = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDestroy()
    {
        if (IsShowing)
        {
            IsShowing = false;
            if (freezeTimeOnShow)
                Time.timeScale = 1f;
        }

        if (generatedGlowSprite != null) Destroy(generatedGlowSprite);
        if (generatedGlowTexture != null) Destroy(generatedGlowTexture);
    }
}
