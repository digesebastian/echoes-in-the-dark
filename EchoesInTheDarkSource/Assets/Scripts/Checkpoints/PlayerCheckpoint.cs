using UnityEngine;

namespace Checkpoints
{
    public class PlayerCheckpoint : MonoBehaviour
    {
        private Vector2 _startPosition;
        private Rigidbody2D _rb;

        private void Awake()
        {
            _startPosition = transform.position;
            _rb = GetComponent<Rigidbody2D>();

            if (CheckpointState.TryGetPosition(out Vector2 savedPos))
            {
                TeleportTo(savedPos);
            }
        }

        public void Respawn()
        {
            Vector2 target = CheckpointState.TryGetPosition(out Vector2 savedPos)
                ? savedPos
                : _startPosition;

            TeleportTo(target);
        }

        private void TeleportTo(Vector2 target)
        {
            transform.position = new Vector3(target.x, target.y, transform.position.z);

            if (_rb != null)
            {
                _rb.position = target;
                _rb.linearVelocity = Vector2.zero;
            }

            Physics2D.SyncTransforms();
        }
    }
}