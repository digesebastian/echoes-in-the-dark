using Projectiles;
using Unity.Behavior;
using UnityEngine;

namespace Enemies
{
    public class GuardKnockoutReceiver : MonoBehaviour
    {
        [SerializeField] private BehaviorGraphAgent behaviorAgent;
        [SerializeField] private GuardKeyCarrier keyCarrier;
        [SerializeField] private float stunDuration = 3f;

        private GuardCooldownCircle _cooldownCircle;
        private Rigidbody2D _rb;
        
        private void Awake()
        {
            if (behaviorAgent == null)
                behaviorAgent = GetComponent<BehaviorGraphAgent>();

            if (keyCarrier == null)
                keyCarrier = GetComponentInParent<GuardKeyCarrier>();

            _cooldownCircle = GetComponentInParent<GuardCooldownCircle>();
            _rb = behaviorAgent.GetComponent<Rigidbody2D>(); 
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("RockProjectile"))
                return;

            RockProjectile rock = other.GetComponent<RockProjectile>();
            if (!rock || rock.HasHit)
                return;

            behaviorAgent.SetVariableValue("IsKnockedOut", true);
            _rb.bodyType = RigidbodyType2D.Kinematic;

            if (_cooldownCircle != null)
            {
                _cooldownCircle.StartStunCooldown(stunDuration);
            }

            if (keyCarrier != null)
            {
                keyCarrier.OnGuardKnockedOut();
            }

            Destroy(other.gameObject);
        }
    }
}