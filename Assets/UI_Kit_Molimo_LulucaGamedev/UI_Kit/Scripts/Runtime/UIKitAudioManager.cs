using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Gestor de estado e misturador de definições de áudio MOLIMO (Unity 6.5 URP).
    /// Mantém os níveis de volume e silenciamento sincronizados com Definições -> Áudio.
    /// A reprodução de efeitos sonoros foi removida conforme solicitado.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIKitAudioManager : MonoBehaviour
    {
        public static UIKitAudioManager Instance { get; private set; }

        [Header("Misturador UI")]
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float uiVolume = 0.85f;
        public bool muted = false;

        [Header("Persistência")]
        public bool dontDestroyOnLoad = true;

        public event Action OnMixerChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (dontDestroyOnLoad && transform.parent == null)
                DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Configure(float master, float ui, bool isMuted)
        {
            masterVolume = Mathf.Clamp01(master);
            uiVolume = Mathf.Clamp01(ui);
            muted = isMuted;
            OnMixerChanged?.Invoke();
        }

        public void SetMuted(bool isMuted)
        {
            muted = isMuted;
            OnMixerChanged?.Invoke();
        }

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            OnMixerChanged?.Invoke();
        }

        public void SetUiVolume(float value)
        {
            uiVolume = Mathf.Clamp01(value);
            OnMixerChanged?.Invoke();
        }

        public void Play(UIKitSoundId soundId)
        {
            // Som desativado; apenas definições de volume/silêncio permanecem ativas.
        }

        public void PlaySelect()      => Play(UIKitSoundId.Select);
        public void PlayEnter()       => Play(UIKitSoundId.Enter);
        public void PlayExit()        => Play(UIKitSoundId.Exit);
        public void PlayHover()       => Play(UIKitSoundId.Hover);
        public void PlayClick()       => Play(UIKitSoundId.Click);
        public void PlayWindowOpen()  => Play(UIKitSoundId.WindowOpen);
        public void PlayWindowClose() => Play(UIKitSoundId.WindowClose);

        public static void PlaySafe(UIKitSoundId id)
        {
            if (Instance != null)
                Instance.Play(id);
        }
    }
}
