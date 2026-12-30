using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace MolimoByLulucaGameDev
{
    public enum CutsceneDisplayMode
    {
        ImageSequence = 0,
        VideoClip = 1
    }

    [Serializable]
    public class CutsceneSlideCue
    {
        public string cueId = "seq_01";
        public Sprite slideSprite;
        [Min(0.5f)] public float durationSeconds = 4.0f;
        [TextArea(2, 4)] public string subtitleText;
    }

    [Serializable]
    public class CutsceneSubtitleCue
    {
        [Min(0f)] public float startTimeSeconds = 0f;
        [Min(0.1f)] public float endTimeSeconds = 4f;
        [TextArea(2, 4)] public string subtitleText;
    }

    /// <summary>
    /// ScriptableObject de configuração da Cutscene oficial de MOLIMO.
    /// Permite substituir Vídeo ou Sequência de Imagens, faixa sonora própria e legendas
    /// sem alterar código.
    /// </summary>
    [CreateAssetMenu(fileName = "MolimoCutsceneData", menuName = "Molimo/Cutscene Data", order = 20)]
    public class MolimoCutsceneDataSO : ScriptableObject
    {
        [Header("Modo de Reprodução (Substituível)")]
        [SerializeField] private CutsceneDisplayMode preferredMode = CutsceneDisplayMode.ImageSequence;
        [SerializeField] private VideoClip videoClip;
        [SerializeField] private List<CutsceneSlideCue> imageSequence = new List<CutsceneSlideCue>();

        [Header("Áudio Próprio da Cutscene (Separado de The Veins)")]
        [SerializeField] private AudioClip cutsceneAudioClip;
        [SerializeField] [Range(0f, 1f)] private float cutsceneAudioVolume = 0.85f;

        [Header("Legendas e Prompts do Prólogo (Desligados por padrão na abertura)")]
        [SerializeField] private bool subtitlesEnabledByDefault = false;
        [SerializeField] private bool showPrologueUiPrompts = false;
        [SerializeField] private List<CutsceneSubtitleCue> videoSubtitles = new List<CutsceneSubtitleCue>();

        [Header("Controlo de Skip & Destino")]
        [SerializeField] private bool allowSkip = true;
        [SerializeField] [Min(0f)] private float minimumWatchSecondsBeforeSkip = 0.6f;
        [SerializeField] private string fallbackGameplayScene = "GameplayUI";
        [SerializeField] private bool useVeinsTransitions = true;

        public CutsceneDisplayMode PreferredMode => preferredMode;
        public VideoClip VideoClip => videoClip;
        public IReadOnlyList<CutsceneSlideCue> ImageSequence => imageSequence;
        public AudioClip CutsceneAudioClip => cutsceneAudioClip;
        public float CutsceneAudioVolume => cutsceneAudioVolume;
        public bool SubtitlesEnabledByDefault => subtitlesEnabledByDefault;
        public bool ShowPrologueUiPrompts => showPrologueUiPrompts;
        public IReadOnlyList<CutsceneSubtitleCue> VideoSubtitles => videoSubtitles;
        public bool AllowSkip => allowSkip;
        public float MinimumWatchSecondsBeforeSkip => minimumWatchSecondsBeforeSkip;
        public string FallbackGameplayScene => fallbackGameplayScene;
        public bool UseVeinsTransitions => useVeinsTransitions;

        public void ConfigureRuntime(
            CutsceneDisplayMode mode,
            VideoClip clip,
            List<CutsceneSlideCue> slides,
            AudioClip audio,
            bool showSubtitles = false,
            bool skipEnabled = true,
            string gameplayScene = "GameplayUI",
            bool showUiPrompts = false)
        {
            preferredMode = mode;
            videoClip = clip;
            imageSequence = slides ?? new List<CutsceneSlideCue>();
            cutsceneAudioClip = audio;
            subtitlesEnabledByDefault = showSubtitles;
            showPrologueUiPrompts = showUiPrompts;
            allowSkip = skipEnabled;
            fallbackGameplayScene = string.IsNullOrWhiteSpace(gameplayScene) ? "GameplayUI" : gameplayScene;
        }
    }
}
