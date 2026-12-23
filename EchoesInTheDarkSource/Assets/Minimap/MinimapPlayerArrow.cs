using UnityEngine;

namespace Minimap
{
    public class MinimapPlayerArrow : MonoBehaviour
    {
        [Header("Orientation")]
        [Tooltip("-90 for UP-pointing sprite (Triangle), 0 for RIGHT-pointing sprite.")]
        [SerializeField] private float angleOffset = -90f;

        [Header("Smoothing")]
        [Tooltip("Degrees per second. Set to 0 for instant snapping.")]
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private float minMoveSpeed = 0.05f;

        private Transform _player;
        private Vector3 _lastPosition;
        private float _targetAngle;

        private void Start()
        {
            _player = transform.parent != null ? transform.parent : transform;
            _lastPosition = _player.position;
            _targetAngle = transform.eulerAngles.z;
        }

        private void LateUpdate()
        {
            if (!_player || Time.deltaTime <= 0f)
                return;

            Vector3 currentPos = _player.position;
            Vector2 delta = currentPos - _lastPosition;
            _lastPosition = currentPos;

            Vector2 velocity = delta / Time.deltaTime;
            if (velocity.sqrMagnitude > minMoveSpeed * minMoveSpeed)
            {
                float movementAngle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                _targetAngle = movementAngle + angleOffset;
            }

            Quaternion targetRotation = Quaternion.Euler(0f, 0f, _targetAngle);
            transform.rotation = turnSpeed > 0f
                ? Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime)
                : targetRotation;
        }
    }
}