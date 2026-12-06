using Projectiles;
using Unity.Behavior;
using UnityEngine;

namespace Enemies
{
    public class GuardKnockoutReceiver : MonoBehaviour
    {
        [SerializeField] private BehaviorGraphAgent behaviorAgent;
        [SerializeField] private GuardKeyCarrier keyCarrier;
        [SerializeField] private GuardCooldownCircle cooldownCircle;
        [SerializeField] private float stunDuration = 3f;

        private void Awake()
        {
            if (behaviorAgent == null)
                behaviorAgent = GetComponent<BehaviorGraphAgent>();

            if (keyCarrier == null)
                keyCarrier = GetComponentInParent<GuardKeyCarrier>();

            if (cooldownCircle == null)
                cooldownCircle = GetComponentInParent<GuardCooldownCircle>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("CoinProjectile"))
                return;

            CoinProjectile coin = other.GetComponent<CoinProjectile>();
            if (!coin || coin.HasHit)
                return;

            behaviorAgent.SetVariableValue("IsKnockedOut", true);

            if (cooldownCircle != null)
            {
                cooldownCircle.StartStunCooldown(stunDuration);
            }

            if (keyCarrier != null)
            {
                keyCarrier.OnGuardKnockedOut();
            }

            Destroy(other.gameObject);
        }
    }
}