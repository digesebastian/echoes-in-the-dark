using Projectiles;
using Unity.Behavior;
using UnityEngine;

namespace Guard
{
    public class GuardKnockoutReceiver : MonoBehaviour
    {
        [SerializeField] private BehaviorGraphAgent behaviorAgent;
    
        private void Start()
        {
            if (behaviorAgent == null)
                behaviorAgent = GetComponent<BehaviorGraphAgent>();
        }
    
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("CoinProjectile"))
                return;
            
            CoinProjectile coin = other.GetComponent<CoinProjectile>();
            if (!coin || coin.HasHit)
                return;
    
            behaviorAgent.SetVariableValue("IsKnockedOut", true);
            Destroy(other.gameObject);
        }
    }
}
