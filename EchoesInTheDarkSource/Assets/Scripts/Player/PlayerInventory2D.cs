using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerInventory2D : MonoBehaviour
{
    [Header("Single-Door Temporary Lock Ability")]
    [Tooltip("Key to temporarily lock the door you are currently standing next to")]
    public KeyCode lockDoorKey = KeyCode.Q;
    [Tooltip("How long (in seconds) the targeted door stays locked against guards")]
    public float temporaryLockDuration = 6.0f;
    [Tooltip("Cooldown (in seconds) before you can temporarily lock a door again")]
    public float lockAbilityCooldown = 8.0f;
    [Tooltip("Optional: require a specific key ID to temporarily lock doors (leave empty to allow ANY collected key)")]
    public string requiredLockAbilityKeyId = "";

    private readonly HashSet<string> _keys = new HashSet<string>();
    private readonly List<Door2D> _nearbyDoors = new List<Door2D>();
    private float _cooldownTimer = 0f;

    void Update()
    {
        if (_cooldownTimer > 0f)
        {
            _cooldownTimer -= Time.deltaTime;
        }

        if (_cooldownTimer <= 0f && WasLockKeyPressed())
        {
            TryLockClosestDoor();
        }
    }

    private bool WasLockKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(lockDoorKey))
            return true;
#endif
        return false;
    }

    private bool CanUseLockAbility()
    {
        if (!string.IsNullOrEmpty(requiredLockAbilityKeyId))
            return HasKey(requiredLockAbilityKeyId);

        return _keys.Count > 0;
    }

    private void TryLockClosestDoor()
    {
        if (!CanUseLockAbility())
        {
            Debug.Log("You need a key to lock doors!");
            return;
        }

        Door2D targetDoor = GetClosestNearbyDoor();
        if (targetDoor == null)
        {
            Debug.Log("No door close enough to lock.");
            return;
        }

        if (targetDoor.TriggerTemporaryLock(temporaryLockDuration))
        {
            _cooldownTimer = lockAbilityCooldown;
            Debug.Log($"Temporarily locked {targetDoor.name} for {temporaryLockDuration}s!");
        }
    }

    private Door2D GetClosestNearbyDoor()
    {
        Door2D closest = null;
        float bestDistSq = float.MaxValue;
        Vector2 playerPos = transform.position;

        for (int i = _nearbyDoors.Count - 1; i >= 0; i--)
        {
            Door2D door = _nearbyDoors[i];
            if (door == null)
            {
                _nearbyDoors.RemoveAt(i);
                continue;
            }

            float distSq = ((Vector2)door.transform.position - playerPos).sqrMagnitude;
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                closest = door;
            }
        }

        return closest;
    }

    public void RegisterNearbyDoor(Door2D door)
    {
        if (door != null && !_nearbyDoors.Contains(door))
        {
            _nearbyDoors.Add(door);
        }
    }

    public void UnregisterNearbyDoor(Door2D door)
    {
        if (door != null)
        {
            _nearbyDoors.Remove(door);
        }
    }

    public void AddKey(string keyId)
    {
        if (string.IsNullOrEmpty(keyId)) return;

        if (_keys.Add(keyId))
        {
            Debug.Log($"Picked up key: {keyId}");
        }
    }

    public bool HasKey(string keyId)
    {
        return !string.IsNullOrEmpty(keyId) && _keys.Contains(keyId);
    }

    public bool UseKey(string keyId)
    {
        if (HasKey(keyId))
        {
            _keys.Remove(keyId);
            return true;
        }
        return false;
    }
}