using UnityEngine;

namespace Enemies
{
    public class GuardKeyCarrier : MonoBehaviour
    {
        [Header("Key Drop Settings")]
        [Tooltip("Prefab with KeyPickup2D attached")]
        public GameObject keyPrefab;
        [Tooltip("Key ID assigned to the dropped key (overrides prefab's keyId if not empty)")]
        public string keyId = "GuardKey";
        [Tooltip("Optional offset from guard position when spawning the key")]
        public Vector2 dropOffset = Vector2.zero;

        private bool _hasDropped = false;

        public bool HasDropped => _hasDropped;

        /// <summary>
        /// Call this from your Guard Knockout script when the guard gets knocked out.
        /// Safe to call multiple times; the key will only spawn once.
        /// </summary>
        public void OnGuardKnockedOut()
        {
            DropKey();
        }

        public void DropKey()
        {
            if (_hasDropped) return;

            if (keyPrefab == null)
            {
                Debug.LogWarning($"GuardKeyCarrier on {name}: Cannot drop key because 'keyPrefab' is not assigned!");
                return;
            }

            _hasDropped = true;

            Vector3 spawnPos = transform.position + (Vector3)dropOffset;
            GameObject droppedKey = Instantiate(keyPrefab, spawnPos, Quaternion.identity);

            KeyPickup2D pickup = droppedKey.GetComponent<KeyPickup2D>();
            if (pickup != null && !string.IsNullOrEmpty(keyId))
            {
                pickup.keyId = keyId;
            }

            Debug.Log($"{name} was knocked out and dropped key: {keyId}");
        }
    }
}