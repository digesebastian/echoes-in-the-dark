using UnityEngine;

namespace Checkpoints
{
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [Header("Visual Feedback (Optional)")]
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private Color inactiveColor = new Color(0.65f, 0.65f, 0.65f, 0.8f);
        [SerializeField] private Color activeColor = new Color(0.22f, 0.95f, 0.69f, 1f);

        [Header("Spawn Offset")]
        [SerializeField] private Vector2 spawnOffset = Vector2.zero;

        private bool _activated;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;

            if (visualRenderer == null)
                visualRenderer = GetComponent<SpriteRenderer>();

            UpdateVisual();
        }

        private void Start()
        {
            Vector2 spawnPos = (Vector2)transform.position + spawnOffset;
            if (CheckpointState.TryGetPosition(out Vector2 savedPos) &&
                Vector2.Distance(savedPos, spawnPos) < 0.1f)
            {
                _activated = true;
                UpdateVisual();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activated || !other.CompareTag("Player"))
                return;

            _activated = true;
            Vector2 spawnPos = (Vector2)transform.position + spawnOffset;
            CheckpointState.SetCheckpoint(spawnPos);
            UpdateVisual();

            Debug.Log($"Checkpoint activated at {spawnPos}", this);
        }

        private void UpdateVisual()
        {
            if (visualRenderer != null)
                visualRenderer.color = _activated ? activeColor : inactiveColor;
        }
        }
}