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
            Dashing, // when the player is dashing
        }

        public static event System.Action OnLevelClear;
        
        Rigidbody2D rb;

        private PlayerState _playerState;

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

        [Header("How much noise increases/decreases at different speeds")]
        [SerializeField] private float noiseDecayRate = 0.04f;
        [SerializeField] private float decayRateBelowIdle = 0.02f;
        [SerializeField] private float idleNoiseDelta = 0.05f;
        [SerializeField] private float walkingNoiseDelta = 0.1f;
        [SerializeField] private float sprintingNoiseDelta = 0.2f;
        [SerializeField] private float sneakingNoiseDelta = 0.04f;

        [Header("Dash Settings")]
        [SerializeField] private float dashSpeed = 20f;
        [SerializeField] private float dashDuration = 0.2f;
        [SerializeField] private bool useDashCooldown = true;
        [SerializeField] private float dashCooldown = 1f;
        [SerializeField] private TrailRenderer trailRenderer;

        private bool _canDash = true;
        private bool _isDashing;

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

            moveAction.Enable();
        }

        private void Update()
        {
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
            
            // skip movement updates if dashing
            if (_isDashing) {return;}
            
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

            // find the maximum noise emittable at this speed state
            var noiseMax = speedState switch
            {
                SpeedState.Sprinting => sprintingNoiseMax,
                SpeedState.Sneaking => sneakingNoiseMax,
                SpeedState.Walking => walkingNoiseMax,
                SpeedState.Idle => idleNoiseMax,
                // while dashing the player's noise should not be high until after the dash finishes
                SpeedState.Dashing => idleNoiseMax, 
                _ => noiseMin
            };

            // if the current noise is higher than the max for the speed state decrease it
            if (currentNoise > noiseMax)
            {
                var belowIdleNoiseLevel = currentNoise < idleNoiseMax;
                currentNoise -= belowIdleNoiseLevel ? decayRateBelowIdle : noiseDecayRate;
                _noiseEmitted = Mathf.Max(noiseMin, currentNoise);
            }
            else
            {
                // if not increase the noise according to the speed state
                currentNoise += speedState switch
                {
                    SpeedState.Sprinting => sprintingNoiseDelta,
                    SpeedState.Sneaking => sneakingNoiseDelta,
                    SpeedState.Walking => walkingNoiseDelta,
                    SpeedState.Idle => idleNoiseDelta,
                    SpeedState.Dashing => idleNoiseDelta,
                    _ => 0f
                };

                _noiseEmitted = Mathf.Min(currentNoise, noiseMax);
            }
        }

        private SpeedState GetSpeedState(bool isMoving, bool isPressingSprint, bool isPressingSneak)
        {
            if (_isDashing)
            {
                return SpeedState.Dashing;
            }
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