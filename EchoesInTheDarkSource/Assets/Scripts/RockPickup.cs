using Player;
using UnityEngine;

public class RockPickup : MonoBehaviour
{
    [SerializeReference] public int noOfRocks = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log(other.gameObject.tag);
        if (other.gameObject.CompareTag("Player"))
        {
            PlayerState.Instance.CurrentRocks += noOfRocks;
            Destroy(gameObject);
        }
    }
}
