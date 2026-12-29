using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador dedicado exclusivamente a transições subtis entre ecrãs de UI
    /// (Main Menu <-> Save Slots <-> Settings <-> Player Name Entry).
    /// Executa apenas Fade-Out / Fade-In silencioso (ZERO áudio, sem Transition Canvas The Veins),
    /// protegendo e restaurando o foco do EventSystem.
    /// </summary>
    public class UITransitionController : MonoBehaviour
    {
        public static UITransitionController Instance { get; private set; }

        [Header("Fade UI Silencioso")]
        [SerializeField] private float fadeOutSeconds = 0.16f;
        [SerializeField] private float fadeInSeconds = 0.18f;
        [SerializeField] private Color fadeColor = new Color(0.067f, 0.059f, 0.051f, 1f); // #110F0D
        [SerializeField] private int sortingOrder = 30000;

        private Canvas _fadeCanvas;
        private CanvasGroup _fadeGroup;
        private Image _fadeImage;
        private bool _isFading;

        public bool IsFading => _isFading;

        public static UITransitionController EnsureExists()
        {
            if (Instance != null) return Instance;
            UITransitionController existing = FindAnyObjectByType<UITransitionController>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("Molimo_UITransitionController");
            return go.AddComponent<UITransitionController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureOverlayCreated();
        }

        public Coroutine FadeBetweenUIActions(Action switchAction, GameObject focusAfter = null)
        {
            return StartCoroutine(RunUIFadeRoutine(switchAction, focusAfter));
        }

        public Coroutine FadeToSceneAsync(string sceneName)
        {
            if (_isFading || string.IsNullOrWhiteSpace(sceneName)) return null;
            return StartCoroutine(RunUISceneFadeRoutine(sceneName));
        }

        public Coroutine FadeToPreloadedSceneAsync(AsyncOperation preloadedOp, string fallbackSceneName)
        {
            if (_isFading) return null;
            return StartCoroutine(RunUIPreloadedSceneFadeRoutine(preloadedOp, fallbackSceneName));
        }

        private IEnumerator RunUIFadeRoutine(Action switchAction, GameObject focusAfter)
        {
            _isFading = true;
            EnsureOverlayCreated();
            _fadeCanvas.enabled = true;
            _fadeGroup.blocksRaycasts = true;

            yield return AnimateAlpha(0f, 1f, fadeOutSeconds);

            switchAction?.Invoke();
            yield return null;

            if (focusAfter != null && EventSystem.current != null)
            {
                MolimoUIInputController.Instance?.SetFocus(focusAfter, focusAfter);
            }

            yield return AnimateAlpha(1f, 0f, fadeInSeconds);

            _fadeGroup.blocksRaycasts = false;
            _fadeCanvas.enabled = false;
            _isFading = false;
        }

        private IEnumerator RunUIPreloadedSceneFadeRoutine(AsyncOperation preloadedOp, string fallbackSceneName)
        {
            _isFading = true;
            Time.timeScale = 1f;
            EnsureOverlayCreated();
            _fadeCanvas.enabled = true;
            _fadeGroup.blocksRaycasts = true;

            yield return AnimateAlpha(0f, 1f, fadeOutSeconds);

            if (preloadedOp != null)
            {
                preloadedOp.allowSceneActivation = true;
                while (!preloadedOp.isDone)
                {
                    yield return null;
                }
            }
            else if (!string.IsNullOrWhiteSpace(fallbackSceneName) && Application.CanStreamedLevelBeLoaded(fallbackSceneName))
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(fallbackSceneName);
                if (op != null)
                {
                    while (!op.isDone)
                    {
                        yield return null;
                    }
                }
            }
            else
            {
                Debug.LogError($"[UITransitionController] Cena '{fallbackSceneName}' não está registrada no Build Profile.");
            }

            yield return null;
            yield return AnimateAlpha(1f, 0f, fadeInSeconds);
            _fadeGroup.blocksRaycasts = false;
            _fadeCanvas.enabled = false;
            _isFading = false;
        }

        private IEnumerator RunUISceneFadeRoutine(string sceneName)
        {
            _isFading = true;
            Time.timeScale = 1f;
            EnsureOverlayCreated();
            _fadeCanvas.enabled = true;
            _fadeGroup.blocksRaycasts = true;

            // Sem som em transições de UI
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[UITransitionController] Cena '{sceneName}' não está registrada no Build Profile (File -> Build Profiles) nem em Molimo -> UI Kit v2 -> 4. Registrar Cenas no Build Profile.");
                _fadeGroup.blocksRaycasts = false;
                _fadeCanvas.enabled = false;
                _isFading = false;
                yield break;
            }

            yield return AnimateAlpha(0f, 1f, fadeOutSeconds);

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op != null)
            {
                while (!op.isDone)
                {
                    yield return null;
                }
            }

            yield return null;
            yield return AnimateAlpha(1f, 0f, fadeInSeconds);

            _fadeGroup.blocksRaycasts = false;
            _fadeCanvas.enabled = false;
            _isFading = false;
        }

        private IEnumerator AnimateAlpha(float from, float to, float duration)
        {
            if (_fadeGroup == null) yield break;
            float elapsed = 0f;
            float safeDur = Mathf.Max(0.05f, duration);
            _fadeGroup.alpha = from;

            while (elapsed < safeDur)
            {
                elapsed += Time.unscaledDeltaTime;
                _fadeGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / safeDur));
                yield return null;
            }

            _fadeGroup.alpha = to;
        }

        private void EnsureOverlayCreated()
        {
            if (_fadeCanvas != null && _fadeGroup != null) return;

            _fadeCanvas = GetComponent<Canvas>();
            if (_fadeCanvas == null) _fadeCanvas = gameObject.AddComponent<Canvas>();
            _fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _fadeCanvas.overrideSorting = true;
            _fadeCanvas.sortingOrder = sortingOrder;
            _fadeCanvas.enabled = false;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            _fadeGroup = GetComponent<CanvasGroup>();
            if (_fadeGroup == null) _fadeGroup = gameObject.AddComponent<CanvasGroup>();
            _fadeGroup.alpha = 0f;
            _fadeGroup.blocksRaycasts = false;

            Transform existingCurtain = transform.Find("UIFadeCurtain");
            if (existingCurtain == null)
            {
                GameObject curtainGo = new GameObject("UIFadeCurtain", typeof(RectTransform), typeof(Image));
                curtainGo.transform.SetParent(transform, false);
                RectTransform rt = curtainGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _fadeImage = curtainGo.GetComponent<Image>();
            }
            else
            {
                _fadeImage = existingCurtain.GetComponent<Image>();
            }

            if (_fadeImage != null)
            {
                _fadeImage.color = fadeColor;
                _fadeImage.raycastTarget = true;
            }
        }
    }
}
