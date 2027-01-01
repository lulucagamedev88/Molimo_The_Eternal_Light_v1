using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Componente independente de transição em tela inteira ("Transition Canvas — The Veins").
    /// Reutiliza exclusivamente a textura aprovada veins_kingdom_tile.png sem criar novas texturas.
    /// Executa CloseTransition -> Estado de Cobertura Total -> OpenTransition sobre todas as UIs.
    /// </summary>
    public class MolimoTransitionCanvasController : MonoBehaviour
    {
        [Header("Canvas Overlay Independente")]
        [SerializeField] private Canvas transitionCanvas;
        [SerializeField] private int overlaySortingOrder = 32000;
        [SerializeField] private bool persistAcrossScenes = true;

        [Header("Camadas Visuais (Reutiliza veins_kingdom_tile.png)")]
        [SerializeField] private Image darkCurtainImage;
        [SerializeField] private RawImage primaryVeinsLayer;
        [SerializeField] private RawImage secondaryDensityLayer;
        [SerializeField] private Texture2D approvedVeinsTexture;
        [SerializeField] private CanvasGroup raycastBlockerGroup;

        [Header("Configuração da Transição")]
        [SerializeField] private MolimoTransitionSettings settings = new MolimoTransitionSettings();

        private TransitionPhase _phase = TransitionPhase.IdleOpen;
        private float _progress; // 0 = aberta, 1 = cobertura total
        private Coroutine _activeRoutine;

        public TransitionPhase Phase => _phase;
        public float Progress => _progress;
        public bool IsFullyCovered => _phase == TransitionPhase.ClosedHold && _progress >= 0.999f;
        public bool IsClosed => _phase == TransitionPhase.ClosedHold || _progress >= 0.999f;

        public event Action OnCloseCompleted;
        public event Action OnOpenCompleted;

        private void Awake()
        {
            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            ConfigureCanvas();
            ConfigureVeinsTexture();
            ApplyVisualProgress(0f);
            _phase = TransitionPhase.IdleOpen;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
            {
                UpdateUvTiling();
            }
        }

        public void ApplySettings(MolimoTransitionSettings newSettings)
        {
            if (newSettings == null) return;
            settings = newSettings;
            ApplyVisualProgress(_progress);
        }

        public Coroutine CloseTransition(Action onClosed = null)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(RunCloseRoutine(onClosed));
            return _activeRoutine;
        }

        public Coroutine OpenTransition(Action onOpened = null)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(RunOpenRoutine(onOpened));
            return _activeRoutine;
        }

        /// <summary>
        /// Sequência completa: Cena Atual -> Fechar -> Cobertura Total (aguarda preparação) -> Abrir -> Nova Cena.
        /// </summary>
        public Coroutine PlayFullTransition(Func<IEnumerator> prepareNextSceneRoutine, float minimumHoldSeconds = 0.25f)
        {
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(RunFullTransitionRoutine(prepareNextSceneRoutine, minimumHoldSeconds));
            return _activeRoutine;
        }

        private IEnumerator RunCloseRoutine(Action onClosed)
        {
            _phase = TransitionPhase.Closing;
            SetBlockingInput(true);

            float elapsed = _progress * settings.durationSeconds;
            while (elapsed < settings.durationSeconds)
            {
                elapsed += Time.unscaledDeltaTime * settings.propagationSpeed;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, settings.durationSeconds));
                ApplyVisualProgress(t);
                yield return null;
            }

            ApplyVisualProgress(1f);
            _phase = TransitionPhase.ClosedHold;
            OnCloseCompleted?.Invoke();
            onClosed?.Invoke();
            _activeRoutine = null;
        }

        private IEnumerator RunOpenRoutine(Action onOpened)
        {
            _phase = TransitionPhase.Opening;
            SetBlockingInput(true);

            if (_progress <= 0.001f)
            {
                ApplyVisualProgress(1f);
            }

            float elapsed = (1f - _progress) * settings.durationSeconds;
            while (elapsed < settings.durationSeconds)
            {
                elapsed += Time.unscaledDeltaTime * settings.propagationSpeed;
                float t = 1f - Mathf.Clamp01(elapsed / Mathf.Max(0.05f, settings.durationSeconds));
                ApplyVisualProgress(t);
                yield return null;
            }

            ApplyVisualProgress(0f);
            SetBlockingInput(false);
            _phase = TransitionPhase.IdleOpen;
            OnOpenCompleted?.Invoke();
            onOpened?.Invoke();
            _activeRoutine = null;
        }

        private IEnumerator RunFullTransitionRoutine(Func<IEnumerator> prepareNextSceneRoutine, float minimumHoldSeconds)
        {
            yield return RunCloseRoutine(null);

            float holdStart = Time.unscaledTime;
            if (prepareNextSceneRoutine != null)
            {
                yield return StartCoroutine(prepareNextSceneRoutine());
            }

            float remainingHold = minimumHoldSeconds - (Time.unscaledTime - holdStart);
            if (remainingHold > 0f)
            {
                yield return new WaitForSecondsRealtime(remainingHold);
            }

            yield return RunOpenRoutine(null);
        }

        private void ApplyVisualProgress(float normalized01)
        {
            _progress = Mathf.Clamp01(normalized01);

            if (transitionCanvas != null)
            {
                transitionCanvas.enabled = _progress > 0.001f;
            }

            // Fundo escuro cresce progressivamente mantendo cobertura total a 100%
            if (darkCurtainImage != null)
            {
                Color bg = settings.backgroundColor;
                float bgCurve = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_progress - 0.12f) / 0.78f));
                bg.a = _progress >= 0.999f ? 1f : bgCurve;
                darkCurtainImage.color = bg;
            }

            // Camada primária de The Veins surge nas extremidades e densifica até cobertura total
            if (primaryVeinsLayer != null)
            {
                Color veinCol = settings.goldColor;
                float veinCurve = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_progress / 0.65f));
                veinCol.a = veinCurve * settings.veinsOpacity * settings.contrastIntensity;
                primaryVeinsLayer.color = veinCol;
            }

            // Segunda camada de ramificação (mesma textura com deslocamento) densifica entre 40% e 100%
            if (secondaryDensityLayer != null)
            {
                Color secCol = Color.Lerp(settings.goldColor, MolimoPalette.ChampagneGold, 0.35f);
                float secCurve = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_progress - 0.35f) / 0.65f));
                secCol.a = secCurve * settings.veinsOpacity * 0.65f * settings.contrastIntensity;
                secondaryDensityLayer.color = secCol;
            }

            UpdateUvTiling();
        }

        private void ConfigureCanvas()
        {
            if (transitionCanvas == null) transitionCanvas = GetComponent<Canvas>();
            if (transitionCanvas != null)
            {
                transitionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                transitionCanvas.overrideSorting = true;
                transitionCanvas.sortingOrder = overlaySortingOrder;
            }
        }

        private void ConfigureVeinsTexture()
        {
            if (approvedVeinsTexture == null) return;
            approvedVeinsTexture.filterMode = FilterMode.Bilinear;
            approvedVeinsTexture.wrapMode = TextureWrapMode.Repeat;

            if (primaryVeinsLayer != null) primaryVeinsLayer.texture = approvedVeinsTexture;
            if (secondaryDensityLayer != null) secondaryDensityLayer.texture = approvedVeinsTexture;
        }

        private void UpdateUvTiling()
        {
            if (approvedVeinsTexture == null) return;
            float pixelDensity = 4f * Mathf.Max(0.25f, settings.textureScale);

            ApplyRawUv(primaryVeinsLayer, Vector2.zero, pixelDensity);
            ApplyRawUv(secondaryDensityLayer, new Vector2(84f, 52f), pixelDensity);
        }

        private void ApplyRawUv(RawImage img, Vector2 offsetPx, float pixelDensity)
        {
            if (img == null || approvedVeinsTexture == null) return;
            Rect r = img.rectTransform.rect;
            float w = Mathf.Max(0.1f, r.width / (approvedVeinsTexture.width * pixelDensity));
            float h = Mathf.Max(0.1f, r.height / (approvedVeinsTexture.height * pixelDensity));
            img.uvRect = new Rect(
                offsetPx.x / approvedVeinsTexture.width,
                offsetPx.y / approvedVeinsTexture.height,
                w,
                h
            );
        }

        private void SetBlockingInput(bool block)
        {
            if (raycastBlockerGroup == null) return;
            raycastBlockerGroup.blocksRaycasts = block;
            raycastBlockerGroup.interactable = block;
        }
    }
}
