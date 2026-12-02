using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Move First Point To End", story: "Move First point in [List] to the End of it", category: "Action", id: "cef3aaee1e85f4f5ebd60eb804c63c31")]
public partial class MoveFirstPointToEndAction : Action
{
    [SerializeReference] public BlackboardVariable<List<GameObject>> List;

    protected override Status OnStart()
    {
        if (List?.Value == null || List.Value.Count == 0)
            return Status.Failure;

        if (List.Value.Count > 1)
        {
            GameObject first = List.Value[0];
            List.Value.RemoveAt(0);
            List.Value.Add(first);
        }

        return Status.Success;
    }
}

