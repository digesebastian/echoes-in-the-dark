using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(LineRenderer))]
public class LaserEmitter : MonoBehaviour
{
    public enum MovementMode
    {
        Static,
        Sweep,
        ContinuousSpin,
        LinearPatrol
    }

    [Header("Beam Settings")]
    [SerializeField] private float maxDistance = 20f;
    [SerializeField] private LayerMask wallLayers;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private float beamWidth = 0.08f;
    [SerializeField] private Color activeColor = Color.red;
    [SerializeField] private Color warningColor = new Color(1f, 0.3f, 0.3f, 0.35f);

    [Header("Movement Settings")]
    [SerializeField] private MovementMode movementMode = MovementMode.Static;
    [Tooltip("90 for quarter circle, 180 for half circle.")]
    [SerializeField] private float sweepAngle = 90f;
    [SerializeField] private float moveSpeed = 1f;
    [Tooltip("Used only in Linear Patrol mode.")]
    [SerializeField] private Vector2 patrolOffset = new Vector2(0f, 3f);

    [Header("Timing & Blinking")]
    [SerializeField] private bool isBlinking = false;
    [SerializeField] private float onDuration = 2f;
    [SerializeField] private float offDuration = 2f;
    [SerializeField] private float warningDuration = 0.4f;
    [Tooltip("Shift the cycle start time to create waves or alternating stacks.")]
    [SerializeField] private float startOffset = 0f;

    [Header("Detection")]
    [SerializeField] private float detectionCooldown = 0.5f;
    public UnityEvent OnPlayerDetected;
    public bool enablePlayerDetection = true;

    private LineRenderer _lineRenderer;
    private Vector3 _startPosition;
    private float _startAngle;
    private float _lastDetectionTime = -999f;

    private void Awake()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        _lineRenderer.positionCount = 2;
        _lineRenderer.useWorldSpace = true;

        _startPosition = transform.position;
        _startAngle = transform.eulerAngles.z;
    }

    private void Update()
    {
        UpdateMovement();
        UpdateLaserState();
    }

    private void UpdateMovement()
    {
        float t = Time.time * moveSpeed + startOffset;

        switch (movementMode)
        {
            case MovementMode.Static:
                break;

            case MovementMode.Sweep:
                // Smoothly oscillates from 0 (start angle) to 1 (start angle + sweepAngle)
                float normalized = (1f - Mathf.Cos(t)) * 0.5f;
                float angleOffset = normalized * sweepAngle;
                transform.rotation = Quaternion.Euler(0f, 0f, _startAngle + angleOffset);
                break;

            case MovementMode.ContinuousSpin:
                transform.Rotate(0f, 0f, moveSpeed * 90f * Time.deltaTime);
                break;

            case MovementMode.LinearPatrol:
                float pingPong = Mathf.PingPong(t, 1f);
                transform.position = Vector3.Lerp(_startPosition, _startPosition + (Vector3)patrolOffset, pingPong);
                break;
        }
    }

    private void UpdateLaserState()
    {
        if (!isBlinking)
        {
            FireBeam(isWarning: false);
            return;
        }

        float cycleLength = onDuration + offDuration;
        if (cycleLength <= 0f) return;

        float cycleTime = (Time.time + startOffset) % cycleLength;
        if (cycleTime < 0f) cycleTime += cycleLength;

        if (cycleTime < onDuration)
        {
            FireBeam(isWarning: false);
        }
        else if (cycleTime >= cycleLength - warningDuration)
        {
            FireBeam(isWarning: true);
        }
        else
        {
            _lineRenderer.enabled = false;
        }
    }

    private void FireBeam(bool isWarning)
    {
        _lineRenderer.enabled = true;
        _lineRenderer.startWidth = isWarning ? beamWidth * 0.35f : beamWidth;
        _lineRenderer.endWidth = _lineRenderer.startWidth;

        Color beamColor = isWarning ? warningColor : activeColor;
        _lineRenderer.startColor = beamColor;
        _lineRenderer.endColor = beamColor;

        Vector2 origin = transform.position;
        Vector2 direction = transform.right;
        LayerMask combinedMask = wallLayers | playerLayer;

        RaycastHit2D hit = Physics2D.Raycast(origin, direction, maxDistance, combinedMask);
        Vector2 endPoint = hit.collider != null ? hit.point : origin + direction * maxDistance;

        _lineRenderer.SetPosition(0, origin);
        _lineRenderer.SetPosition(1, endPoint);

        if (!isWarning && hit.collider != null)
        {
            bool hitPlayer = ((1 << hit.collider.gameObject.layer) & playerLayer) != 0;
            if (hitPlayer && enablePlayerDetection && Time.time >= _lastDetectionTime + detectionCooldown)
            {
                _lastDetectionTime = Time.time;
                Debug.Log($"[LaserEmitter] {gameObject.name} detected player!");
                OnPlayerDetected?.Invoke();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 origin = transform.position;
        float gizmoLength = 3f;

        // Keep the gizmo locked to the true start angle even during Play Mode
        Vector3 startDir = Application.isPlaying
            ? Quaternion.Euler(0f, 0f, _startAngle) * Vector3.right
            : transform.right;

        // Red line = exact start direction
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin, origin + startDir * gizmoLength);

        if (movementMode == MovementMode.Sweep)
        {
            Gizmos.color = Color.yellow;

            // End boundary line
            Vector3 endDir = Quaternion.Euler(0f, 0f, sweepAngle) * startDir;
            Gizmos.DrawLine(origin, origin + endDir * gizmoLength);

            // Curved arc showing the exact sweep path
            int segments = 20;
            Vector3 prevPoint = origin + startDir * gizmoLength;
            for (int i = 1; i <= segments; i++)
            {
                float stepAngle = sweepAngle * (i / (float)segments);
                Vector3 nextDir = Quaternion.Euler(0f, 0f, stepAngle) * startDir;
                Vector3 nextPoint = origin + nextDir * gizmoLength;
                Gizmos.DrawLine(prevPoint, nextPoint);
                prevPoint = nextPoint;
            }
        }
        else if (movementMode == MovementMode.LinearPatrol)
        {
            Gizmos.color = Color.cyan;
            Vector3 start = Application.isPlaying ? _startPosition : origin;
            Gizmos.DrawLine(start, start + (Vector3)patrolOffset);
        }
    }
}