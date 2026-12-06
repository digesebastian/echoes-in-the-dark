using UnityEngine;

namespace Minimap
{
    [RequireComponent(typeof(LineRenderer))]
    public class MinimapLaserBeam : MonoBehaviour
    {
        [SerializeField] private float minimapBeamWidth = 0.2f;

        private LineRenderer _minimapLine;
        private LineRenderer _sourceLine;

        private void Awake()
        {
            CacheReferences();
        }

        private bool CacheReferences()
        {
            if (_minimapLine == null && !TryGetComponent(out _minimapLine))
                return false;

            _minimapLine.useWorldSpace = true;

            if (_sourceLine == null)
            {
                LaserEmitter emitter = GetComponentInParent<LaserEmitter>();
                if (emitter != null)
                    emitter.TryGetComponent(out _sourceLine);
            }

            return _sourceLine != null;
        }

        private void LateUpdate()
        {
            if (!CacheReferences())
                return;

            if (!_sourceLine.enabled || !_sourceLine.gameObject.activeInHierarchy || _sourceLine.positionCount < 2)
            {
                _minimapLine.enabled = false;
                return;
            }

            _minimapLine.enabled = true;
            _minimapLine.positionCount = 2;
            _minimapLine.SetPosition(0, _sourceLine.GetPosition(0));
            _minimapLine.SetPosition(1, _sourceLine.GetPosition(1));

            // Mirror warning vs. active state for blinking lasers
            bool isWarning = _sourceLine.startColor.a < 0.9f;
            float width = isWarning ? minimapBeamWidth * 0.4f : minimapBeamWidth;
            _minimapLine.startWidth = width;
            _minimapLine.endWidth = width;
            _minimapLine.startColor = _sourceLine.startColor;
            _minimapLine.endColor = _sourceLine.endColor;
        }
    }
}