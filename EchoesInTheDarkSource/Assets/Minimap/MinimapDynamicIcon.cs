using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class MinimapDynamicIcon : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float visibleRange = 6f;

    private SpriteRenderer _iconRenderer;

    private void Awake()
    {
        _iconRenderer = GetComponent<SpriteRenderer>();
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
    }

    private void LateUpdate()
    {
        if (player == null) return;
        float distSq = ((Vector2)transform.position - (Vector2)player.position).sqrMagnitude;
        _iconRenderer.enabled = distSq <= visibleRange * visibleRange;
    }
}