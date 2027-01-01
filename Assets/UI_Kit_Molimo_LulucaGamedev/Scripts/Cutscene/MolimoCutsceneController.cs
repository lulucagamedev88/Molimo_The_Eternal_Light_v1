using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador oficial do Sistema de Cutscene de MOLIMO — A Luz Eterna.
    /// Substitui a Loading Screen no fluxo NEW GAME -> PlayerRegistration -> Cutscene -> GameplayUI.
    /// Suporta VideoClip (VideoPlayer + RawImage) ou Sequência de Imagens substituível,
    /// áudio próprio da cutscene, legendas configuráveis, botão Skip (Gamepad/Teclado/Rato),
    /// pré-carregamento silencioso em background (sem barra de loading) e transições via The Veins.
    /// </summary>
    public class MolimoCutsceneController : MonoBehaviour
    {
        [Header("Dados da Cutscene (Substituível)")]
        [SerializeField] private MolimoCutsceneDataSO cutsceneData;
        [SerializeField] private bool autoPlayOnStart = true;

        [Header("Renderização (Vídeo ou Sequência de Imagens)")]
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private RawImage videoOutput;
        [SerializeField] private Image slideOutput;
        [SerializeField] private AspectRatioFitter mediaAspectFitter;

        [Header("Áudio Próprio da Cutscene")]
        [SerializeField] private AudioSource cutsceneAudioSource;

        [Header("Legendas Configuráveis")]
        [SerializeField] private GameObject subtitleContainer;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private Toggle subtitlesToggle;
        [SerializeField] private bool subtitlesEnabled = true;

        [Header("Skip (Gamepad / Teclado / Rato)")]
        [SerializeField] private Button skipButton;
        [SerializeField] private TMP_Text skipButtonLabel;

        [Header("Destino & Pré-carregamento Silencioso")]
        [SerializeField] private string fallbackGameplayScene = "GameplayHUD";

        private AsyncOperation _backgroundPreloadOp;
        private RenderTexture _videoRenderTexture;
        private Coroutine _playbackRoutine;
        private float _elapsedWatchSeconds;
        private bool _skipRequested;
        private bool _finishing;

        public bool IsPlaying { get; private set; }
        public bool SubtitlesEnabled => subtitlesEnabled;

        private void Awake()
        {
            if (cutsceneData != null)
            {
                subtitlesEnabled = cutsceneData.SubtitlesEnabledByDefault;
                if (!string.IsNullOrWhiteSpace(cutsceneData.FallbackGameplayScene))
                {
                    fallbackGameplayScene = cutsceneData.FallbackGameplayScene;
                }
            }

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(RequestSkip);
                if (cutsceneData != null && !cutsceneData.AllowSkip)
                {
                    skipButton.gameObject.SetActive(false);
                }
            }

            if (subtitlesToggle != null)
            {
                subtitlesToggle.SetIsOnWithoutNotify(subtitlesEnabled);
                subtitlesToggle.onValueChanged.AddListener(SetSubtitlesEnabled);
            }

            ApplySubtitleState(string.Empty);
        }

        private void OnEnable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUICancelPressed += HandleCancelSkip;
            }
        }

        private void OnDisable()
        {
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUICancelPressed -= HandleCancelSkip;
            }
        }

        private void OnDestroy()
        {
            if (_videoRenderTexture != null)
            {
                if (videoPlayer != null && videoPlayer.targetTexture == _videoRenderTexture)
                {
                    videoPlayer.targetTexture = null;
                }
                _videoRenderTexture.Release();
                Destroy(_videoRenderTexture);
                _videoRenderTexture = null;
            }
        }

        private void Start()
        {
            if (skipButton != null && skipButton.gameObject.activeInHierarchy)
            {
                MolimoUIInputController.Instance?.SetFocus(skipButton.gameObject, gameObject);
            }

            if (autoPlayOnStart)
            {
                BeginCutsceneFlow();
            }
        }

        public void BeginCutsceneFlow()
        {
            if (_playbackRoutine != null) StopCoroutine(_playbackRoutine);
            _playbackRoutine = StartCoroutine(RunCutsceneRoutine());
        }

        public void RequestSkip()
        {
            if (_finishing) return;
            bool allowSkip = cutsceneData == null || cutsceneData.AllowSkip;
            if (!allowSkip) return;

            _skipRequested = true;
            UIAudioManager.Instance?.PlayExit();

            // Se a coroutine de reprodução não estiver ativa por qualquer motivo, avança diretamente para GameplayHUD
            if (!IsPlaying)
            {
                StartCoroutine(CompleteAndEnterGameplayRoutine(ResolveTargetGameplayScene(), false));
            }
        }

        public void SetSubtitlesEnabled(bool enabled)
        {
            subtitlesEnabled = enabled;
            if (subtitlesToggle != null)
            {
                subtitlesToggle.SetIsOnWithoutNotify(enabled);
            }
            if (!enabled && subtitleContainer != null)
            {
                subtitleContainer.SetActive(false);
            }
        }

        private void HandleCancelSkip()
        {
            RequestSkip();
        }

        private IEnumerator RunCutsceneRoutine()
        {
            IsPlaying = true;
            _skipRequested = false;
            _finishing = false;
            _elapsedWatchSeconds = 0f;

            string targetScene = ResolveTargetGameplayScene();
            StartSilentBackgroundPreload(targetScene);

            // Transição de entrada sem The Veins (conforme solicitado)
            bool useVeins = false;
            if (LevelTransitionController.Instance != null)
            {
                MolimoTransitionCanvasController veins = LevelTransitionController.Instance.GetTransitionCanvas();
                if (veins != null && veins.IsClosed)
                {
                    yield return veins.OpenTransition();
                }
            }

            StartCutsceneAudio();

            bool useVideo = cutsceneData != null
                            && cutsceneData.PreferredMode == CutsceneDisplayMode.VideoClip
                            && cutsceneData.VideoClip != null
                            && videoPlayer != null;

            if (useVideo)
            {
                yield return PlayVideoCutsceneRoutine(cutsceneData.VideoClip);
            }
            else
            {
                yield return PlayImageSequenceRoutine();
            }

            yield return CompleteAndEnterGameplayRoutine(targetScene, useVeins);
        }

        private IEnumerator PlayVideoCutsceneRoutine(VideoClip clip)
        {
            if (slideOutput != null) slideOutput.gameObject.SetActive(false);
            if (videoOutput != null) videoOutput.gameObject.SetActive(true);

            int width = Mathf.Max(640, (int)clip.width);
            int height = Mathf.Max(360, (int)clip.height);
            _videoRenderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = _videoRenderTexture;
            if (videoOutput != null)
            {
                videoOutput.texture = _videoRenderTexture;
                videoOutput.color = Color.white;
            }
            if (mediaAspectFitter != null && height > 0)
            {
                mediaAspectFitter.aspectRatio = (float)width / height;
            }

            videoPlayer.clip = clip;
            videoPlayer.Prepare();
            while (!videoPlayer.isPrepared && !_skipRequested)
            {
                _elapsedWatchSeconds += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!_skipRequested)
            {
                videoPlayer.Play();
                double duration = clip.length > 0.1d ? clip.length : 12d;

                while (!_skipRequested && videoPlayer.isPlaying)
                {
                    _elapsedWatchSeconds += Time.unscaledDeltaTime;
                    UpdateVideoSubtitle((float)videoPlayer.time);
                    if (_elapsedWatchSeconds >= duration + 0.25d) break;
                    yield return null;
                }
            }

            videoPlayer.Stop();
        }

        private IEnumerator PlayImageSequenceRoutine()
        {
            if (videoOutput != null) videoOutput.gameObject.SetActive(false);
            if (slideOutput != null) slideOutput.gameObject.SetActive(true);

            IReadOnlyList<CutsceneSlideCue> slides = cutsceneData != null ? cutsceneData.ImageSequence : null;
            if (slides == null || slides.Count == 0)
            {
                // Fallback elegante mínimo caso nenhum slide tenha sido preenchido no Inspector
                ApplySubtitleState("Onde o sol antigo tombou, apenas as veias de ouro ainda recordam o juramento.");
                while (!_skipRequested && _elapsedWatchSeconds < 3.5f)
                {
                    _elapsedWatchSeconds += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield break;
            }

            for (int i = 0; i < slides.Count; i++)
            {
                if (_skipRequested) break;
                CutsceneSlideCue cue = slides[i];
                if (slideOutput != null && cue.slideSprite != null)
                {
                    slideOutput.sprite = cue.slideSprite;
                    slideOutput.color = Color.white;
                    if (mediaAspectFitter != null && cue.slideSprite.rect.height > 0f)
                    {
                        mediaAspectFitter.aspectRatio = cue.slideSprite.rect.width / cue.slideSprite.rect.height;
                    }
                }

                ApplySubtitleState(cue.subtitleText);

                float cueElapsed = 0f;
                float cueDuration = Mathf.Max(0.5f, cue.durationSeconds);
                while (!_skipRequested && cueElapsed < cueDuration)
                {
                    float dt = Time.unscaledDeltaTime;
                    cueElapsed += dt;
                    _elapsedWatchSeconds += dt;
                    yield return null;
                }
            }
        }

        private IEnumerator CompleteAndEnterGameplayRoutine(string targetScene, bool useVeins)
        {
            _finishing = true;
            IsPlaying = false;
            ApplySubtitleState(string.Empty);

            if (skipButton != null)
            {
                skipButton.interactable = false;
            }

            yield return FadeOutCutsceneAudioRoutine(_skipRequested ? 0.12f : 0.35f);

            // Transição limpa e imediata via UITransitionController (DontDestroyOnLoad) para garantir ida a GameplayHUD
            UITransitionController uiFade = UITransitionController.EnsureExists();
            if (_backgroundPreloadOp != null)
            {
                uiFade.FadeToPreloadedSceneAsync(_backgroundPreloadOp, targetScene);
                yield break;
            }

            if (Application.CanStreamedLevelBeLoaded(targetScene))
            {
                uiFade.FadeToSceneAsync(targetScene);
            }
            else
            {
                Debug.LogError($"[MolimoCutsceneController] Cena '{targetScene}' não está registrada no Build Profile. Use Molimo -> UI Kit v2 -> 4. Registrar Cenas no Build Profile.");
                _finishing = false;
                if (skipButton != null) skipButton.interactable = true;
            }
        }

        private void StartSilentBackgroundPreload(string targetScene)
        {
            if (string.IsNullOrWhiteSpace(targetScene) || !Application.CanStreamedLevelBeLoaded(targetScene)) return;
            _backgroundPreloadOp = SceneManager.LoadSceneAsync(targetScene);
            if (_backgroundPreloadOp != null)
            {
                _backgroundPreloadOp.allowSceneActivation = false;
            }
        }

        private string ResolveTargetGameplayScene()
        {
            if (GameSessionManager.Instance != null)
            {
                return GameSessionManager.Instance.ConsumePendingTargetScene();
            }
            return string.IsNullOrWhiteSpace(fallbackGameplayScene) ? "GameplayHUD" : fallbackGameplayScene;
        }

        private void StartCutsceneAudio()
        {
            if (cutsceneAudioSource == null || cutsceneData == null || cutsceneData.CutsceneAudioClip == null)
            {
                return;
            }

            float master = SettingsManager.Instance != null ? SettingsManager.Instance.MasterVolume : 1f;
            float music = SettingsManager.Instance != null ? SettingsManager.Instance.MusicVolume : 1f;
            cutsceneAudioSource.clip = cutsceneData.CutsceneAudioClip;
            cutsceneAudioSource.volume = Mathf.Clamp01(cutsceneData.CutsceneAudioVolume * master * music);
            cutsceneAudioSource.loop = false;
            cutsceneAudioSource.Play();
        }

        private IEnumerator FadeOutCutsceneAudioRoutine(float duration)
        {
            if (cutsceneAudioSource == null || !cutsceneAudioSource.isPlaying) yield break;
            float startVol = cutsceneAudioSource.volume;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                cutsceneAudioSource.volume = Mathf.Lerp(startVol, 0f, Mathf.Clamp01(t / duration));
                yield return null;
            }
            cutsceneAudioSource.Stop();
            cutsceneAudioSource.volume = startVol;
        }

        private void UpdateVideoSubtitle(float currentSeconds)
        {
            if (cutsceneData == null || cutsceneData.VideoSubtitles == null) return;
            string activeLine = string.Empty;
            for (int i = 0; i < cutsceneData.VideoSubtitles.Count; i++)
            {
                CutsceneSubtitleCue cue = cutsceneData.VideoSubtitles[i];
                if (currentSeconds >= cue.startTimeSeconds && currentSeconds <= cue.endTimeSeconds)
                {
                    activeLine = cue.subtitleText;
                    break;
                }
            }
            ApplySubtitleState(activeLine);
        }

        private void ApplySubtitleState(string line)
        {
            bool visible = subtitlesEnabled && !string.IsNullOrWhiteSpace(line);
            if (subtitleContainer != null)
            {
                subtitleContainer.SetActive(visible);
            }
            if (subtitleText != null)
            {
                subtitleText.text = visible ? line : string.Empty;
            }
        }
    }
}
