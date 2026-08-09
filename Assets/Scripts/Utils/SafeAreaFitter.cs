using UnityEngine;

namespace MythicTrineDuel.Utils
{
    /// <summary>
    /// Encolhe o RectTransform para a área segura da tela — notch do iPhone, furo de câmera
    /// e barra de gestos do Android. Reaplica quando a resolução muda (rotação, split view).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastResolution;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            var resolution = new Vector2Int(Screen.width, Screen.height);
            if (Screen.safeArea != _lastSafeArea || resolution != _lastResolution) Apply();
        }

        private void Apply()
        {
            if (_rect == null) return;

            _lastSafeArea = Screen.safeArea;
            _lastResolution = new Vector2Int(Screen.width, Screen.height);

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 min = _lastSafeArea.position;
            Vector2 max = _lastSafeArea.position + _lastSafeArea.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
