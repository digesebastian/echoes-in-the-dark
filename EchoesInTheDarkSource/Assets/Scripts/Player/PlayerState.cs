using System;
using TMPro;
using Unity.Behavior;
using UnityEngine;

namespace Player
{
    public class PlayerState : MonoBehaviour
    {
        public static PlayerState Instance { get; private set; }
        private void Awake() { Instance = this; }
        
        [SerializeReference] public TMP_Text noOfRocksText;

        private int _currentRocks = 0;
        public int CurrentRocks
        {
            get => _currentRocks;
            set
            {
                _currentRocks = value;
                if (noOfRocksText)
                {
                    noOfRocksText.text = "x " + _currentRocks;
                }
            }
        }

        private Vector2 _facingDirection = Vector2.down;
        public Vector2 FacingDirection  {
            get => _facingDirection;
            set => _facingDirection = value.normalized; 
        }

        private bool _hasClaimedTreasure = false;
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
