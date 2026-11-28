using System;
using System.Collections.Generic;
using Projectiles;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "HandleCoinCollisionAction", story: "Set new coin point when coin circle hits the guard", category: "Action", id: "f9d0fc289579b17310cef8121f2acb79")]
public partial class HandleCoinCollisionAction : Action
{
    [SerializeReference] public BlackboardVariable<List<GameObject>> CoinPoints;
    [SerializeReference] public BlackboardVariable<bool> IsPlayerInRadius;
    [SerializeReference] public BlackboardVariable<GameObject> Coin;
    
    protected override Status OnStart()
    {
        CoinProjectile coin = Coin.Value.GetComponentInParent<CoinProjectile>();

        if (!coin) return Status.Failure;
        
        if (!coin.HasHit || IsPlayerInRadius) return Status.Success;
            
        GameObject coinPoint = new("CoinPoint");
        coinPoint.transform.position = coin.transform.position;
        CoinPoints.Value.Add(coinPoint);
        Debug.Log("number of coin points " + CoinPoints.Value.Count);
        
        return Status.Success;
    }
}

