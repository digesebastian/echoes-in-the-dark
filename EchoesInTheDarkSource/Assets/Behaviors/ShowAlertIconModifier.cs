using System;
using Unity.Behavior;
using UnityEngine;
using Modifier = Unity.Behavior.Modifier;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "ShowAlertIcon", story: "Put [AlertIcon] above the guard", category: "Flow", id: "28136d2c828b88f1e12697f509f9dcb5")]
public partial class ShowAlertIconModifier : Modifier
{
    [SerializeReference] public BlackboardVariable<Sprite> AlertIcon;
    [SerializeReference] public BlackboardVariable<SpriteRenderer> Renderer;
    protected override Status OnStart()
    {
        if (!AlertIcon.Value || !Renderer.Value) return Status.Failure;
        Renderer.Value.enabled = true;
        Renderer.Value.sprite = AlertIcon.Value;
        
        return StartNode(Child);
    }

    protected override Status OnUpdate()
    {
        return Child.CurrentStatus;
    }

    protected override void OnEnd()
    {
        Renderer.Value.enabled = false;
    }
}

