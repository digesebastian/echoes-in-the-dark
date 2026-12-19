using System;
using System.Collections.Generic;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;
using Random = Unity.Mathematics.Random;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Generate Investigation Points", story: "Create Investigation Points", category: "Action", id: "ee794e8e0efd52d4fb93792f0a7fa345")]
public partial class GenerateInvestigationPointsAction : Action
{
    [SerializeReference] public BlackboardVariable<Vector3> Origin;
    [SerializeReference] public BlackboardVariable<List<GameObject>> MidPoints;
    [SerializeReference] public BlackboardVariable<int> PointCount;
    [SerializeReference] public BlackboardVariable<float> SearchRadius;
    
    protected override Status OnStart()
    {
        if (Origin?.Value == null || MidPoints?.Value == null)
            return Status.Failure;
        
        // Setting default values 
        var pointCount = PointCount?.Value ?? 5;
        var searchRadius = SearchRadius?.Value ?? 9;
        
        Vector2 center = Origin.Value;

        // generate random points around the center
        for (int i = 0; i < pointCount; i++)
        {
            Vector2 randomDir = UnityEngine.Random.insideUnitCircle.normalized;
            Vector2 spawnPos = center + (randomDir * UnityEngine.Random.Range(2f, searchRadius));
            
            GameObject newPoint = new($"MidPoint_{i}");
            newPoint.transform.position = spawnPos;
            MidPoints.Value.Add(newPoint);
        }

        return Status.Success;
    }
}

