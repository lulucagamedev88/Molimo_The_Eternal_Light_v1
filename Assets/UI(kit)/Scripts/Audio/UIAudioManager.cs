using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Gestor central e minimalista de áudio UI de MOLIMO — A Luz Eterna (Unity 6.5).
    /// Reproduz exclusivamente os 3 efeitos base (UI_Select, UI_Enter, UI_Exit) através de
    /// um AudioSource UI centralizado, evitando spam e garantindo ZERO som em transições.
    /// </summary>
    public class UIAudioManager : MonoBehaviour
    {
        public static UIAudioManager Instance { get; private set; }

        [Header("Referências Principais")]
        [SerializeField] private UIAudioLibrary audioLibrary;
        [SerializeField] private UIAudioSettings audioSettings;
        [SerializeField] private AudioMixerGroup uiMixerGroup;

        [Header("AudioSource UI Centralizado")]
        [SerializeField] private AudioSource primaryUiSource;
        [SerializeField] [Min(0.02f)] private float selectCooldownSeconds = 0.055f;
        [SerializeField] private bool persistAcrossScenes = true;

        private readonly Dictionary<UISoundId, float> _lastPlayedTime = new Dictionary<UISoundId, float>();

        public UIAudioSettings Settings => audioSettings;

        public static UIAudioManager EnsureExists()
        {
            if (Instance != null) return Instance;
            UIAudioManager existing = FindFirstObjectByType<UIAudioManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("Molimo_UIAudioManager");
            go.AddComponent<UIAudioSettings>();
            return go.AddComponent<UIAudioManager>();
        }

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

            if (audioSettings == null) audioSettings = GetComponent<UIAudioSettings>();
            EnsurePrimaryAudioSource();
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
            float minGap = soundId == UISoundId.UI_Select ? Mathf.Max(selectCooldownSeconds, entry.cooldownSeconds) : entry.cooldownSeconds;
            if (_lastPlayedTime.TryGetValue(soundId, out float lastTime) && (now - lastTime < minGap))
            {
                return;
            }

            EnsurePrimaryAudioSource();
            if (primaryUiSource == null) return;

            float settingsGain = audioSettings != null ? audioSettings.GetEffectiveGain() : 0.85f;
            float finalVolume = Mathf.Clamp01(entry.defaultVolume * volumeMultiplier * settingsGain);
            if (finalVolume <= 0.001f) return;

            primaryUiSource.outputAudioMixerGroup = uiMixerGroup;
            primaryUiSource.pitch = 1f + Random.Range(-entry.pitchVariance, entry.pitchVariance);
            primaryUiSource.PlayOneShot(entry.clip, finalVolume);
            _lastPlayedTime[soundId] = now;
        }

        public void PlaySelect() => Play(UISoundId.UI_Select);
        public void PlayEnter() => Play(UISoundId.UI_Enter);
        public void PlayExit() => Play(UISoundId.UI_Exit);

        public void SetUiAudioEnabled(bool enabled)
        {
            if (audioSettings != null) audioSettings.SetUiAudioEnabled(enabled);
        }

        public void SetUiVolume(float normalized01)
        {
            if (audioSettings != null) audioSettings.SetUiEffectsVolume(normalized01);
        }

        private void EnsurePrimaryAudioSource()
        {
            if (primaryUiSource == null)
            {
                primaryUiSource = GetComponent<AudioSource>();
                if (primaryUiSource == null)
                {
                    primaryUiSource = gameObject.AddComponent<AudioSource>();
                }
            }

            primaryUiSource.playOnAwake = false;
            primaryUiSource.loop = false;
            primaryUiSource.spatialBlend = 0f;
            primaryUiSource.ignoreListenerPause = true;
            primaryUiSource.outputAudioMixerGroup = uiMixerGroup;
        }
    }
}
