using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class MinimapFogOfWar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Camera minimapCamera;

    [Header("World Bounds (Match Your Level Size)")]
    [SerializeField] private Vector2 worldMin = new(-25f, -25f);
    [SerializeField] private Vector2 worldMax = new(25f, 25f);

    [Header("Fog Settings")]
    [SerializeField] private int textureResolution = 128;
    [SerializeField] private float revealRadius = 6f;
    [Range(0, 255)]
    [SerializeField] private byte shroudAlpha = 150; // Alpha for previously explored areas (0 = permanent clear)

    private RawImage _fogImage;
    private Texture2D _fogTexture;
    private Color32[] _pixels;
    private bool[] _explored;
    private Vector2 _lastRevealPos = new(float.MaxValue, float.MaxValue);

    private void Awake()
    {
        _fogImage = GetComponent<RawImage>();

        _fogTexture = new Texture2D(textureResolution, textureResolution, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        int totalPixels = textureResolution * textureResolution;
        _pixels = new Color32[totalPixels];
        _explored = new bool[totalPixels];

        Color32 unexplored = new(0, 0, 0, 255);
        for (int i = 0; i < totalPixels; i++)
            _pixels[i] = unexplored;

        _fogTexture.SetPixels32(_pixels);
        _fogTexture.Apply(false);
        _fogImage.texture = _fogTexture;
    }

    private void LateUpdate()
    {
        if (player == null || minimapCamera == null)
            return;

        // 1. Keep MinimapCamera centered on the player
        Vector3 camPos = minimapCamera.transform.position;
        camPos.x = player.position.x;
        camPos.y = player.position.y;
        minimapCamera.transform.position = camPos;

        // 2. Sync Fog RawImage UV rect with the camera's world viewport
        Vector2 worldSize = worldMax - worldMin;
        float camHeight = minimapCamera.orthographicSize * 2f;
        float camWidth = camHeight * minimapCamera.aspect;
        Vector2 camBottomLeft = (Vector2)camPos - new Vector2(camWidth, camHeight) * 0.5f;

        _fogImage.uvRect = new Rect(
            (camBottomLeft.x - worldMin.x) / worldSize.x,
            (camBottomLeft.y - worldMin.y) / worldSize.y,
            camWidth / worldSize.x,
            camHeight / worldSize.y
        );

        // 3. Only recalculate fog pixels when the player moves meaningfully
        if (((Vector2)player.position - _lastRevealPos).sqrMagnitude > 0.04f)
        {
            _lastRevealPos = player.position;
            UpdateFog(worldSize);
        }
    }

    private void UpdateFog(Vector2 worldSize)
    {
        // Dim previously explored areas back to shroud alpha
        for (int i = 0; i < _pixels.Length; i++)
        {
            if (_explored[i])
                _pixels[i].a = shroudAlpha;
        }

        Vector2 normalizedPos = ((Vector2)player.position - worldMin) / worldSize;
        float centerX = normalizedPos.x * (textureResolution - 1);
        float centerY = normalizedPos.y * (textureResolution - 1);

        float radiusX = (revealRadius / worldSize.x) * textureResolution;
        float radiusY = (revealRadius / worldSize.y) * textureResolution;

        int minX = Mathf.Max(1, Mathf.FloorToInt(centerX - radiusX));
        int maxX = Mathf.Min(textureResolution - 2, Mathf.CeilToInt(centerX + radiusX));
        int minY = Mathf.Max(1, Mathf.FloorToInt(centerY - radiusY));
        int maxY = Mathf.Min(textureResolution - 2, Mathf.CeilToInt(centerY + radiusY));

        for (int y = minY; y <= maxY; y++)
        {
            float dy = (y - centerY) / radiusY;
            for (int x = minX; x <= maxX; x++)
            {
                float dx = (x - centerX) / radiusX;
                float distSq = dx * dx + dy * dy;

                if (distSq <= 1f)
                {
                    int index = y * textureResolution + x;
                    _explored[index] = true;

                    // Soft edge feathering on the outer 25% of the vision circle
                    float edgeFactor = Mathf.InverseLerp(0.75f, 1f, Mathf.Sqrt(distSq));
                    byte targetAlpha = (byte)(shroudAlpha * edgeFactor);
                    if (targetAlpha < _pixels[index].a)
                        _pixels[index].a = targetAlpha;
                }
            }
        }

        _fogTexture.SetPixels32(_pixels);
        _fogTexture.Apply(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 center = (Vector3)(worldMin + worldMax) * 0.5f;
        Vector3 size = (Vector3)(worldMax - worldMin);
        Gizmos.DrawWireCube(center, size);
    }
}