using System;
using TMPro;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.UI;

namespace Player
{
    public class PlayerState : MonoBehaviour
    {
        public static PlayerState Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            if (rockInventoryCounter && coinInventoryCounter)
            {
                rockInventoryCounter.SetActive(false);
                coinInventoryCounter.SetActive(true);
            }
            SetTreasureSpriteClaimed(false);
        }

        [SerializeReference] public GameObject rockInventoryCounter;
        [SerializeReference] public GameObject coinInventoryCounter;
        [SerializeReference] public TMP_Text noOfRocksText;
        [SerializeReference] public Image treasureSprite;
        
        // Currently selected projectile
        private ProjectileType _currentProjectileType = ProjectileType.Coin;
        public bool hasRocksSelected()
        {
            return _currentProjectileType == ProjectileType.Rock;
        }
        public bool hasCoinSelected()
        {
            return _currentProjectileType == ProjectileType.Coin;
        }
        public void SwitchCurrentlySelectedProjectile()
        {
            if (_currentProjectileType == ProjectileType.Coin)
            {
                _currentProjectileType = ProjectileType.Rock;
                if (rockInventoryCounter && coinInventoryCounter)
                {
                    coinInventoryCounter.SetActive(false);
                    rockInventoryCounter.SetActive(true);
                }
            }
            else
            {
                _currentProjectileType = ProjectileType.Coin;
                if (rockInventoryCounter && coinInventoryCounter)
                {
                    rockInventoryCounter.SetActive(false);
                    coinInventoryCounter.SetActive(true);
                }
            }
        }
        
        // Current number of rocks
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

        // Facing direction
        private Vector2 _facingDirection = Vector2.down;
        public Vector2 FacingDirection  {
            get => _facingDirection;
            set => _facingDirection = value.normalized; 
        }

        // Whether treasure is claimed
        private bool _hasClaimedTreasure = false;
        public bool HasClaimedTreasure
        {
            get => _hasClaimedTreasure;
            set
            {
                if (_hasClaimedTreasure == value) return;
                _hasClaimedTreasure = value;

                if (_hasClaimedTreasure)
                {
                    NotifyGuardsTreasureStolen(true);
                    SetTreasureSpriteClaimed(true);
                }
            }
        }
        
        private void NotifyGuardsTreasureStolen(bool value)
        {
            BehaviorGraphAgent agent = FindFirstObjectByType<BehaviorGraphAgent>();
            if (agent != null)
                agent.SetVariableValue("PlayerClaimedTreasure", value);
        }

        private void SetTreasureSpriteClaimed(bool value)
        {
            if (!treasureSprite) return;
            
            treasureSprite.color =  value ? Color.white : Color.gray5;
        }
        
        private void Start()
        {
            NotifyGuardsTreasureStolen(false);
        }
        
        private enum ProjectileType
        {
            Coin,
            Rock
        }
    }
}
