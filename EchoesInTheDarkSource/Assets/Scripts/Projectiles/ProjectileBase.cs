using Player;
using UnityEngine;

namespace Projectiles
{
    public abstract class ProjectileBase : MonoBehaviour
    {
        protected Rigidbody2D rb;
        protected PlayerState playerState;

        // ReSharper disable Unity.PerformanceAnalysis
        public virtual void Throw(Vector2 target, float velocity)
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            playerState = GetComponent<PlayerState>();
        }

        public abstract void Hit();
    }
}
