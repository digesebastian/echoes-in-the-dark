using System.Collections;
using System.Collections.Generic;
using Enemies;
using Unity.Behavior;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(BoxCollider2D))]
public class Door2D : MonoBehaviour
{
    public enum DoorClass
    {
        Standard,
        SpecialLoot,
        Treasure
    }

    [Header("Door Classification")]
    [Tooltip("Standard = normal room doorway; SpecialLoot = locked treasure/item room door")]
    public DoorClass doorClass = DoorClass.Standard;
    [Tooltip("Can the player temporarily lock this door with Q while holding a key?")]
    public bool allowTemporaryLock = true;

    [Header("Door State")]
    public bool isOpen = false;
    public bool isLocked = false;
    [Tooltip("Key ID required to permanently unlock this door when pressing E")]
    public string requiredKeyId = "GuardKey";
    [Tooltip("Remove the key from player inventory once used to unlock")]
    public bool consumeKeyOnUnlock = false;

    [Header("Layer Settings")]
    [Tooltip("Layer when unlocked (NOT in GridPathfinder2D Unwalkable Mask so enemies path through it)")]
    public string unlockedLayerName = "Doors";
    [Tooltip("Layer when locked (MUST be in GridPathfinder2D Unwalkable Mask so enemies path around it)")]
    public string lockedLayerName = "Obstacle";

    [Header("Player Interaction")]
    [Tooltip("Key to open/close or unlock the door when standing near it")]
    public KeyCode interactKey = KeyCode.E;
    [Tooltip("If true, doors opened by the player will also auto-close after autoCloseDelay")]
    public bool autoCloseForPlayer = false;

    [Header("Enemy Behavior")]
    [Tooltip("Allow enemies to automatically open unlocked doors when approaching")]
    public bool enemiesCanOpen = true;
    [Tooltip("Seconds after an enemy passes through before the door closes behind them (0 = stay open)")]
    public float autoCloseDelay = 2.0f;
    [Tooltip("Seconds it takes a guard to force open a door temporarily locked by the player")]
    public float enemyUnlockDuration = 2.5f;
    [Tooltip("Open the door automatically as soon as the guard finishes unlocking it")]
    public bool openAfterEnemyUnlock = true;

    [Header("Visuals (Optional)")]
    public Sprite closedSprite;
    public Sprite openSprite;
    [Tooltip("Rotate door when open (e.g., 90 degrees if using a hinge pivot)")]
    public float openRotationAngle = 0f;

    private BoxCollider2D _solidCollider;
    private BoxCollider2D _triggerCollider;
    private SpriteRenderer _spriteRenderer;
    private Quaternion _closedRotation;
    private Bounds _doorBounds;
    private bool _playerInRange;
    private PlayerInventory2D _nearbyPlayerInventory;
    private int _entitiesInDoorway;
    private Coroutine _autoCloseRoutine;
    private Coroutine _tempLockRoutine;
    private bool _isTemporarilyLocked = false;

    private readonly Dictionary<GameObject, Coroutine> _activeEnemyUnlocks = new Dictionary<GameObject, Coroutine>();

    public bool EffectivelyLocked => isLocked || _isTemporarilyLocked;

    void Awake()
    {
        BoxCollider2D[] colliders = GetComponents<BoxCollider2D>();
        foreach (var col in colliders)
        {
            if (!col.isTrigger && _solidCollider == null)
                _solidCollider = col;
            else if (col.isTrigger && _triggerCollider == null)
                _triggerCollider = col;
        }

        // Ensure a solid (non-trigger) collider always exists to block movement when closed
        if (_solidCollider == null)
        {
            _solidCollider = gameObject.AddComponent<BoxCollider2D>();
            _solidCollider.isTrigger = false;
            if (_triggerCollider != null)
            {
                _solidCollider.offset = _triggerCollider.offset;
                _solidCollider.size = _triggerCollider.size;
            }
        }

        // Ensure an interaction trigger collider exists
        if (_triggerCollider == null)
        {
            _triggerCollider = gameObject.AddComponent<BoxCollider2D>();
            _triggerCollider.isTrigger = true;
            _triggerCollider.offset = _solidCollider.offset;
            _triggerCollider.size = _solidCollider.size + new Vector2(0.5f, 0.5f);
        }

        _doorBounds = _solidCollider.bounds;
        _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        _closedRotation = transform.localRotation;

        if (doorClass == DoorClass.SpecialLoot && !isOpen)
        {
            isLocked = true;
        }
    }

    void Start()
    {
        SyncLayerWithLockState(updateGrid: false);
        ApplyDoorState(isOpen, updateGrid: true);
    }

    void Update()
    {
        if (_playerInRange && WasTempLockPressed())
        {
            ToggleTemporaryLock();
            return;
        }

        if (_playerInRange && WasInteractPressed())
        {
            if (_isTemporarilyLocked)
            {
                Debug.Log($"{name} is temporarily barred shut!");
                return;
            }

            if (isLocked)
            {
                if (_nearbyPlayerInventory != null && _nearbyPlayerInventory.HasKey(requiredKeyId))
                {
                    if (consumeKeyOnUnlock)
                        _nearbyPlayerInventory.UseKey(requiredKeyId);

                    SetLocked(false);
                    SetOpen(true, triggerAutoClose: autoCloseForPlayer);
                    Debug.Log($"{name} ({doorClass}) unlocked with {requiredKeyId}!");
                }
                else
                {
                    Debug.Log($"{name} ({doorClass}) is locked! Requires key: {requiredKeyId}");
                }
                return;
            }

            bool nextState = !isOpen;
            SetOpen(nextState, triggerAutoClose: nextState && autoCloseForPlayer);
        }
    }

    private bool WasTempLockPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Q))
            return true;
#endif
        return false;
    }

    private bool WasInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(interactKey))
            return true;
#endif
        return false;
    }

    public bool ToggleTemporaryLock()
    {
        if (_isTemporarilyLocked)
        {
            CancelTemporaryLock();
            return true;
        }

        if (!allowTemporaryLock || isLocked)
            return false;

        if (_nearbyPlayerInventory == null || !_nearbyPlayerInventory.HasKey(requiredKeyId))
            return false;

        return TriggerTemporaryLock(enemyUnlockDuration);
    }

    public void CancelTemporaryLock()
    {
        if (!_isTemporarilyLocked && _tempLockRoutine == null)
            return;

        if (_tempLockRoutine != null)
        {
            StopCoroutine(_tempLockRoutine);
            _tempLockRoutine = null;
        }

        CancelAllEnemyUnlocks();
        _isTemporarilyLocked = false;
        SyncLayerWithLockState(updateGrid: true);
    }

    public bool TriggerTemporaryLock(float duration)
    {
        if (!allowTemporaryLock || isLocked || _isTemporarilyLocked)
            return false;

        if (_tempLockRoutine != null)
            StopCoroutine(_tempLockRoutine);

        _tempLockRoutine = StartCoroutine(TemporaryLockRoutine(duration));
        return true;
    }

    private IEnumerator TemporaryLockRoutine(float duration)
    {
        _isTemporarilyLocked = true;

        if (isOpen)
        {
            isOpen = false;
            ApplyDoorState(false, updateGrid: false);
        }

        SyncLayerWithLockState(updateGrid: true);

        yield return new WaitForSeconds(duration);

        CancelAllEnemyUnlocks();
        _isTemporarilyLocked = false;
        _tempLockRoutine = null;
        SyncLayerWithLockState(updateGrid: true);
    }

    public void StartEnemyUnlock(GameObject enemy)
    {
        if (enemy == null || !_isTemporarilyLocked)
            return;

        if (_activeEnemyUnlocks.ContainsKey(enemy))
            return;

        GuardCooldownCircle cooldown = enemy.GetComponentInParent<GuardCooldownCircle>();
        if (cooldown == null)
            cooldown = enemy.GetComponentInChildren<GuardCooldownCircle>();

        if (cooldown != null)
            cooldown.StartDoorCooldown(enemyUnlockDuration);

        Coroutine routine = StartCoroutine(EnemyUnlockRoutine(enemy, cooldown));
        _activeEnemyUnlocks[enemy] = routine;
    }

    public void CancelEnemyUnlock(GameObject enemy)
    {
        if (enemy == null)
            return;

        if (_activeEnemyUnlocks.TryGetValue(enemy, out Coroutine routine))
        {
            if (routine != null)
                StopCoroutine(routine);
            _activeEnemyUnlocks.Remove(enemy);
        }

        GuardCooldownCircle cooldown = enemy.GetComponentInParent<GuardCooldownCircle>();
        if (cooldown == null)
            cooldown = enemy.GetComponentInChildren<GuardCooldownCircle>();

        if (cooldown != null)
            cooldown.StopCooldown();
    }

    private void CancelAllEnemyUnlocks()
    {
        foreach (var pair in _activeEnemyUnlocks)
        {
            if (pair.Value != null)
                StopCoroutine(pair.Value);

            if (pair.Key != null)
            {
                GuardCooldownCircle cooldown = pair.Key.GetComponentInParent<GuardCooldownCircle>();
                if (cooldown == null)
                    cooldown = pair.Key.GetComponentInChildren<GuardCooldownCircle>();
                if (cooldown != null)
                    cooldown.StopCooldown();
            }
        }
        _activeEnemyUnlocks.Clear();
    }

    private IEnumerator EnemyUnlockRoutine(GameObject enemy, GuardCooldownCircle cooldown)
    {
        yield return new WaitForSeconds(enemyUnlockDuration);

        _activeEnemyUnlocks.Remove(enemy);

        if (cooldown != null)
            cooldown.StopCooldown();

        if (_isTemporarilyLocked)
        {
            if (_tempLockRoutine != null)
            {
                StopCoroutine(_tempLockRoutine);
                _tempLockRoutine = null;
            }

            _isTemporarilyLocked = false;
            SyncLayerWithLockState(updateGrid: true);

            if (openAfterEnemyUnlock && !EffectivelyLocked)
                SetOpen(true, triggerAutoClose: true);
        }
    }

    public void ToggleDoor()
    {
        if (EffectivelyLocked) return;
        SetOpen(!isOpen, triggerAutoClose: !isOpen && autoCloseForPlayer);
    }

    public void UnlockFromTreasure()
    {
        isLocked = false;
        _isTemporarilyLocked = false;

        SetOpen(true, false);
        SyncLayerWithLockState(updateGrid: true);
    }

    public void SetOpen(bool open, bool triggerAutoClose = true)
    {
        if (open && EffectivelyLocked) return;
        if (isOpen == open) return;

        isOpen = open;
        ApplyDoorState(isOpen, updateGrid: true);

        if (_autoCloseRoutine != null)
        {
            StopCoroutine(_autoCloseRoutine);
            _autoCloseRoutine = null;
        }

        if (isOpen && triggerAutoClose && autoCloseDelay > 0f)
        {
            _autoCloseRoutine = StartCoroutine(AutoCloseCoroutine());
        }
    }

    public void SetLocked(bool locked)
    {
        if (isLocked == locked) return;
        isLocked = locked;

        if (EffectivelyLocked && isOpen)
        {
            isOpen = false;
            ApplyDoorState(false, updateGrid: false);
        }

        SyncLayerWithLockState(updateGrid: true);
    }

    private void SyncLayerWithLockState(bool updateGrid)
    {
        string targetLayerName = EffectivelyLocked ? lockedLayerName : unlockedLayerName;
        int targetLayer = LayerMask.NameToLayer(targetLayerName);

        if (targetLayer != -1)
        {
            gameObject.layer = targetLayer;
        }
        else
        {
            Debug.LogWarning($"Door2D on {name}: Layer '{targetLayerName}' does not exist! Create it in Edit > Project Settings > Tags and Layers.");
        }

        if (updateGrid && GridPathfinder2D.Instance != null)
        {
            GridPathfinder2D.Instance.UpdateBounds(_doorBounds);
        }
    }

    private void ApplyDoorState(bool open, bool updateGrid)
    {
        if (_solidCollider != null)
        {
            _solidCollider.enabled = !open;
        }

        if (_spriteRenderer != null)
        {
            if (open && openSprite != null)
                _spriteRenderer.sprite = openSprite;
            else if (!open && closedSprite != null)
                _spriteRenderer.sprite = closedSprite;
            else if (openSprite == null && closedSprite == null && openRotationAngle == 0f)
            {
                Color c = _spriteRenderer.color;
                c.a = open ? 0.35f : 1f;
                _spriteRenderer.color = c;
            }
        }

        if (openRotationAngle != 0f)
        {
            transform.localRotation = open
                ? _closedRotation * Quaternion.Euler(0f, 0f, openRotationAngle)
                : _closedRotation;
        }

        if (updateGrid && GridPathfinder2D.Instance != null)
        {
            GridPathfinder2D.Instance.UpdateBounds(_doorBounds);
        }
    }

    private IEnumerator AutoCloseCoroutine()
    {
        yield return new WaitForSeconds(autoCloseDelay);

        while (_entitiesInDoorway > 0)
        {
            yield return new WaitForSeconds(0.2f);
        }

        SetOpen(false, triggerAutoClose: false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger) return;

        if (IsPlayer(other))
        {
            _playerInRange = true;
            _nearbyPlayerInventory = other.GetComponentInParent<PlayerInventory2D>();
            if (_nearbyPlayerInventory != null)
                _nearbyPlayerInventory.RegisterNearbyDoor(this);

            _entitiesInDoorway++;
        }
        else if (IsEnemy(other))
        {
            _entitiesInDoorway++;
            GameObject enemyObj = GetEnemyRoot(other);

            if (!enemiesCanOpen)
                return;

            if (_isTemporarilyLocked)
            {
                StartEnemyUnlock(enemyObj);
            }
            else if (!EffectivelyLocked && !isOpen)
            {
                SetOpen(true, triggerAutoClose: true);
            }
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.isTrigger) return;

        if (enemiesCanOpen && IsEnemy(other))
        {
            if (_isTemporarilyLocked)
            {
                StartEnemyUnlock(GetEnemyRoot(other));
            }
            else if (!EffectivelyLocked && !isOpen)
            {
                SetOpen(true, triggerAutoClose: true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.isTrigger) return;

        if (IsPlayer(other))
        {
            _playerInRange = false;
            if (_nearbyPlayerInventory != null)
            {
                _nearbyPlayerInventory.UnregisterNearbyDoor(this);
                _nearbyPlayerInventory = null;
            }
            _entitiesInDoorway = Mathf.Max(0, _entitiesInDoorway - 1);
        }
        else if (IsEnemy(other))
        {
            _entitiesInDoorway = Mathf.Max(0, _entitiesInDoorway - 1);
            CancelEnemyUnlock(GetEnemyRoot(other));
        }
    }

    private bool IsPlayer(Collider2D col)
    {
        return col.CompareTag("Player") || (col.transform.root != null && col.transform.root.CompareTag("Player"));
    }

    private bool IsEnemy(Collider2D col)
    {
        return col.GetComponentInParent<BehaviorGraphAgent>() != null;
    }

    private GameObject GetEnemyRoot(Collider2D col)
    {
        BehaviorGraphAgent agent = col.GetComponentInParent<BehaviorGraphAgent>();
        return agent != null ? agent.gameObject : col.gameObject;
    }
}