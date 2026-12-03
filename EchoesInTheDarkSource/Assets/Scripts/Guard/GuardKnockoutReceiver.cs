using Projectiles;
using Unity.Behavior;
using UnityEngine;

namespace Guard
{
    public class GuardKnockoutReceiver : MonoBehaviour
    {
        [SerializeField] private BehaviorGraphAgent behaviorAgent;
        [SerializeField] private GuardKeyCarrier keyCarrier;

        private void Awake()
        {
            if (behaviorAgent == null)
                behaviorAgent = GetComponent<BehaviorGraphAgent>();

            if (keyCarrier == null)
                keyCarrier = GetComponentInParent<GuardKeyCarrier>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("CoinProjectile"))
                return;

            CoinProjectile coin = other.GetComponent<CoinProjectile>();
            if (!coin || coin.HasHit)
                return;

            behaviorAgent.SetVariableValue("IsKnockedOut", true);

            if (keyCarrier != null)
            {
                keyCarrier.OnGuardKnockedOut();
            }

            Destroy(other.gameObject);
        }
    }
}