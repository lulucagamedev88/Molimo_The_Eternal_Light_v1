using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Ajusta automaticamente o RectTransform à Área Segura (Safe Area) do dispositivo e
    /// limita a largura máxima opcionalmente em monitores ultrawide 21:9 para manter o enquadramento do Preview.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class UISafeAreaController : MonoBehaviour
    {
        [Header("Limites da Área Segura")]
        [SerializeField] private bool applyScreenSafeArea = true;
        [SerializeField] private float outerMarginPixels = 0f;
        [SerializeField] private float maxCenteredWidth = 0f;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            RefreshSafeArea();
        }

        private void OnEnable()
        {
            RefreshSafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreenSize.x ||
                Screen.height != _lastScreenSize.y)
            {
                RefreshSafeArea();
            }
        }

        /// <summary>
        /// Recalcula os anchors normalizados de acordo com Screen.safeArea e margens configuradas.
        /// </summary>
        public void RefreshSafeArea()
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }
            if (_rectTransform == null) return;

            int screenW = Mathf.Max(1, Screen.width);
            int screenH = Mathf.Max(1, Screen.height);
            _lastScreenSize = new Vector2Int(screenW, screenH);

            Rect safe = applyScreenSafeArea
                ? Screen.safeArea
                : new Rect(0f, 0f, screenW, screenH);
            _lastSafeArea = safe;

            float minX = (safe.x + outerMarginPixels) / screenW;
            float minY = (safe.y + outerMarginPixels) / screenH;
            float maxX = (safe.x + safe.width - outerMarginPixels) / screenW;
            float maxY = (safe.y + safe.height - outerMarginPixels) / screenH;

            if (maxCenteredWidth > 0f && safe.width > maxCenteredWidth)
            {
                float halfWidthNorm = (maxCenteredWidth * 0.5f) / screenW;
                float center = (minX + maxX) * 0.5f;
                minX = Mathf.Max(minX, center - halfWidthNorm);
                maxX = Mathf.Min(maxX, center + halfWidthNorm);
            }

            _rectTransform.anchorMin = new Vector2(Mathf.Clamp01(minX), Mathf.Clamp01(minY));
            _rectTransform.anchorMax = new Vector2(Mathf.Clamp01(maxX), Mathf.Clamp01(maxY));
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
