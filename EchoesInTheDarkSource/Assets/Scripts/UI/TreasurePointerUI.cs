using UnityEngine;

public class TreasurePointerArrow : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform treasureTransform;
    [SerializeField] private Transform exitDoorTransform;

    [Header("Top-Center HUD Anchor")]
    [SerializeField] private RectTransform arrowRect;
    [SerializeField] private Vector2 topCenterOffset = new Vector2(0f, -48f);
    [SerializeField] private float spriteUpAngleOffset = 0f;
    [SerializeField] private Camera worldCamera;

    [Header("State")]
    [SerializeField] private bool treasureCollected = false;
    [SerializeField] private bool hideWhenTargetReached = false;
    [SerializeField] private float reachedDistance = 1.2f;

    private void Awake()
    {
        if (arrowRect == null)
            arrowRect = GetComponent<RectTransform>();

        if (worldCamera == null)
            worldCamera = Camera.main;

        ApplyTopCenterAnchor();
    }

    private void OnValidate()
    {
        if (arrowRect == null)
            arrowRect = GetComponent<RectTransform>();

        ApplyTopCenterAnchor();
    }

    public void ApplyTopCenterAnchor()
    {
        if (arrowRect == null)
            return;

        arrowRect.anchorMin = new Vector2(0.5f, 1f);
        arrowRect.anchorMax = new Vector2(0.5f, 1f);
        arrowRect.pivot = new Vector2(0.5f, 1f);
        arrowRect.anchoredPosition = topCenterOffset;
    }

    public void OnTreasureCollected()
    {
        treasureCollected = true;
    }

    public void SetExitDoorTarget(Transform exitDoor)
    {
        exitDoorTransform = exitDoor;
    }

    private void LateUpdate()
    {
        ApplyTopCenterAnchor();

        Transform activeTarget = treasureCollected ? exitDoorTransform : treasureTransform;
        if (activeTarget == null || !activeTarget.gameObject.activeInHierarchy)
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
            return;
        }

        if (playerTransform != null && hideWhenTargetReached)
        {
            float dist = Vector2.Distance(playerTransform.position, activeTarget.position);
            bool shouldShow = dist > reachedDistance;
            if (gameObject.activeSelf != shouldShow)
                gameObject.SetActive(shouldShow);
            if (!shouldShow)
                return;
        }
        else if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (worldCamera == null)
            worldCamera = Camera.main;

        Vector3 direction = GetDirectionToTarget(activeTarget);
        if (direction.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f + spriteUpAngleOffset;
            arrowRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private Vector3 GetDirectionToTarget(Transform target)
    {
        if (playerTransform != null)
            return target.position - playerTransform.position;

        if (worldCamera != null)
        {
            Vector3 targetScreen = worldCamera.WorldToScreenPoint(target.position);
            return targetScreen - arrowRect.position;
        }

        return target.position - arrowRect.position;
    }
}