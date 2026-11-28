using System;
using Player;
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
    public float stoppingDistance = 0.2f;

    private Rigidbody2D _rb2d;
    
    private Animator _animator;
    private static readonly int HorizontalMovement = Animator.StringToHash("HorizontalMovement");
    private static readonly int VerticalMovement = Animator.StringToHash("VerticalMovement");
    private static readonly int PreviousHorizontalMovement = Animator.StringToHash("PreviousHorizontalMovement");
    private static readonly int PreviousVerticalMovement = Animator.StringToHash("PreviousVerticalMovement");
    private static readonly int IsMoving = Animator.StringToHash("IsMoving");

    private Vector2 _facingDirection = Vector2.zero;
    private Vector2 _lastStepPos;

    protected override Status OnStart()
    {
        if (Agent == null || Agent.Value == null)
            return Status.Failure;

        _animator = Agent.Value.GetComponentInChildren<Animator>();
        _rb2d = Agent.Value.GetComponent<Rigidbody2D>();
        
        _lastStepPos = Agent.Value.transform.position;

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (Agent == null || Agent.Value == null)
            return Status.Failure;

        Vector2 currentPos = Agent.Value.transform.position;
        Vector2 target = TargetPosition.Value;
        float distance = Vector2.Distance(currentPos, target);

        // Check arrival
        if (distance <= stoppingDistance)
        {
            if (_rb2d != null)
                _rb2d.linearVelocity = Vector2.zero;
            
            PlaceFootstep();
            return Status.Success;
        }

        Vector2 dir = (target - currentPos).normalized;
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
        if (_rb2d != null)
            _rb2d.linearVelocity = Vector2.zero;
        
        _animator.SetBool(IsMoving, false);
        _animator.SetFloat(PreviousHorizontalMovement, _facingDirection.x);
        _animator.SetFloat(PreviousVerticalMovement, _facingDirection.y);
    }
}