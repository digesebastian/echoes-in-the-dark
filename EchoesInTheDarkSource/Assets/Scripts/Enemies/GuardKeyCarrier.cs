using UnityEngine;

public class GuardKeyCarrier : MonoBehaviour
{
    [Header("Drop Settings")]
    [Tooltip("Prefab with KeyPickup2D attached")]
    public GameObject keyPrefab;
    [Tooltip("Key ID assigned to the dropped key (overrides prefab's keyId if not empty)")]
    public string keyId = "MainKey";

    [Header("Coin Detection")]
    [Tooltip("Tag used by your coin projectile GameObject")]
    public string coinTag = "Coin";

    private bool _hasDropped = false;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_hasDropped) return;

        if (IsCoin(collision.collider))
        {
            DropKey();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_hasDropped) return;

        if (IsCoin(other))
        {
            DropKey();
        }
    }

    private bool IsCoin(Collider2D col)
    {
        if (col == null) return false;
        return col.CompareTag(coinTag) || (col.transform.root != null && col.transform.root.CompareTag(coinTag));
    }

    public void DropKey()
    {
        if (_hasDropped || keyPrefab == null) return;
        _hasDropped = true;

        GameObject droppedKey = Instantiate(keyPrefab, transform.position, Quaternion.identity);

        KeyPickup2D pickup = droppedKey.GetComponent<KeyPickup2D>();
        if (pickup != null && !string.IsNullOrEmpty(keyId))
        {
            pickup.keyId = keyId;
        }

        Debug.Log($"{name} dropped key: {keyId}");
    }
}