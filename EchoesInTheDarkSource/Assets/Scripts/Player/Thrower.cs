using System;
using Projectiles;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Player
{
    public class Thrower : MonoBehaviour
    {
        private enum ProjectileType
        {
            Coin,
            Rock
        }
        
        public InputAction throwAction;
        public InputAction changeProjectileAction;
        
        private Vector2 _throwDirection;
        // Variables for managing diagonal throwing
        private const float DiagonalGraceTime = 0.08f;
        private float _lastDiagonalTime;
        
        [SerializeField] private CoinProjectile coinPrefab;
        [SerializeField] private RockProjectile rockPrefab;
        [SerializeField] private GameObject chargeBar;
        [SerializeField] private Sprite[] chargeBarSprites;
        [SerializeField] private float throwForceMax = 10f;
        [SerializeField] private float maxChargeTime = 1f;
        [SerializeField] private float pauseTimeAtMaxCharge = 0.3f;
        
        // Whether to use coin cooldown
        [SerializeField] private bool useThrowCooldown = true;
        // Throwing cooldown in seconds
        [SerializeField] private float throwCooldown = 2f;
        [SerializeField] private int startingNoOfRocks = 2;
        
        private SpriteRenderer _chargeBarRenderer;
        private PlayerState _playerState;
        private float _throwForce = 0;
        private float _throwKeyHeldTime = 0;
        private float _coinCooldownLeft = 0;
        private float _rockCooldownLeft = 0;
        private ProjectileType _currentProjectileType;

        private void Awake()
        {
            _playerState = GetComponent<PlayerState>();
            _playerState.CurrentRocks = startingNoOfRocks;
            _chargeBarRenderer = chargeBar.GetComponent<SpriteRenderer>();
            throwAction.Enable();
            changeProjectileAction.Enable();
            _currentProjectileType = ProjectileType.Coin;
        }

        // Update is called once per frame
        private void Update()
        {
            LowerCooldowns();
            
            if (throwAction.WasPressedThisFrame())
            {
                chargeBar.SetActive(true);
                UpdateChargeBarColor(ThrowOnCooldown());
                if (OutOfRocks())
                {
                    ShowEmptyChargeBar();
                }
                _throwForce = 0;
                _throwKeyHeldTime = 0;
                return;
            }

            if (throwAction.IsPressed())
            {
                // Cycle charge bar state
                float maxChargeWithPause = maxChargeTime + (pauseTimeAtMaxCharge / 2);
                float currentCharge = Mathf.PingPong(_throwKeyHeldTime, maxChargeWithPause);
                currentCharge = Math.Min(currentCharge, maxChargeTime);
                float chargePercent = currentCharge / maxChargeTime;
                _throwForce = chargePercent;
                
                // Update charge bar sprite
                int frameIndex = Mathf.RoundToInt(chargePercent * (chargeBarSprites.Length - 1));
                if (OutOfRocks())
                {
                    ShowEmptyChargeBar();
                }
                else
                {
                    _chargeBarRenderer.sprite = chargeBarSprites[frameIndex];
                }
                UpdateChargeBarColor(ThrowOnCooldown());
                
                // Update last valid throw direction
                Vector2 newThrowDirection = throwAction.ReadValue<Vector2>().normalized;
                if (newThrowDirection != Vector2.zero)
                {
                    bool isDiagonal = newThrowDirection.x != 0 && newThrowDirection.y != 0;
                    if (isDiagonal)
                    {
                        _lastDiagonalTime = Time.time;
                        _throwDirection = newThrowDirection;
                    }
                    else if ((Time.time - _lastDiagonalTime) > DiagonalGraceTime)
                    {
                        // Only update the throw direction after a small window,
                        // to not override diagonal directions too soon
                        _throwDirection = newThrowDirection;
                    }
                }
                
                _throwKeyHeldTime += Time.deltaTime;
            }

            if (throwAction.WasReleasedThisFrame())
            {
                chargeBar.SetActive(false);
                if (ThrowOnCooldown() || OutOfRocks())
                {
                    return;
                }
                
                ThrowObject(_throwForce * throwForceMax, _throwDirection);

                if (_currentProjectileType == ProjectileType.Rock && !OutOfRocks())
                {
                    _playerState.CurrentRocks--;
                }

                StartCooldown();
            }

            if (changeProjectileAction.WasPerformedThisFrame())
            {
                SwitchCurrentlySelectedProjectile();
            }
        }

        private void ThrowObject(float throwForce, Vector2 direction)
        {
            Vector2 target = (Vector2)transform.position + direction * throwForce;

            ProjectileBase projectile = Instantiate(GetCurrentPrefab(), transform.position, Quaternion.identity);
            projectile.Throw(target, 10f);
        }

        private bool ThrowOnCooldown()
        {
            float cooldown = _currentProjectileType == ProjectileType.Coin ? _coinCooldownLeft : _rockCooldownLeft;
            return useThrowCooldown && cooldown > 0;
        }

        private void LowerCooldowns()
        {
            if (_coinCooldownLeft > 0)
            {
                _coinCooldownLeft -= Time.deltaTime;
            }

            if (_rockCooldownLeft > 0)
            {
                _rockCooldownLeft -= Time.deltaTime;
            }
        }

        private void StartCooldown()
        {
            if (!useThrowCooldown) return;

            if (_currentProjectileType == ProjectileType.Coin)
            {
                _coinCooldownLeft = throwCooldown;
            }
            else
            {
                _rockCooldownLeft = throwCooldown;
            }
        }

        private bool OutOfRocks()
        {
            return _currentProjectileType == ProjectileType.Rock && _playerState.CurrentRocks == 0;
        }

        private void SwitchCurrentlySelectedProjectile()
        {
            if (_currentProjectileType == ProjectileType.Coin)
            {
                _currentProjectileType = ProjectileType.Rock;
            }
            else if (_currentProjectileType == ProjectileType.Rock)
            {
                _currentProjectileType = ProjectileType.Coin;
            }
        }

        private ProjectileBase GetCurrentPrefab()
        {
            switch (_currentProjectileType)
            {
                case ProjectileType.Coin:
                    return coinPrefab;
                default:
                    return rockPrefab;
            }
        }

        private void UpdateChargeBarColor(bool shouldGrayOut)
        {
            _chargeBarRenderer.color = shouldGrayOut ? Color.gray2 : Color.white;
        }
        
        private void ShowEmptyChargeBar()
        {
            _chargeBarRenderer.sprite = chargeBarSprites[0];
        }
    }
}