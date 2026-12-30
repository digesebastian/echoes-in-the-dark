using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FootprintStripEffect : MonoBehaviour
{
    public enum TrailMode
    {
        AgingWalk,              // Newest step spawns darkest (last frame), older steps shift down to lightest (first frame)
        SequentialLightToDark   // Spawns 1 print per frame from first (lightest) to last (darkest), holds, then fades out
    }

    [Header("5 Footprint Sprites (Element 0 = lightest, Element 4 = darkest)")]
    [SerializeField] private Sprite[] footprintFrames;

    [Header("Sequence Mode")]
    [SerializeField] private TrailMode trailMode = TrailMode.AgingWalk;
    [SerializeField] private int totalSteps = 8;          // Used by AgingWalk (SequentialLightToDark uses frame count)
    [SerializeField] private float stepDelay = 0.25f;     // Seconds between each new footprint
    [SerializeField] private float holdDuration = 0.4f;   // Used by SequentialLightToDark before fading out
    [SerializeField] private float fadeOutDuration = 0.4f;

    [Header("Layer & Sizing (tuned for 960x640)")]
    [SerializeField] private RectTransform footprintLayer;
    [SerializeField] private Vector2 footprintSize = new Vector2(12f, 12f);
    [SerializeField] private float stepSpacing = 14f;     // Forward gap between steps along the trail
    [SerializeField] private float sideOffset = 6f;       // Side-to-side gap for left/right feet
    [SerializeField] private float edgePadding = 80f;

    [Header("Sprite Orientation")]
    [SerializeField] private float spriteRotationOffset = 0f; // 0 = toes right, -90 = toes up, 90 = toes down, 180 = toes left
    [SerializeField] private bool flipAlternateSteps = true;  // Mirrors every other foot across the walking line

    [Header("Spawning & Opacity")]
    [SerializeField] private int maxActiveTrails = 3;
    [SerializeField] private float spawnDelayMin = 0.5f;
    [SerializeField] private float spawnDelayMax = 1.4f;
    [SerializeField] private bool allowAnyDirection = true;
    [SerializeField, Range(0f, 1f)] private float peakAlpha = 0.85f; // Use 1 to preserve exact drawn opacity

    private int activeTrails;
    private bool warnedNoFrames;

    private void Start()
    {
        if (footprintLayer == null)
            footprintLayer = GetComponent<RectTransform>();

        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        while (footprintLayer.rect.width < 1f || footprintLayer.rect.height < 1f)
            yield return null;

        while (true)
        {
            List<Sprite> frames = CollectFrames();
            if (frames.Count > 0)
            {
                if (activeTrails < maxActiveTrails)
                    StartCoroutine(PlayTrail(frames));
            }
            else if (!warnedNoFrames)
            {
                Debug.LogWarning("FootprintStripEffect: Assign your 5 footprint slices to Footprint Frames in the Inspector.");
                warnedNoFrames = true;
            }

            float minDelay = Mathf.Max(0.05f, spawnDelayMin);
            float maxDelay = Mathf.Max(minDelay, spawnDelayMax);
            yield return new WaitForSeconds(Random.Range(minDelay, maxDelay));
        }
    }

    private IEnumerator PlayTrail(List<Sprite> frames)
    {
        activeTrails++;

        int frameCount = frames.Count;
        int stepCount = trailMode == TrailMode.AgingWalk
            ? Mathf.Max(1, totalSteps)
            : frameCount;

        float halfW = Mathf.Max(0f, footprintLayer.rect.width * 0.5f - edgePadding);
        float halfH = Mathf.Max(0f, footprintLayer.rect.height * 0.5f - edgePadding);
        float angle = allowAnyDirection
            ? Random.Range(0f, 360f)
            : (Random.value > 0.5f ? Random.Range(-22f, 22f) : Random.Range(158f, 202f));

        GameObject container = new GameObject("FootprintTrail", typeof(RectTransform));
        container.transform.SetParent(footprintLayer, false);
        RectTransform cRect = container.GetComponent<RectTransform>();
        cRect.anchoredPosition = new Vector2(Random.Range(-halfW, halfW), Random.Range(-halfH, halfH));
        cRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        cRect.sizeDelta = Vector2.zero;

        float safeStepDelay = Mathf.Max(0.02f, stepDelay);
        float safeFade = Mathf.Max(0.01f, fadeOutDuration);
        float totalSpan = (stepCount - 1) * stepSpacing;

        Image[] stepImages = new Image[stepCount];
        float elapsed = 0f;

        if (trailMode == TrailMode.AgingWalk)
        {
            float stageDuration = frameCount * safeStepDelay;
            float totalDuration = (stepCount - 1) * safeStepDelay + stageDuration + safeFade;

            while (elapsed < totalDuration)
            {
                for (int i = 0; i < stepCount; i++)
                {
                    float age = elapsed - i * safeStepDelay;
                    if (age < 0f)
                        continue;

                    if (stepImages[i] == null)
                        stepImages[i] = CreateStep(container.transform, i, totalSpan, frames[frameCount - 1]);

                    if (age < stageDuration)
                    {
                        int stage = Mathf.Min(frameCount - 1, Mathf.FloorToInt(age / safeStepDelay));
                        stepImages[i].sprite = frames[frameCount - 1 - stage];
                        stepImages[i].color = new Color(1f, 1f, 1f, peakAlpha);
                    }
                    else
                    {
                        float fadeT = Mathf.Clamp01((age - stageDuration) / safeFade);
                        stepImages[i].sprite = frames[0];
                        stepImages[i].color = new Color(1f, 1f, 1f, peakAlpha * (1f - fadeT));
                    }
                }

                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        else // SequentialLightToDark
        {
            float appearDuration = stepCount * safeStepDelay;
            float holdEnd = appearDuration + Mathf.Max(0f, holdDuration);
            float totalDuration = holdEnd + safeFade;

            while (elapsed < totalDuration)
            {
                for (int i = 0; i < stepCount; i++)
                {
                    if (elapsed < i * safeStepDelay)
                        continue;

                    if (stepImages[i] == null)
                        stepImages[i] = CreateStep(container.transform, i, totalSpan, frames[i]);

                    float alpha = elapsed <= holdEnd
                        ? peakAlpha
                        : peakAlpha * (1f - Mathf.Clamp01((elapsed - holdEnd) / safeFade));

                    stepImages[i].color = new Color(1f, 1f, 1f, alpha);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        Destroy(container);
        activeTrails--;
    }

    private Image CreateStep(Transform parent, int index, float totalSpan, Sprite initialSprite)
    {
        float x = -totalSpan * 0.5f + index * stepSpacing;
        float y = (index % 2 == 0) ? sideOffset : -sideOffset;

        // Parent handles position and left/right mirroring perpendicular to the walking line (+X)
        GameObject stepRoot = new GameObject($"Step_{index}", typeof(RectTransform));
        stepRoot.transform.SetParent(parent, false);
        RectTransform rootRect = stepRoot.GetComponent<RectTransform>();
        rootRect.anchoredPosition = new Vector2(x, y);
        rootRect.sizeDelta = Vector2.zero;
        rootRect.localScale = new Vector3(1f, (flipAlternateSteps && index % 2 == 1) ? -1f : 1f, 1f);

        // Child rotates the sprite independently so flipping always swaps left/right feet cleanly
        GameObject imgObj = new GameObject("Print", typeof(RectTransform), typeof(Image));
        imgObj.transform.SetParent(stepRoot.transform, false);
        RectTransform imgRect = imgObj.GetComponent<RectTransform>();
        imgRect.anchoredPosition = Vector2.zero;
        imgRect.sizeDelta = footprintSize;
        imgRect.localRotation = Quaternion.Euler(0f, 0f, spriteRotationOffset);

        Image img = imgObj.GetComponent<Image>();
        img.sprite = initialSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, peakAlpha);
        return img;
    }

    private List<Sprite> CollectFrames()
    {
        List<Sprite> result = new List<Sprite>();
        if (footprintFrames == null)
            return result;

        for (int i = 0; i < footprintFrames.Length; i++)
        {
            if (footprintFrames[i] != null)
                result.Add(footprintFrames[i]);
        }
        return result;
    }
}
