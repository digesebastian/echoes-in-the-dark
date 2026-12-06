using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Unstun Guard", story: "Unstun [Self] making it possible to move again", category: "Action", id: "0b72f3b3bc782759257d696949fd64ff")]
public partial class UnstunGuardAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<bool> IsKnockedOut;
    
    
    private Rigidbody2D _rb;
    
    protected override Status OnStart()
    {
        _rb = Self.Value.GetComponent<Rigidbody2D>();
        
        if (!_rb) return Status.Failure;
        
        _rb.linearVelocity = Vector2.zero;
        _rb.bodyType = RigidbodyType2D.Dynamic;
        IsKnockedOut.Value = false;
        
        return Status.Success;
    }
}

