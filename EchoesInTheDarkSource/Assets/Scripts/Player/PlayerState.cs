using System;
using UnityEngine;

namespace Player
{
    public class PlayerState : MonoBehaviour
    {
        public int CurrentCoins { get; set; } = 0;

        private Vector2 _facingDirection = Vector2.down;
        public Vector2 FacingDirection  {
            get => _facingDirection;
            set => _facingDirection = value.normalized; 
        }
        public bool HasClaimedTreasure { get; set; } = false;
    } 
}
