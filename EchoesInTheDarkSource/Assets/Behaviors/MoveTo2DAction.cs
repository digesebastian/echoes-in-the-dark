using System;
using Player;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, Unity.Properties.GeneratePropertyBag]
[NodeDescription(
    name: "Move To 2D",
    story: "Move [Agent] to [TargetPosition] with [Speed]",
    category: "Action/Navigation",
    id: "f2b3c4d5e6a17890123456789abcdef1")]
public partial class MoveTo2DAction : Action
{
    // Explicit declarations ensure the compiler always finds them
    [SerializeReference] public BlackboardVariable<GameObject> Agent;
    [SerializeReference] public BlackboardVariable<Vector3> TargetPosition;
    [SerializeReference] public BlackboardVariable<float> Speed;
    [SerializeReference] public BlackboardVariable<float> StepDistance;
    [SerializeReference] public BlackboardVariable<GameObject> FootstepPrefab;
    
    // Direct block inputs
    public float stoppingDistance = 0.25f;

    [Tooltip("How often (in seconds) to recalculate the A* path while moving (useful when chasing a moving target)")]
    public float repathInterval = 0.35f;

    private Rigidbody2D _rb2d;
    
    private Animator _animator;
    private static readonly int HorizontalMovement = Animator.StringToHash("HorizontalMovement");
    private static readonly int VerticalMovement = Animator.StringToHash("VerticalMovement");
    private static readonly int PreviousHorizontalMovement = Animator.StringToHash("PreviousHorizontalMovement");
    private static readonly int PreviousVerticalMovement = Animator.StringToHash("PreviousVerticalMovement");
    private static readonly int IsMoving = Animator.StringToHash("IsMoving");
    
    private List<Vector2> _path;
    private int _currentWaypointIndex;
    private float _repathTimer;
    private Vector2 _lastGoalPos;

    private Vector2 _facingDirection = Vector2.zero;
    private Vector2 _lastStepPos;

    protected override Status OnStart()
    {
        if (Agent == null || Agent.Value == null)
            return Status.Failure;

        _animator = Agent.Value.GetComponentInChildren<Animator>();
        _rb2d = Agent.Value.GetComponent<Rigidbody2D>();
        
        _lastStepPos = Agent.Value.transform.position;
        _path = null;
        _currentWaypointIndex = 0;

        _repathTimer = 0f;
        if (!RecalculatePath())
        {
            Vector2 startPos = Agent.Value.transform.position;
            Vector2 goalPos = TargetPosition.Value;
            if (Vector2.Distance(startPos, goalPos) <= stoppingDistance)
                return Status.Success;

            return Status.Failure;
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (Agent == null || Agent.Value == null)
            return Status.Failure;

        Vector2 currentPos = Agent.Value.transform.position;
        Vector2 currentGoal = TargetPosition.Value;

        // Check overall arrival at final destination
        if (Vector2.Distance(currentPos, currentGoal) <= stoppingDistance)
        {
            StopMovement();
            PlaceFootstep();
            return Status.Success;
        }

        // Periodically recalculate A* path if the target moved (e.g., chasing the player)
        _repathTimer += Time.deltaTime;
        if (_repathTimer >= repathInterval && Vector2.Distance(currentGoal, _lastGoalPos) > 0.25f)
        {
            _repathTimer = 0f;
            if (!RecalculatePath())
            {
                StopMovement(); 
                return Status.Failure;
            }
        }

        if (_path == null || _currentWaypointIndex >= _path.Count)
        {
            StopMovement();
            return Status.Success;
        }

        Vector2 waypoint = _path[_currentWaypointIndex];
        float distance = Vector2.Distance(currentPos, waypoint);

        // Advance to next waypoint along the A* path
        if (distance <= stoppingDistance)
        {
            _currentWaypointIndex++;
            if (_currentWaypointIndex >= _path.Count)
            {
                StopMovement();
                return Status.Success;
            }
            waypoint = _path[_currentWaypointIndex];
        }

        Vector2 dir = (waypoint - currentPos).normalized;
        _facingDirection = dir;

        if (_rb2d != null && _rb2d.bodyType == RigidbodyType2D.Dynamic)
        {
            _rb2d.linearVelocity = dir * Speed;
        }

        if (Vector2.Distance(currentPos, _lastStepPos) >= StepDistance.Value)
        {
            PlaceFootstep();
        } 

        UpdateAnimator(_facingDirection);

        return Status.Running;
    }

    private bool RecalculatePath()
    {
        Vector2 startPos = Agent.Value.transform.position;
        Vector2 goalPos = TargetPosition.Value;
        _lastGoalPos = goalPos;

        if (GridPathfinder2D.Instance != null)
        {
            List<Vector2> newPath = GridPathfinder2D.Instance.FindPath(startPos, goalPos);
            if (newPath != null && newPath.Count > 0)
            {
                _path = newPath;
                // Skip index 0 if the guard is already standing right on the first node
                _currentWaypointIndex = (_path.Count > 1 && Vector2.Distance(startPos, _path[0]) < stoppingDistance) ? 1 : 0;
                return true;
            }
            return false;
        }
        else
        {
            _path = new List<Vector2> { goalPos };
            _currentWaypointIndex = 0;
            return true;
        }
    }

    private void StopMovement()
    {
        if (_rb2d != null)
            _rb2d.linearVelocity = Vector2.zero;
    }

    private void UpdateAnimator(Vector2 direction)
    {
        _animator.SetBool(IsMoving, true);

        _animator.SetFloat(HorizontalMovement, direction.x);
        _animator.SetFloat(VerticalMovement, direction.y);
    }

    private void PlaceFootstep()
    {
        // from right since sprite is turned right by default
        Quaternion rotation = Quaternion.FromToRotation(Vector3.right, _facingDirection); 
        GameObject footstep = UnityEngine.Object.Instantiate(FootstepPrefab.Value, Agent.Value.transform.position, rotation);
        // Destroy footstep after it vanishes
        UnityEngine.Object.Destroy(footstep, 1.5f); 
        _lastStepPos = Agent.Value.transform.position;
    }

    protected override void OnEnd()
    {
        StopMovement();
        
        _animator.SetBool(IsMoving, false);
        _animator.SetFloat(PreviousHorizontalMovement, _facingDirection.x);
        _animator.SetFloat(PreviousVerticalMovement, _facingDirection.y);
    }
}