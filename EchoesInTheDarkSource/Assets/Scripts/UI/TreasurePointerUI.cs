using UnityEngine;
using UnityEngine.UI;

public class TreasurePointerUI : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private Image arrowImage;
    [SerializeField] private Transform treasure;
    [SerializeField] private Camera worldCamera;

    [Header("Behavior")]
    [SerializeField] private bool showPointer = true;
    [SerializeField] private bool hideWhenOnScreen = true;
    [SerializeField] private bool rotateTowardTreasure = true;
    [SerializeField] private float topMargin = 50f;
    [SerializeField] private float sidePadding = 60f;

    private RectTransform _arrowRect;
    private RectTransform _canvasRect;

    private void Awake()
    {
        if (arrowImage == null)
            arrowImage = GetComponent<Image>();

        if (arrowImage != null)
        {
            _arrowRect = arrowImage.rectTransform;
            Canvas canvas = arrowImage.GetComponentInParent<Canvas>();
            if (canvas != null)
                _canvasRect = canvas.GetComponent<RectTransform>();
        }

        if (worldCamera == null)
            worldCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (!showPointer || arrowImage == null || _arrowRect == null || _canvasRect == null || treasure == null)
        {
            SetVisible(false);
            return;
        }

        if (!treasure.gameObject.activeInHierarchy)
        {
            SetVisible(false);
            return;
        }

        if (worldCamera == null)
            worldCamera = Camera.main;

        if (worldCamera == null)
            return;

        // 1. Convert treasure world position to normalized viewport space (0..1)
        Vector3 vp = worldCamera.WorldToViewportPoint(treasure.position);

        // Flip coordinates if the target is behind the camera
        if (vp.z < 0f)
        {
            vp.x = 1f - vp.x;
            vp.y = 1f - vp.y;
        }

        bool onScreen = vp.z >= 0f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
        if (hideWhenOnScreen && onScreen)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);

        // 2. Map viewport X (0..1) into Canvas local X (-width/2 .. +width/2)
        float width = _canvasRect.rect.width;
        float height = _canvasRect.rect.height;

        float rawX = (vp.x - 0.5f) * width;
        float maxX = Mathf.Max(0f, width * 0.5f - sidePadding);
        float clampedX = Mathf.Clamp(rawX, -maxX, maxX);

        // Lock Y near the top of the Canvas
        float topY = height * 0.5f - topMargin;

        _arrowRect.anchoredPosition = new Vector2(clampedX, topY);

        // 3. Optionally rotate the arrow (assumes arrow art points Up/+Y at 0 degrees)
        if (rotateTowardTreasure)
        {
            Vector2 targetCanvasPos = new Vector2((vp.x - 0.5f) * width, (vp.y - 0.5f) * height);
            Vector2 dir = targetCanvasPos - _arrowRect.anchoredPosition;
            if (dir.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                _arrowRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
        else
        {
            _arrowRect.localRotation = Quaternion.identity;
        }
    }

    private void SetVisible(bool visible)
    {
        if (arrowImage != null && arrowImage.enabled != visible)
            arrowImage.enabled = visible;
    }
}