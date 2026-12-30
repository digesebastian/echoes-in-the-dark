using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MenuCharacterWalker : MonoBehaviour
{
    [Header("8-Direction Walk Sprites (1 or more frames each)")]
    [SerializeField] private Sprite[] walkRight;      // East (0 deg)
    [SerializeField] private Sprite[] walkUpRight;    // North-East (45 deg)
    [SerializeField] private Sprite[] walkUp;         // North (90 deg)
    [SerializeField] private Sprite[] walkUpLeft;     // North-West (135 deg)
    [SerializeField] private Sprite[] walkLeft;       // West (180 deg)
    [SerializeField] private Sprite[] walkDownLeft;   // South-West (225 deg)
    [SerializeField] private Sprite[] walkDown;       // South (270 deg)
    [SerializeField] private Sprite[] walkDownRight;  // South-East (315 deg)

    [Header("Light Glow (Optional)")]
    [SerializeField] private Sprite lightSprite; // Leave empty to auto-generate a soft circle
    [SerializeField] private Color lightColor = new Color(1f, 0.95f, 0.82f, 1f);
    [SerializeField] private Vector2 lightSize = new Vector2(280f, 280f);
    [SerializeField, Range(0f, 1f)] private float lightPeakAlpha = 0.55f;
    [SerializeField] private float lightFollowSpeed = 10f; // Higher = tighter lock onto character

    [Header("Character & Layer")]
    [SerializeField] private RectTransform walkerLayer;
    [SerializeField] private Vector2 characterSize = new Vector2(96f, 96f);
    [SerializeField, Range(0f, 1f)] private float characterPeakAlpha = 1f;
    [SerializeField] private float walkSpeed = 150f;  // UI pixels per second
    [SerializeField] private float animationFPS = 8f; // Used when a direction has 2+ frames
    [SerializeField] private float edgeMargin = 80f;

    [Header("Timing & Darkness Fade (0 = start, 1 = end of path)")]
    [SerializeField] private float pauseMin = 0.8f;
    [SerializeField] private float pauseMax = 2.0f;
    [SerializeField, Range(0f, 0.45f)] private float fadeInStart = 0.08f;
    [SerializeField, Range(0.05f, 0.5f)] private float fadeInEnd = 0.28f;
    [SerializeField, Range(0.5f, 0.95f)] private float fadeOutStart = 0.72f;
    [SerializeField, Range(0.55f, 1f)] private float fadeOutEnd = 0.92f;

    private static readonly Vector2[] Directions =
    {
        new Vector2( 1f,  0f),              // 0: Right
        new Vector2( 1f,  1f).normalized,   // 1: UpRight
        new Vector2( 0f,  1f),              // 2: Up
        new Vector2(-1f,  1f).normalized,   // 3: UpLeft
        new Vector2(-1f,  0f),              // 4: Left
        new Vector2(-1f, -1f).normalized,   // 5: DownLeft
        new Vector2( 0f, -1f),              // 6: Down
        new Vector2( 1f, -1f).normalized    // 7: DownRight
    };

    private Sprite activeLightSprite;
    private bool createdRuntimeGlow;
    private int lastDirection = -1;

    private void Awake()
    {
        if (lightSprite != null)
        {
            activeLightSprite = lightSprite;
        }
        else
        {
            activeLightSprite = CreateDefaultGlowSprite();
            createdRuntimeGlow = true;
        }
    }

    private void Start()
    {
        if (walkerLayer == null)
            walkerLayer = GetComponent<RectTransform>();

        StartCoroutine(WalkLoop());
    }

    private IEnumerator WalkLoop()
    {
        while (walkerLayer.rect.width < 1f || walkerLayer.rect.height < 1f)
            yield return null;

        while (true)
        {
            int dirIndex = PickRandomValidDirection();
            if (dirIndex >= 0)
            {
                List<Sprite> frames = CollectFrames(GetDirectionArray(dirIndex));
                yield return StartCoroutine(WalkOnce(dirIndex, frames));
            }

            yield return new WaitForSeconds(Random.Range(pauseMin, pauseMax));
        }
    }

    private IEnumerator WalkOnce(int dirIndex, List<Sprite> frames)
    {
        Vector2 dir = Directions[dirIndex];
        float halfW = walkerLayer.rect.width * 0.5f;
        float halfH = walkerLayer.rect.height * 0.5f;
        float boundW = halfW + edgeMargin;
        float boundH = halfH + edgeMargin;

        Vector2 passPoint = new Vector2(
            Random.Range(-halfW * 0.35f, halfW * 0.35f),
            Random.Range(-halfH * 0.35f, halfH * 0.35f)
        );

        float tBack = DistanceToBounds(passPoint, -dir, boundW, boundH);
        float tFwd = DistanceToBounds(passPoint, dir, boundW, boundH);

        Vector2 startPos = passPoint - dir * tBack;
        Vector2 endPos = passPoint + dir * tFwd;
        float totalDistance = Vector2.Distance(startPos, endPos);
        float duration = totalDistance / Mathf.Max(20f, walkSpeed);

        GameObject walkerGroup = new GameObject("MenuWalker", typeof(RectTransform));
        walkerGroup.transform.SetParent(walkerLayer, false);
        RectTransform groupRect = walkerGroup.GetComponent<RectTransform>();
        groupRect.anchoredPosition = Vector2.zero;
        groupRect.sizeDelta = Vector2.zero;

        // Child 0: Soft light circle behind the character
        GameObject lightObj = new GameObject("FollowLight", typeof(RectTransform), typeof(Image));
        lightObj.transform.SetParent(walkerGroup.transform, false);
        RectTransform lightRect = lightObj.GetComponent<RectTransform>();
        lightRect.anchoredPosition = startPos;
        lightRect.sizeDelta = lightSize;
        Image lightImg = lightObj.GetComponent<Image>();
        lightImg.sprite = activeLightSprite;
        lightImg.raycastTarget = false;
        lightImg.color = new Color(lightColor.r, lightColor.g, lightColor.b, 0f);

        // Child 1: Walking character on top of the light
        GameObject charObj = new GameObject("Character", typeof(RectTransform), typeof(Image));
        charObj.transform.SetParent(walkerGroup.transform, false);
        RectTransform charRect = charObj.GetComponent<RectTransform>();
        charRect.anchoredPosition = startPos;
        charRect.sizeDelta = characterSize;
        Image charImg = charObj.GetComponent<Image>();
        charImg.sprite = frames[0];
        charImg.preserveAspect = true;
        charImg.raycastTarget = false;
        charImg.color = new Color(1f, 1f, 1f, 0f);

        float elapsed = 0f;
        float animTimer = 0f;
        int frameIndex = 0;
        float frameInterval = frames.Count > 1 ? 1f / Mathf.Max(1f, animationFPS) : float.PositiveInfinity;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / duration);

            Vector2 charPos = Vector2.Lerp(startPos, endPos, p);
            charRect.anchoredPosition = charPos;

            float followT = 1f - Mathf.Exp(-Mathf.Max(0.1f, lightFollowSpeed) * Time.deltaTime);
            lightRect.anchoredPosition = Vector2.Lerp(lightRect.anchoredPosition, charPos, followT);

            if (frames.Count > 1)
            {
                animTimer += Time.deltaTime;
                if (animTimer >= frameInterval)
                {
                    animTimer -= frameInterval;
                    frameIndex = (frameIndex + 1) % frames.Count;
                    charImg.sprite = frames[frameIndex];
                }
            }

            float visibility = EvaluateVisibility(p);
            charImg.color = new Color(1f, 1f, 1f, visibility * characterPeakAlpha);
            lightImg.color = new Color(lightColor.r, lightColor.g, lightColor.b, visibility * lightPeakAlpha);

            yield return null;
        }

        Destroy(walkerGroup);
    }

    private float EvaluateVisibility(float p)
    {
        if (p <= fadeInStart || p >= fadeOutEnd)
            return 0f;

        if (p < fadeInEnd)
        {
            float t = (p - fadeInStart) / Mathf.Max(0.001f, fadeInEnd - fadeInStart);
            return Mathf.SmoothStep(0f, 1f, t);
        }

        if (p > fadeOutStart)
        {
            float t = (fadeOutEnd - p) / Mathf.Max(0.001f, fadeOutEnd - fadeOutStart);
            return Mathf.SmoothStep(0f, 1f, t);
        }

        return 1f;
    }

    private int PickRandomValidDirection()
    {
        List<int> valid = new List<int>();
        for (int i = 0; i < Directions.Length; i++)
        {
            if (HasValidSprite(GetDirectionArray(i)))
                valid.Add(i);
        }

        if (valid.Count == 0)
            return -1;

        if (valid.Count > 1 && lastDirection >= 0)
            valid.Remove(lastDirection);

        lastDirection = valid[Random.Range(0, valid.Count)];
        return lastDirection;
    }

    private Sprite[] GetDirectionArray(int index)
    {
        switch (index)
        {
            case 0:  return walkRight;
            case 1:  return walkUpRight;
            case 2:  return walkUp;
            case 3:  return walkUpLeft;
            case 4:  return walkLeft;
            case 5:  return walkDownLeft;
            case 6:  return walkDown;
            default: return walkDownRight;
        }
    }

    private static bool HasValidSprite(Sprite[] sprites)
    {
        if (sprites == null) return false;
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null) return true;
        }
        return false;
    }

    private static List<Sprite> CollectFrames(Sprite[] sprites)
    {
        List<Sprite> result = new List<Sprite>();
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null) result.Add(sprites[i]);
        }
        return result;
    }

    private static float DistanceToBounds(Vector2 origin, Vector2 dir, float boundW, float boundH)
    {
        float tx = dir.x > 0.0001f ? (boundW - origin.x) / dir.x
                 : dir.x < -0.0001f ? (-boundW - origin.x) / dir.x
                 : float.PositiveInfinity;

        float ty = dir.y > 0.0001f ? (boundH - origin.y) / dir.y
                 : dir.y < -0.0001f ? (-boundH - origin.y) / dir.y
                 : float.PositiveInfinity;

        return Mathf.Max(0f, Mathf.Min(tx, ty));
    }

    private Sprite CreateDefaultGlowSprite()
    {
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float alpha = Mathf.Clamp01(1f - dist);
                alpha *= alpha * alpha;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }

    private void OnDestroy()
    {
        if (createdRuntimeGlow && activeLightSprite != null)
        {
            if (activeLightSprite.texture != null)
                Destroy(activeLightSprite.texture);
            Destroy(activeLightSprite);
        }
    }
}
