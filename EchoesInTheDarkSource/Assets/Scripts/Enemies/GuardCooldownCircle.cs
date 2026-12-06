using UnityEngine;
using UnityEngine.UI;

namespace Enemies
{
    public class GuardCooldownCircle : MonoBehaviour
    {
        [Header("UI & Positioning")]
        [SerializeField] private Image ringPrefab;
        [SerializeField] private Transform headAnchor;
        [SerializeField] private Vector2 screenOffset = new Vector2(0f, 20f);
        [SerializeField] private Camera worldCamera;

        [Header("Durations & Colors")]
        [SerializeField] private float defaultStunDuration = 3f;
        [SerializeField] private float defaultDoorDuration = 2.5f;
        [SerializeField] private bool drainOverTime = true;
        [SerializeField] private Color stunColor = new Color(0.20f, 0.90f, 0.35f, 1f);
        [SerializeField] private Color doorColor = new Color(1.00f, 0.78f, 0.15f, 1f);

        [Header("Quick Play-Mode Testing")]
        [SerializeField] private bool testStun = false;
        [SerializeField] private bool testDoor = false;

        private Image _ringInstance;
        private RectTransform _ringRect;
        private float _totalDuration;
        private float _remainingTime;
        private bool _wasTestStun;
        private bool _wasTestDoor;

        private void Awake()
        {
            if (worldCamera == null)
                worldCamera = Camera.main;

            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null && ringPrefab != null)
            {
                _ringInstance = Instantiate(ringPrefab, canvas.transform);
                _ringRect = _ringInstance.rectTransform;
                _ringInstance.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_ringInstance != null)
                Destroy(_ringInstance.gameObject);
        }

        public void StartStunCooldown(float duration = -1f)
        {
            BeginCooldown(duration > 0f ? duration : defaultStunDuration, stunColor);
        }

        public void StartDoorCooldown(float duration = -1f)
        {
            BeginCooldown(duration > 0f ? duration : defaultDoorDuration, doorColor);
        }

        public void StopCooldown()
        {
            _remainingTime = 0f;
            _totalDuration = 0f;
            testStun = false;
            testDoor = false;
            SetRingVisible(false);
        }

        private void BeginCooldown(float duration, Color color)
        {
            if (_ringInstance == null || duration <= 0f)
            {
                StopCooldown();
                return;
            }

            _totalDuration = duration;
            _remainingTime = duration;
            _ringInstance.color = color;
            _ringInstance.fillAmount = drainOverTime ? 1f : 0f;
            SetRingVisible(true);
        }

        private void LateUpdate()
        {
            if (testStun && !_wasTestStun)
            {
                testDoor = false;
                StartStunCooldown(defaultStunDuration);
            }
            else if (testDoor && !_wasTestDoor)
            {
                testStun = false;
                StartDoorCooldown(defaultDoorDuration);
            }
            else if (!testStun && !testDoor && (_wasTestStun || _wasTestDoor))
            {
                StopCooldown();
            }

            _wasTestStun = testStun;
            _wasTestDoor = testDoor;

            if (_ringInstance == null || _ringRect == null || _remainingTime <= 0f || _totalDuration <= 0f)
            {
                SetRingVisible(false);
                return;
            }

            if (worldCamera == null)
                worldCamera = Camera.main;

            if (worldCamera == null)
                return;

            _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);

            Transform target = headAnchor != null ? headAnchor : transform;
            Vector3 screenPos = worldCamera.WorldToScreenPoint(target.position);

            if (screenPos.z < 0f)
            {
                SetRingVisible(false);
                return;
            }

            SetRingVisible(true);
            _ringRect.position = new Vector3(screenPos.x + screenOffset.x, screenPos.y + screenOffset.y, 0f);

            float elapsedRatio = 1f - (_remainingTime / _totalDuration);
            _ringInstance.fillAmount = drainOverTime ? (1f - elapsedRatio) : elapsedRatio;
        }

        private void SetRingVisible(bool visible)
        {
            if (_ringInstance != null && _ringInstance.gameObject.activeSelf != visible)
                _ringInstance.gameObject.SetActive(visible);
        }
    }
}