using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Configura e preserva as proporções exatas do Canvas para ecrãs 16:9, 16:10 e 21:9 Ultrawide
    /// sem distorcer os elementos Pixel Art do Preview de MOLIMO.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasScaler))]
    public class UIResolutionManager : MonoBehaviour
    {
        [Header("Configuração Oficial de Referência")]
        [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
        [SerializeField] [Range(0f, 1f)] private float standardMatchWidthOrHeight = 0.5f;
        [SerializeField] [Range(0f, 1f)] private float ultrawideMatchWidthOrHeight = 1.0f;
        [SerializeField] private float ultrawideAspectThreshold = 2.0f;
        [SerializeField] private float referencePixelsPerUnit = 64f;

        [Header("Configuração Opcional Partilhada")]
        [SerializeField] private MolimoUIConfigSO uiConfig;

        private CanvasScaler _scaler;
        private int _lastWidth;
        private int _lastHeight;

        private void Awake()
        {
            ApplyResolutionSettings();
        }

        private void OnEnable()
        {
            ApplyResolutionSettings();
        }

        private void Update()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight)
            {
                ApplyResolutionSettings();
            }
        }

        /// <summary>
        /// Aplica a escala de Canvas adequada ao rácio de aspeto atual (16:9 ou 21:9).
        /// Em 21:9 trava o match em altura (1.0) para expandir o fundo lateralmente sem esticar a UI.
        /// </summary>
        public void ApplyResolutionSettings()
        {
            if (_scaler == null)
            {
                _scaler = GetComponent<CanvasScaler>();
            }
            if (_scaler == null) return;

            if (uiConfig != null)
            {
                referenceResolution = uiConfig.ReferenceResolution;
                standardMatchWidthOrHeight = uiConfig.CanvasMatchWidthOrHeight;
                referencePixelsPerUnit = uiConfig.ReferencePixelsPerUnit;
            }

            _lastWidth = Screen.width;
            _lastHeight = Mathf.Max(1, Screen.height);
            float aspect = (float)_lastWidth / _lastHeight;

            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = referenceResolution;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.matchWidthOrHeight = aspect >= ultrawideAspectThreshold
                ? ultrawideMatchWidthOrHeight
                : standardMatchWidthOrHeight;
            _scaler.referencePixelsPerUnit = referencePixelsPerUnit;
        }
    }
}
