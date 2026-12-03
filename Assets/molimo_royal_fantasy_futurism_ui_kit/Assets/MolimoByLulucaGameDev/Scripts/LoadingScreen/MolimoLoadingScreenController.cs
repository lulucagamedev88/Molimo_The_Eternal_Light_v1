using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador visual da Loading Screen oficial de MOLIMO — A Luz Eterna.
    /// Executa carregamento assíncrono via SceneManager.LoadSceneAsync em Unity 6.5.
    /// </summary>
    public class MolimoLoadingScreenController : MonoBehaviour
    {
        [Header("Barra de Carregamento (Ouro Champanhe)")]
        [SerializeField] private List<Image> segments = new List<Image>();
        [SerializeField] private Sprite champagneSegmentSprite;
        [SerializeField] private Sprite emptySegmentSprite;
        [SerializeField] private Image smoothFillOverlay;

        [Header("Indicadores Textuais")]
        [SerializeField] private TMP_Text percentageText;
        [SerializeField] private TMP_Text loadingIndicatorText;
        [SerializeField] private GameObject completionPromptObject;

        [Header("Gameplay Tip (Opcional)")]
        [SerializeField] private GameObject tipContainer;
        [SerializeField] private TMP_Text tipText;
        [SerializeField] private string defaultTip = "Explore o reino e descubra os segredos esquecidos.";
        [SerializeField] private bool showTip = true;

        [Header("Carregamento Assíncrono (Unity 6.5)")]
        [SerializeField] private bool autoLoadPendingFromSession = true;
        [SerializeField] private string fallbackTargetScene = "GameplayUI";
        [SerializeField] [Min(0.4f)] private float minimumDisplaySeconds = 1.25f;

        [Header("Animação Discreta")]
        [SerializeField] private float dotIntervalSeconds = 0.45f;

        private float _progress;
        private Coroutine _dotsRoutine;
        private Coroutine _loadRoutine;

        public float Progress => _progress;
        public bool IsCompleted => _progress >= 0.999f;

        private void Awake()
        {
            SetTipVisible(showTip);
            SetTipText(defaultTip);
            SetProgress(0f);
        }

        private void Start()
        {
            if (autoLoadPendingFromSession)
            {
                string targetScene = fallbackTargetScene;
                if (GameSessionManager.Instance != null)
                {
                    targetScene = GameSessionManager.Instance.ConsumePendingTargetScene();
                    string customTip = GameSessionManager.Instance.ConsumePendingLoadingTip();
                    if (!string.IsNullOrWhiteSpace(customTip))
                    {
                        SetTipText(customTip);
                    }
                }

                if (!string.IsNullOrWhiteSpace(targetScene))
                {
                    BeginAsyncSceneLoad(targetScene);
                }
            }
        }

        private void OnEnable()
        {
            if (_dotsRoutine != null) StopCoroutine(_dotsRoutine);
            _dotsRoutine = StartCoroutine(AnimateLoadingDots());
        }

        private void OnDisable()
        {
            if (_dotsRoutine != null)
            {
                StopCoroutine(_dotsRoutine);
                _dotsRoutine = null;
            }
        }

        public void BeginAsyncSceneLoad(string targetSceneName)
        {
            if (string.IsNullOrWhiteSpace(targetSceneName)) return;
            if (_loadRoutine != null) StopCoroutine(_loadRoutine);
            _loadRoutine = StartCoroutine(LoadSceneAsyncRoutine(targetSceneName));
        }

        private IEnumerator LoadSceneAsyncRoutine(string targetSceneName)
        {
            UIAudioManager.Instance?.Play(UISoundId.UI_Loading_Start);
            SetProgress(0f);

            AsyncOperation op = SceneManager.LoadSceneAsync(targetSceneName);
            if (op == null)
            {
                SetProgress(1f);
                yield break;
            }

            op.allowSceneActivation = false;
            float elapsed = 0f;

            while (op.progress < 0.9f || elapsed < minimumDisplaySeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float loadNorm = Mathf.Clamp01(op.progress / 0.9f);
                float timeNorm = Mathf.Clamp01(elapsed / minimumDisplaySeconds);
                SetProgress(Mathf.Min(loadNorm, timeNorm));
                yield return null;
            }

            SetProgress(1f);
            UIAudioManager.Instance?.Play(UISoundId.UI_Loading_Complete);
            yield return new WaitForSecondsRealtime(0.25f);

            MolimoTransitionCanvasController transition = GameSessionManager.Instance != null
                ? GameSessionManager.Instance.GetTransitionCanvas()
                : FindFirstObjectByType<MolimoTransitionCanvasController>();

            if (transition != null)
            {
                UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Close_Start);
                yield return transition.CloseTransition();
                UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Close_Complete);
            }

            op.allowSceneActivation = true;
            while (!op.isDone)
            {
                yield return null;
            }

            yield return null;

            if (transition != null)
            {
                UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Open_Start);
                yield return transition.OpenTransition();
                UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Open_Complete);
            }

            _loadRoutine = null;
        }

        /// <summary>
        /// Atualiza o progresso visual entre 0 e 1 (ex.: AsyncOperation.progress / 0.9f).
        /// </summary>
        public void SetProgress(float normalized01)
        {
            _progress = Mathf.Clamp01(normalized01);
            int percent = Mathf.RoundToInt(_progress * 100f);

            if (percentageText != null)
            {
                percentageText.text = $"{percent}%";
                percentageText.color = IsCompleted ? MolimoPalette.RoyalIvory : MolimoPalette.ChampagneGold;
            }

            if (smoothFillOverlay != null)
            {
                smoothFillOverlay.fillAmount = _progress;
            }

            if (segments != null && segments.Count > 0)
            {
                int filled = Mathf.RoundToInt(_progress * segments.Count);
                for (int i = 0; i < segments.Count; i++)
                {
                    if (segments[i] == null) continue;
                    segments[i].sprite = i < filled ? champagneSegmentSprite : emptySegmentSprite;
                    segments[i].color = Color.white;
                }
            }

            if (completionPromptObject != null)
            {
                completionPromptObject.SetActive(IsCompleted);
            }

            if (IsCompleted && loadingIndicatorText != null)
            {
                loadingIndicatorText.text = "CARREGAMENTO CONCLUÍDO";
                loadingIndicatorText.color = MolimoPalette.RoyalIvory;
            }
        }

        public void SetTipText(string tip)
        {
            if (tipText != null)
            {
                tipText.text = string.IsNullOrWhiteSpace(tip) ? defaultTip : tip;
            }
        }

        public void SetTipVisible(bool visible)
        {
            showTip = visible;
            if (tipContainer != null)
            {
                tipContainer.SetActive(visible);
            }
        }

        private IEnumerator AnimateLoadingDots()
        {
            int step = 0;
            while (true)
            {
                if (!IsCompleted && loadingIndicatorText != null)
                {
                    string dots = new string('.', step % 4);
                    loadingIndicatorText.text = $"LOADING{dots}";
                    loadingIndicatorText.color = MolimoPalette.ChampagneGold;
                    step++;
                }
                yield return new WaitForSecondsRealtime(dotIntervalSeconds);
            }
        }
    }
}
