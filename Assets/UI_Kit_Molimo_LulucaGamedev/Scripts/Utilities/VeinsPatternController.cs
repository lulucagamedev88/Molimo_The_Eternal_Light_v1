using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Componente reutilizável para "As Veias do Reino" (The Veins of the Kingdom).
    /// Renderiza o padrão geométrico dourado nos fundos escuros sem afetar a leitura funcional.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RawImage))]
    public class VeinsPatternController : MonoBehaviour
    {
        [Header("Recurso & Aparência")]
        [SerializeField] private Texture2D veinsTexture;
        [SerializeField] private Color veinsTint = new Color(1f, 1f, 1f, 1f);
        [SerializeField] [Range(0.03f, 0.20f)] private float opacity = 0.08f;

        [Header("Escala & Repetição")]
        [SerializeField] [Min(0.25f)] private float patternScale = 1f;
        [SerializeField] private bool enableTiling = true;
        [SerializeField] private Vector2 tileOffset = Vector2.zero;

        [Header("Estado & Ordem de Renderização")]
        [SerializeField] private bool patternActive = true;
        [SerializeField] private bool forceBehindSiblings = true;
        [SerializeField] private bool useCanvasSortingOrder = false;
        [SerializeField] private int sortingOrderOffset = -1;

        private RawImage _rawImage;
        private RectTransform _rectTransform;
        private Canvas _optionalCanvas;

        private void Awake()
        {
            CacheComponents();
            ApplyPatternSettings();
        }

        private void OnEnable()
        {
            CacheComponents();
            ApplyPatternSettings();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
            {
                UpdateUvTiling();
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            CacheComponents();
            // SetAsFirstSibling (dentro de ApplyPatternSettings) usa SendMessage, que não
            // pode correr durante OnValidate — adia a aplicação para depois do tick do Editor.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null) ApplyPatternSettings();
            };
        }
#endif

        public void SetPatternActive(bool active)
        {
            patternActive = active;
            ApplyPatternSettings();
        }

        public void SetOpacity(float newOpacity)
        {
            opacity = Mathf.Clamp(newOpacity, 0.03f, 0.20f);
            ApplyPatternSettings();
        }

        public void SetScale(float newScale)
        {
            patternScale = Mathf.Max(0.25f, newScale);
            UpdateUvTiling();
        }

        public void SetTexture(Texture2D texture)
        {
            veinsTexture = texture;
            ApplyPatternSettings();
        }

        public void SetTileOffset(Vector2 offset)
        {
            tileOffset = offset;
            UpdateUvTiling();
        }

        public void ApplyPatternSettings()
        {
            CacheComponents();
            if (_rawImage == null) return;

            _rawImage.enabled = patternActive;
            _rawImage.raycastTarget = false;

            if (veinsTexture != null)
            {
                if (veinsTexture.filterMode != FilterMode.Point)
                {
                    veinsTexture.filterMode = FilterMode.Point;
                }
                if (enableTiling && veinsTexture.wrapMode != TextureWrapMode.Repeat)
                {
                    veinsTexture.wrapMode = TextureWrapMode.Repeat;
                }
                _rawImage.texture = veinsTexture;
            }

            Color finalColor = veinsTint;
            finalColor.a = patternActive ? opacity : 0f;
            _rawImage.color = finalColor;

            if (forceBehindSiblings && transform.parent != null)
            {
                transform.SetAsFirstSibling();
            }

            ApplySortingOrder();
            UpdateUvTiling();
        }

        private void UpdateUvTiling()
        {
            if (_rawImage == null || _rectTransform == null || veinsTexture == null)
            {
                return;
            }

            if (!enableTiling)
            {
                _rawImage.uvRect = new Rect(tileOffset.x, tileOffset.y, 1f, 1f);
                return;
            }

            Rect rect = _rectTransform.rect;
            float pixelDensity = 4f * patternScale; // 1 pixel de textura = 4 unidades base em 1920x1080
            float tileW = Mathf.Max(0.1f, rect.width / (veinsTexture.width * pixelDensity));
            float tileH = Mathf.Max(0.1f, rect.height / (veinsTexture.height * pixelDensity));

            _rawImage.uvRect = new Rect(
                tileOffset.x / veinsTexture.width,
                tileOffset.y / veinsTexture.height,
                tileW,
                tileH
            );
        }

        private void ApplySortingOrder()
        {
            if (!useCanvasSortingOrder)
            {
                return;
            }

            if (_optionalCanvas == null)
            {
                _optionalCanvas = GetComponent<Canvas>();
                if (_optionalCanvas == null)
                {
                    _optionalCanvas = gameObject.AddComponent<Canvas>();
                }
            }

            _optionalCanvas.overrideSorting = true;
            Canvas parentCanvas = transform.parent != null ? transform.parent.GetComponentInParent<Canvas>() : null;
            int baseOrder = parentCanvas != null ? parentCanvas.sortingOrder : 0;
            _optionalCanvas.sortingOrder = baseOrder + sortingOrderOffset;
        }

        private void CacheComponents()
        {
            if (_rawImage == null) _rawImage = GetComponent<RawImage>();
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
        }
    }
}
