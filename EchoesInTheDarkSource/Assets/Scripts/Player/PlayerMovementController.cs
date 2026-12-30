using System;
using Spotlights;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.InputSystem.Controls;

namespace Player
{
    public class PlayerMovementController : MonoBehaviour
    {
        private enum SpeedState
        {
            Idle, // when the player is pressing nothing
            HoldingBreath, // when the player is standing still and pressing sneak
            Walking, // when the player is moving
            Sprinting, // when the player is moving and pressing sprint (if enabled)
            Sneaking, // when the player is moving and pressing sneak
        }

        public static event System.Action OnLevelClear;
        
        Rigidbody2D rb;

        private PlayerState _playerState;
        private CharacterAudio _characterAudio;

        public InputAction moveAction;
        public bool useNoSprintControls = true;
        
        [SerializeField] private Spotlight spotlight;

        [Header("Movement speeds")]
        [SerializeField] private float sneakSpeed = 1f;
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float sprintSpeed = 8f;

        [Header("Noise min and max at different speeds")]
        [SerializeField] private float noiseMin = 2f;
        [SerializeField] private float idleNoiseMax = 3f;
        [SerializeField] private float walkingNoiseMax = 7f;
        [SerializeField] private float sprintingNoiseMax = 8f;
        [SerializeField] private float sneakingNoiseMax = 4f;
        [SerializeField] private float afterDashNoiseMax = 8f;

        [Header("How much noise increases/decreases at different speeds")]
        [SerializeField] private float noiseDecayRate = 0.04f;
        [SerializeField] private float decayRateBelowIdle = 0.02f;
        [SerializeField] private float idleNoiseDelta = 0.05f;
        [SerializeField] private float walkingNoiseDelta = 0.1f;
        [SerializeField] private float sprintingNoiseDelta = 0.2f;
        [SerializeField] private float sneakingNoiseDelta = 0.04f;
        [SerializeField] private float afterDashNoiseDelta = 0.04f;

        [Header("Dash Settings")]
        [SerializeField] private float dashSpeed = 20f;
        [SerializeField] private float dashDuration = 0.2f;
        [SerializeField] private bool useDashCooldown = true;
        [SerializeField] private float dashCooldown = 1f;
        [SerializeField] private TrailRenderer trailRenderer;
        [SerializeField] private float afterDashNoiseDuration = 1f;
        
        private bool _canDash = true;
        private bool _isDashing;
        private bool _isEmittingNoiseAfterDash;
        private float _afterDashNoiseDurationLeft;

        private Animator _animator;

        private static readonly int HorizontalMovement = Animator.StringToHash("HorizontalMovement");
        private static readonly int VerticalMovement = Animator.StringToHash("VerticalMovement");
        private static readonly int IsMoving = Animator.StringToHash("IsMoving");
        private static readonly int IsSprinting = Animator.StringToHash("IsSprinting");
        private static readonly int PreviousHorizontalMovement = Animator.StringToHash("PreviousHorizontalMovement");
        private static readonly int PreviousVerticalMovement = Animator.StringToHash("PreviousVerticalMovement");

        private float _horizontalMovement;
        private float _verticalMovement;
        private float _noiseEmitted;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();

            _animator = GetComponent<Animator>();
            _noiseEmitted = noiseMin;

            _playerState = GetComponent<PlayerState>();
            _characterAudio = GetComponent<CharacterAudio>();

            moveAction.Enable();
        }

        private void Update()
        {
            // skip movement updates if dashing
            if (_isDashing) {return;}
            
            Vector2 movementInput = moveAction.ReadValue<Vector2>();  
            
            if (GetDashKey().wasPressedThisFrame && _canDash)
            {
                StartCoroutine(Dash(movementInput));
                return;
            }

            bool isMoving =  movementInput != Vector2.zero;
            bool isPressingSprint = !useNoSprintControls && Keyboard.current.shiftKey.isPressed;
            bool isPressingSneak = !isPressingSprint && GetSneakKey().isPressed;

            SpeedState currentSpeedState = GetSpeedState(isMoving, isPressingSprint, isPressingSneak);

            UpdateNoiseEmitted(currentSpeedState);
            spotlight.SetRadius(_noiseEmitted);
            
            // decrement duration for emitting noise after dash
            if (_isEmittingNoiseAfterDash)
            {
                _afterDashNoiseDurationLeft -= Time.deltaTime;
                if (_afterDashNoiseDurationLeft <= 0) _isEmittingNoiseAfterDash = false;
            }
            
            UpdateAnimator(movementInput, currentSpeedState);
            float currentSpeed = GetSpeed(currentSpeedState);
            rb.linearVelocity = currentSpeed * movementInput.normalized;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("ClearLevelZone"))
            {
                if (_playerState != null && _playerState.HasClaimedTreasure)
                {
                    OnLevelClear?.Invoke();
                }
                else
                {
                    Debug.Log("Claim the treasure before clearing the level.");
                }
            }
        }

        private void UpdateAnimator(Vector2 direction, SpeedState speedState)
        {
            bool isMoving = speedState is SpeedState.Walking or SpeedState.Sprinting or SpeedState.Sneaking;
            _animator.SetBool(IsMoving, isMoving);
            _animator.SetBool(IsSprinting, speedState == SpeedState.Sprinting);

            if (isMoving)
            {
                _animator.SetFloat(HorizontalMovement, direction.x);
                _animator.SetFloat(VerticalMovement, direction.y);

                _playerState.FacingDirection = direction;
            }
            else
            {
                _animator.SetFloat(PreviousHorizontalMovement, _playerState.FacingDirection.x);
                _animator.SetFloat(PreviousVerticalMovement, _playerState.FacingDirection.y);
            }
        }
        
        private void UpdateNoiseEmitted(SpeedState speedState)
        {
            var currentNoise = _noiseEmitted;
            float floorMultiplier = _characterAudio != null ? _characterAudio.CurrentCircleMultiplier : 1f;

            if (_isEmittingNoiseAfterDash)
            {
                currentNoise += afterDashNoiseDelta;
                _noiseEmitted = Mathf.Min(afterDashNoiseMax, currentNoise); // Multiply by floorMultiplier too if you want louder dashes on noisy floors
                return;
            }

            // Scale only movement noise caps by the current floor tier
            var (noiseMax, increaseRate) = speedState switch
            {
                SpeedState.Sprinting => (sprintingNoiseMax * floorMultiplier, sprintingNoiseDelta),
                SpeedState.Sneaking  => (sneakingNoiseMax * floorMultiplier, sneakingNoiseDelta),
                SpeedState.Walking   => (walkingNoiseMax * floorMultiplier, walkingNoiseDelta),
                SpeedState.Idle      => (idleNoiseMax, idleNoiseDelta),
                _                    => (noiseMin, 0f)
            };

            // Prevent quiet floors from shrinking below noiseMin (HoldingBreath)
            noiseMax = Mathf.Max(noiseMin, noiseMax);

            // If current noise is higher than the target max, decay smoothly toward noiseMax
            if (currentNoise > noiseMax)
            {
                var belowIdleNoiseLevel = currentNoise < idleNoiseMax;
                currentNoise -= belowIdleNoiseLevel ? decayRateBelowIdle : noiseDecayRate;
                _noiseEmitted = Mathf.Max(noiseMax, currentNoise);
            }
            else
            {
                currentNoise += increaseRate;
                _noiseEmitted = Mathf.Min(currentNoise, noiseMax);
            }
        }

        private SpeedState GetSpeedState(bool isMoving, bool isPressingSprint, bool isPressingSneak)
        {
            if (isPressingSprint)
            {
                return SpeedState.Sprinting;
            }
            if (isMoving)
            {
                return isPressingSneak ? SpeedState.Sneaking : SpeedState.Walking;
            }
            return isPressingSneak ? SpeedState.HoldingBreath : SpeedState.Idle;
        }

        private float GetSpeed(SpeedState state)
        {
            return state switch
            {
                SpeedState.Walking => walkSpeed,
                SpeedState.Sprinting => sprintSpeed,
                SpeedState.Sneaking => sneakSpeed,
                _ => 0f
            };
        }

        private IEnumerator Dash(Vector2 inputDirection)
        {
            _canDash = false;
            _isDashing = true;

            // Dash in the held direction, or fallback to the last facing direction if standing still
            Vector2 dashDirection = inputDirection != Vector2.zero
                ? inputDirection.normalized
                : _playerState.FacingDirection.normalized;

            rb.linearVelocity = dashDirection * dashSpeed;

            if (trailRenderer != null)
            {
                trailRenderer.emitting = true;
            }

            yield return new WaitForSeconds(dashDuration);

            if (trailRenderer != null)
            {
                trailRenderer.emitting = false;
            }

            rb.linearVelocity = Vector2.zero;
            _isDashing = false;
            _isEmittingNoiseAfterDash = true;
            _afterDashNoiseDurationLeft = afterDashNoiseDuration;

            if (useDashCooldown)
            {
                yield return new WaitForSeconds(dashCooldown);
            }

            _canDash = true;
        }

        private ButtonControl GetDashKey()
        {
            return useNoSprintControls ? Keyboard.current.spaceKey : Keyboard.current.mKey;
        }

        private ButtonControl GetSneakKey()
        {
            return useNoSprintControls ? Keyboard.current.shiftKey : Keyboard.current.spaceKey;
        }
    }
}