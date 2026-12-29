using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Spotlights
{
    public class Spotlight : MonoBehaviour
    {
        [SerializeField] private float initialRadius = 5.0f;
        [SerializeField] private float shadowFade = 0.4f;
        [SerializeField] private ParticleSystem soundRipples;
        
        private Rigidbody2D _rb;
        private Light2D _spotlight;
        private CircleCollider2D _spotlightCollider;
        
        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic; // ensure the body is kinematic
            
            _spotlight = GetComponentInChildren<Light2D>();
            _spotlightCollider = GetComponent<CircleCollider2D>();
            SetRadius(initialRadius);
        }

        public float GetRadius()
        {
            return _spotlight.pointLightOuterRadius;
        }
        
        public void SetRadius(float radius)
        {
            _spotlight.pointLightOuterRadius = radius;
            _spotlightCollider.radius = radius - (shadowFade * radius);

            if (soundRipples)
            {
                var main = soundRipples.main;
                var diameter = (radius - (shadowFade * radius)) * 2f;
                main.startSize = diameter;
            }
        }
    }
}
