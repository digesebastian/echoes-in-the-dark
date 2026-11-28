using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.SceneManagement;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Monitor Player Collision", story: "Monitor [Player] Collisions", category: "Action",
    id: "a4f61fd866640df82f50f97823df5f9c")]
public partial class MonitorPlayerCollisionAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Player;
    [SerializeReference] public BlackboardVariable<List<GameObject>> HighPoints;
    [SerializeReference] public BlackboardVariable<bool> IsPlayerInRadius;
    [SerializeReference] public BlackboardVariable<bool> DetectionCircleEnabled;
    [SerializeReference] public BlackboardVariable<bool> PlayerDetectionEnabled;

    private Collider2D _guardCircleCollider;
    private Collider2D _guardCollider;
    private Collider2D _playerCircleCollider;
    private Collider2D _playerCollider;
    private GameObject _chaseTargetMarker;
    private LayerMask _obstacleLayerMask;

    protected override Status OnStart()
    {
        _guardCircleCollider = GameObject.GetComponentInChildren<CircleCollider2D>();
        _guardCollider = GameObject.GetComponent<BoxCollider2D>();

        if (Player.Value != null) _playerCircleCollider = Player.Value.GetComponentInChildren<CircleCollider2D>();
        if (Player.Value != null) _playerCollider = Player.Value.GetComponent<BoxCollider2D>();
        
        _obstacleLayerMask = LayerMask.GetMask("Obstacle");
        
        _chaseTargetMarker = new GameObject("ChaseTargetMarker");

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (!_guardCircleCollider || !_playerCircleCollider || !_playerCollider) return Status.Failure;

        if (!PlayerDetectionEnabled.Value) return Status.Running;
        
        if (_guardCollider.IsTouching(_playerCollider))
        {
            Debug.Log("Player Caught! Game Over.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return Status.Success;
        }

        Collider2D colliderToUse = DetectionCircleEnabled ? _guardCircleCollider : _guardCollider;
        bool isOverlapping = colliderToUse.IsTouching(_playerCircleCollider);
        IsPlayerInRadius.Value = isOverlapping;

        if (isOverlapping)
        {
            // Check for walls between the player and the guard
            RaycastHit2D hit = Physics2D.Linecast(GameObject.transform.position, Player.Value.transform.position, _obstacleLayerMask);
            if (hit.collider != null)
            {
                return Status.Running;
            }
            
            _chaseTargetMarker.transform.position = Player.Value.transform.position;

            if (!HighPoints.Value.Contains(_chaseTargetMarker)) HighPoints.Value.Add(_chaseTargetMarker);
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {

        if (_chaseTargetMarker != null) UnityEngine.Object.Destroy(_chaseTargetMarker);
    }
}