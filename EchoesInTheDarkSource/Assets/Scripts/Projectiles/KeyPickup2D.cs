using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class KeyPickup2D : MonoBehaviour
{
    [Header("Key Settings")]
    [Tooltip("Must match the requiredKeyId on the Door2D this key unlocks")]
    public string keyId = "MainKey";

    [Header("Drop Pop Effect")]
    public float pickupDelay = 0.25f;
    public float popDistance = 0.6f;
    public float popDuration = 0.25f;

    private bool _canBePickedUp = false;

    void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    void Start()
    {
        StartCoroutine(DropPopRoutine());
    }

    private IEnumerator DropPopRoutine()
    {
        Vector2 startPos = transform.position;
        Vector2 randomDir = Random.insideUnitCircle.normalized;
        if (randomDir == Vector2.zero) randomDir = Vector2.down;
        Vector2 endPos = startPos + randomDir * popDistance;

        float elapsed = 0f;
        while (elapsed < popDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / popDuration);
            // Smooth ease-out slide
            float ease = 1f - (1f - t) * (1f - t);
            transform.position = Vector2.Lerp(startPos, endPos, ease);
            yield return null;
        }

        if (pickupDelay > popDuration)
            yield return new WaitForSeconds(pickupDelay - popDuration);

        _canBePickedUp = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_canBePickedUp) return;

        PlayerInventory2D inventory = other.GetComponentInParent<PlayerInventory2D>();
        if (inventory != null)
        {
            inventory.AddKey(keyId);
            Destroy(gameObject);
        }
    }
}