using UnityEngine;
using Spotlights;

namespace Projectiles
{
    public class RockProjectile : ProjectileBase
    {
        [SerializeField] private Spotlight spotlight;
        
        [SerializeField] private float spotlightRadius = 0.1f;
        [SerializeField] private float decayTimeTotal = 1.0f;
        [SerializeField] private float spotLightRadiusDelta = 0.02f;
        [SerializeField] private float rotationSpeed = 10f;
        
        private Vector2 _target;
        private float _velocity;
        private bool _hasHit;
        public bool HasHit => _hasHit;
        private bool _shouldRotateRight;
        private float _decayTimeLeft;

        // Initializes the coin and throws it
        public override void Throw(Vector2 target, float velocity)
        {
            base.Throw(target, velocity);

            _target = target;
            _velocity = velocity;
            _hasHit = false;
            _decayTimeLeft = decayTimeTotal;
            
            spotlight.SetRadius(spotlightRadius);

            Vector2 moveDirection = (_target - rb.position).normalized;
            _shouldRotateRight = moveDirection.x > 0; // looks better to rotate right when throwing right
            rb.linearVelocity = moveDirection * _velocity;
        }

        private void FixedUpdate()
        {
            if (_hasHit)
            {
                Decay();
                return;
            }

            rb.rotation += _shouldRotateRight ? -rotationSpeed : rotationSpeed;
            
            if (Vector2.Distance(rb.position, _target) < 0.1f)
            {
                rb.position = _target;
                rb.linearVelocity = Vector2.zero;
                Hit();
            }
        }

        private void Decay()
        {
            float currentRadius = spotlight.GetRadius();
            if (_decayTimeLeft > 0 && currentRadius >= 0f)
            {
                spotlight.SetRadius(currentRadius - spotLightRadiusDelta);
            }
            
            _decayTimeLeft -= Time.fixedDeltaTime;

            if (_decayTimeLeft <= 0f)
            {
                Destroy(gameObject);
            }
        }

        public override void Hit()
        {
            _hasHit = true;

            Decay();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_hasHit && other.CompareTag("Wall"))
            {
                rb.linearVelocity = Vector2.zero;
                Hit();
            }
        }
    }
}