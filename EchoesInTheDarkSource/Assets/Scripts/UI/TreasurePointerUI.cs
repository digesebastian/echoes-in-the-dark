using Player;
using UnityEngine;
using UnityEngine.UI;

public class TreasurePointerUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("UI RectTransform of the arrow placed near the top of the screen")]
    [SerializeField] private RectTransform arrowRect;
    [Tooltip("Transform of the treasure pickup in the world")]
    [SerializeField] private Transform treasureTarget;
    [Tooltip("Main camera rendering the 2D scene (defaults to Camera.main)")]
    [SerializeField] private Camera worldCamera;
    [Tooltip("PlayerState to hide the arrow once HasClaimedTreasure is true")]
    [SerializeField] private PlayerState playerState;

    [Header("Screen Positioning")]
    [Tooltip("Turn the treasure pointer arrow on or off in the Inspector")]
    [SerializeField] private bool showPointer = true;
    [Tooltip("Distance in Canvas units below the top edge of the screen")]
    [SerializeField] private float topMargin = 55f;
    [Tooltip("Horizontal padding in Canvas units from the left/right edges")]
    [SerializeField] private float sidePadding = 70f;
    [Tooltip("Hide the arrow when the treasure is already inside the visible screen")]
    [SerializeField] private bool hideWhenOnScreen = true;
    [Tooltip("Extra viewport margin (0.02 = 2%) allowed when checking if the treasure is on screen")]
    [SerializeField] private float onScreenMargin = 0.02f;
    [Tooltip("Rotate the arrow toward the treasure; if false, it stays upright at the top")]
    [SerializeField] private bool rotateTowardTarget = false;

    [Header("Debug")]
    [SerializeField] private bool logHiddenReason = false;

    private Canvas _parentCanvas;
    private RectTransform _canvasRect;
    private Image _arrowImage;
    private string _lastHideReason = string.Empty;
    private bool _loggedVisibleOnce = false;

    private void Awake()
    {
        if (arrowRect == null)
            arrowRect = GetComponent<RectTransform>();

        if (worldCamera == null)
            worldCamera = Camera.main;

        if (playerState == null)
            playerState = FindFirstObjectByType<PlayerState>();

        RefreshReferences();
    }

    private void OnEnable()
    {
        _loggedVisibleOnce = false;
        RefreshReferences();
    }

    private void RefreshReferences()
    {
        if (arrowRect == null)
            return;

        _arrowImage = arrowRect.GetComponent<Image>();
        if (_arrowImage == null)
            _arrowImage = arrowRect.GetComponentInChildren<Image>(true);

        _parentCanvas = arrowRect.GetComponentInParent<Canvas>();
        if (_parentCanvas != null)
            _canvasRect = _parentCanvas.GetComponent<RectTransform>();
    }

    private void LateUpdate()
    {
        if (arrowRect == null || _canvasRect == null)
        {
            RefreshReferences();
            if (arrowRect == null || _canvasRect == null)
                return;
        }

        if (!showPointer)
        {
            HideWithReason("showPointer is false");
            return;
        }

        if (playerState != null && playerState.HasClaimedTreasure)
        {
            HideWithReason("playerState.HasClaimedTreasure is true");
            return;
        }

        if (treasureTarget == null)
        {
            HideWithReason("treasureTarget is null");
            return;
        }

        if (!treasureTarget.gameObject.activeInHierarchy)
        {
            HideWithReason("treasureTarget is inactive in hierarchy");
            return;
        }

        if (worldCamera == null)
            worldCamera = Camera.main;

        if (worldCamera == null)
        {
            HideWithReason("worldCamera is null");
            return;
        }

        Vector3 viewportPos = worldCamera.WorldToViewportPoint(treasureTarget.position);
        bool isBehindCamera = viewportPos.z < 0f;

        if (isBehindCamera)
        {
            viewportPos.x = 1f - viewportPos.x;
            viewportPos.y = 1f - viewportPos.y;
        }

        float minBound = -onScreenMargin;
        float maxBound = 1f + onScreenMargin;

        bool isOnScreen = !isBehindCamera &&
                          viewportPos.x >= minBound && viewportPos.x <= maxBound &&
                          viewportPos.y >= minBound && viewportPos.y <= maxBound;

        if (hideWhenOnScreen && isOnScreen)
        {
            HideWithReason($"hideWhenOnScreen is true and treasure is on screen (vp={viewportPos.x:F2},{viewportPos.y:F2})");
            return;
        }

        _lastHideReason = string.Empty;
        SetArrowVisible(true);

        float canvasWidth = _canvasRect.rect.width;
        float canvasHeight = _canvasRect.rect.height;

        float rawX = (viewportPos.x - 0.5f) * canvasWidth;
        float maxX = Mathf.Max(0f, (canvasWidth * 0.5f) - sidePadding);
        float clampedX = Mathf.Clamp(rawX, -maxX, maxX);

        float clampedY = (canvasHeight * 0.5f) - topMargin;

        arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
        arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
        arrowRect.pivot = new Vector2(0.5f, 0.5f);
        arrowRect.anchoredPosition = new Vector2(clampedX, clampedY);

        if (rotateTowardTarget)
        {
            Vector2 targetCanvasPoint = new Vector2(
                (viewportPos.x - 0.5f) * canvasWidth,
                (viewportPos.y - 0.5f) * canvasHeight
            );
            Vector2 dirToTreasure = targetCanvasPoint - arrowRect.anchoredPosition;

            if (dirToTreasure.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(dirToTreasure.y, dirToTreasure.x) * Mathf.Rad2Deg - 90f;
                arrowRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
        else
        {
            arrowRect.localRotation = Quaternion.identity;
        }

        if (logHiddenReason && !_loggedVisibleOnce)
        {
            _loggedVisibleOnce = true;
            Debug.Log($"[TreasurePointerUI] Visible at anchoredPos={arrowRect.anchoredPosition}, vp=({viewportPos.x:F2},{viewportPos.y:F2}), canvas=({canvasWidth:F0}x{canvasHeight:F0})", this);
        }
    }

    public void SetShowPointer(bool enabled)
    {
        showPointer = enabled;
        if (!showPointer)
        {
            HideWithReason("SetShowPointer(false) called");
        }
    }

    private void HideWithReason(string reason)
    {
        SetArrowVisible(false);

        if (logHiddenReason && _lastHideReason != reason)
        {
            _lastHideReason = reason;
            _loggedVisibleOnce = false;
            Debug.Log($"[TreasurePointerUI] Hidden because: {reason}", this);
        }
    }

    private void SetArrowVisible(bool visible)
    {
        if (_arrowImage != null)
        {
            if (_arrowImage.enabled != visible)
                _arrowImage.enabled = visible;
        }
        else if (arrowRect != null && arrowRect.gameObject.activeSelf != visible)
        {
            arrowRect.gameObject.SetActive(visible);
        }
    }
}