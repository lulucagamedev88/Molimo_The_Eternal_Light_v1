using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Gestor central de efeitos sonoros do UI Kit de MOLIMO (Unity 6.5).
    /// Garante pool de vozes sem cortes abruptos, prevenção de spam em Hover,
    /// controlo de sobreposição e encaminhamento para o grupo UI do AudioMixer.
    /// </summary>
    public class UIAudioManager : MonoBehaviour
    {
        public static UIAudioManager Instance { get; private set; }

        [Header("Referências Principais")]
        [SerializeField] private UIAudioLibrary audioLibrary;
        [SerializeField] private UIAudioSettings audioSettings;
        [SerializeField] private AudioMixerGroup uiMixerGroup;

        [Header("Pool de Vozes & Anti-Spam")]
        [SerializeField] private int voicePoolSize = 8;
        [SerializeField] [Min(0.02f)] private float hoverMinIntervalSeconds = 0.065f;
        [SerializeField] private bool persistAcrossScenes = true;

        private readonly List<AudioSource> _voicePool = new List<AudioSource>();
        private readonly Dictionary<UISoundId, float> _lastPlayedTime = new Dictionary<UISoundId, float>();
        private readonly Dictionary<AudioSource, UISoundId> _activeSoundBySource = new Dictionary<AudioSource, UISoundId>();
        private float _lastHoverTime = -10f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            InitializeVoicePool();
        }

        public void Play(UISoundId soundId)
        {
            Play(soundId, 1f);
        }

        public void Play(UISoundId soundId, float volumeMultiplier)
        {
            if (audioLibrary == null) return;
            if (audioSettings != null && !audioSettings.UiAudioEnabled) return;

            if (!audioLibrary.TryGetEntry(soundId, out UISoundEntry entry) || entry.clip == null)
            {
                return;
            }

            float now = Time.unscaledTime;

            // Prevenção dedicada para Hover rápido entre células/botões
            if (soundId == UISoundId.UI_Button_Hover)
            {
                if (now - _lastHoverTime < hoverMinIntervalSeconds) return;
                _lastHoverTime = now;
            }

            // Cooldown por identificador
            if (_lastPlayedTime.TryGetValue(soundId, out float lastTime))
            {
                if (now - lastTime < entry.cooldownSeconds) return;
            }

            // Controlo de sobreposição simultânea
            int activeSameCount = CountActiveVoicesFor(soundId);
            if (activeSameCount >= entry.maxSimultaneousVoices)
            {
                return;
            }

            AudioSource source = AcquireAvailableSource();
            if (source == null) return;

            float settingsGain = audioSettings != null ? audioSettings.GetEffectiveGain() : 1f;
            float finalVolume = Mathf.Clamp01(entry.defaultVolume * volumeMultiplier * settingsGain);
            if (finalVolume <= 0.001f) return;

            source.clip = entry.clip;
            source.volume = finalVolume;
            source.pitch = 1f + Random.Range(-entry.pitchVariance, entry.pitchVariance);
            source.outputAudioMixerGroup = uiMixerGroup;
            source.Play();

            _lastPlayedTime[soundId] = now;
            _activeSoundBySource[source] = soundId;
        }

        public void PlayHover() => Play(UISoundId.UI_Button_Hover);
        public void PlayClick() => Play(UISoundId.UI_Button_Click);
        public void PlayBack() => Play(UISoundId.UI_Back);
        public void PlayConfirm() => Play(UISoundId.UI_Confirm);
        public void PlayCancel() => Play(UISoundId.UI_Cancel);

        public void SetUiAudioEnabled(bool enabled)
        {
            if (audioSettings != null) audioSettings.SetUiAudioEnabled(enabled);
        }

        public void SetUiVolume(float normalized01)
        {
            if (audioSettings != null) audioSettings.SetUiEffectsVolume(normalized01);
        }

        private void InitializeVoicePool()
        {
            _voicePool.Clear();
            int count = Mathf.Clamp(voicePoolSize, 2, 16);
            for (int i = 0; i < count; i++)
            {
                GameObject voiceObj = new GameObject($"UI_Voice_{i:00}");
                voiceObj.transform.SetParent(transform, false);
                AudioSource src = voiceObj.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f; // 2D UI SFX
                src.ignoreListenerPause = true;
                src.outputAudioMixerGroup = uiMixerGroup;
                _voicePool.Add(src);
            }
        }

        private int CountActiveVoicesFor(UISoundId id)
        {
            int count = 0;
            for (int i = 0; i < _voicePool.Count; i++)
            {
                AudioSource src = _voicePool[i];
                if (src != null && src.isPlaying && _activeSoundBySource.TryGetValue(src, out UISoundId activeId) && activeId == id)
                {
                    count++;
                }
            }
            return count;
        }

        private AudioSource AcquireAvailableSource()
        {
            for (int i = 0; i < _voicePool.Count; i++)
            {
                if (_voicePool[i] != null && !_voicePool[i].isPlaying)
                {
                    return _voicePool[i];
                }
            }

            // Reaproveita a voz mais antiga caso o pool esteja saturado
            return _voicePool.Count > 0 ? _voicePool[0] : null;
        }
    }
}
