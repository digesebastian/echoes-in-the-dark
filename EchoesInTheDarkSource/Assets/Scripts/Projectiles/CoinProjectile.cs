using UnityEngine;
using Spotlights;

namespace Projectiles
{
    public class CoinProjectile : ProjectileBase
    {
        [SerializeField] private Spotlight spotlight;
        
        [SerializeField] private float decayTimeTotal = 2.0f;
        [SerializeField, Range(1, 5)] private int pulseCycles = 2;
        [SerializeField] private float spotlightMinRadius = 0.1f;
        [SerializeField] private float spotlightMaxRadius = 5f;
        [SerializeField] private float spotLightRadiusDelta = 0.02f;
        [SerializeField] private float rotationSpeed = 30f;

        private Vector2 _target;
        private float _velocity;
        private bool _hasHit;
        public bool HasHit => _hasHit;
        private bool _shouldRotateRight;
        private float _decayTimeLeft;
        private int _cyclesLeft;

        // Initializes the coin and throws it
        public override void Throw(Vector2 target, float velocity)
        {
            base.Throw(target, velocity);

            _target = target;
            _velocity = velocity;
            _hasHit = false;
            _decayTimeLeft = decayTimeTotal;
            _cyclesLeft = pulseCycles;

            spotlight.SetRadius(spotlightMinRadius);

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
                rb.rotation = 0;
                Hit();
            }
        }

        private void Decay()
        {
            float currentRadius = spotlight.GetRadius();
            if (_decayTimeLeft > (decayTimeTotal / 2f))
            {
                if (currentRadius <= spotlightMaxRadius)
                {
                    spotlight.SetRadius(currentRadius + spotLightRadiusDelta);
                }
            }
            else
            {
                if (currentRadius >= 0f)
                {
                    spotlight.SetRadius(currentRadius - spotLightRadiusDelta);
                }
            }
            
            _decayTimeLeft -= Time.fixedDeltaTime;

            if (_decayTimeLeft <= 0f)
            {
                _cyclesLeft--;
                if (_cyclesLeft <= 0)
                {
                    Destroy(gameObject);
                }
                else
                {
                    _decayTimeLeft = decayTimeTotal;
                }
            }
        }

        public override void Hit()
        {
            _hasHit = true;

            Decay();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            bool hitWallOrGuard = other.CompareTag("Wall") || other.CompareTag("Guard");
            if (!_hasHit && hitWallOrGuard)
            {
                rb.linearVelocity = Vector2.zero;
                rb.rotation = 0;
                Hit();
            }
        }
    }
}