using UnityEngine;

public class TreasurePointerArrow : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform treasureTransform;
    [SerializeField] private Transform exitDoorTransform;

    [Header("Player-Orbit Positioning")]
    [SerializeField] private RectTransform arrowRect;
    [SerializeField] private float distanceFromPlayer = 1.2f;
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
        Transform activeTarget = treasureCollected ? exitDoorTransform : treasureTransform;
        if (activeTarget == null || !activeTarget.gameObject.activeInHierarchy || playerTransform == null)
        {
            gameObject.SetActive(false);
            return;
        }

        Vector2 toTarget = activeTarget.position - playerTransform.position;
        float dist = toTarget.magnitude;

        if (hideWhenTargetReached && dist <= reachedDistance)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);

        if (worldCamera == null)
            worldCamera = Camera.main;

        if (dist < 0.0001f)
            return;

        Vector2 dir = toTarget / dist;
        Vector3 worldPos = playerTransform.position + (Vector3)(dir * distanceFromPlayer);
        Vector3 screenPos = worldCamera.WorldToScreenPoint(worldPos);

        arrowRect.position = new Vector3(screenPos.x, screenPos.y, 0f);

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f + spriteUpAngleOffset;
        arrowRect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}