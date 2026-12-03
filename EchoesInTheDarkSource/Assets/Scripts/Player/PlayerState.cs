using UnityEngine;
using Unity.Behavior;

namespace Player
{
    public class PlayerState : MonoBehaviour
    {
        private Vector2 _facingDirection = Vector2.down;
        private bool _hasClaimedTreasure = false;

        public Vector2 FacingDirection  {
            get => _facingDirection;
            set => _facingDirection = value.normalized; 
        }

        public bool HasClaimedTreasure
        {
            get => _hasClaimedTreasure;
            set
            {
                if (_hasClaimedTreasure == value) return;
                _hasClaimedTreasure = value;

                if (_hasClaimedTreasure)
                    NotifyGuardsTreasureStolen(true);
            }
        }
        
        private void NotifyGuardsTreasureStolen(bool value)
        {
            BehaviorGraphAgent agent = FindFirstObjectByType<BehaviorGraphAgent>();
            if (agent != null)
                agent.SetVariableValue("PlayerClaimedTreasure", value);
        }
        
        private void Start()
        {
            NotifyGuardsTreasureStolen(false);
        }
    }
}
