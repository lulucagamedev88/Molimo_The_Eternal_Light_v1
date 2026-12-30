using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Gestor de Áudio do Sound Kit MOLIMO (Unity 6.5 URP).
    /// Liga os eventos de hover, click, confirmar, cancelar, equipamento, loja, mapa e HUD com fallback seguro.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIKitAudioManager : MonoBehaviour
    {
        public static UIKitAudioManager Instance { get; private set; }

        [Header("3 Núcleos Oficiais (48kHz / 24-bit)")]
        public AudioClip uiSelect;
        public AudioClip uiEnter;
        public AudioClip uiExit;

        [Header("Clipes Estendidos (Sound Kit)")]
        public AudioClip buttonHover;
        public AudioClip buttonClick;
        public AudioClip buttonDisabled;
        public AudioClip windowOpen;
        public AudioClip windowClose;
        public AudioClip tabSwitch;
        public AudioClip itemEquip;
        public AudioClip itemUnequip;
        public AudioClip shopPurchase;
        public AudioClip shopPurchaseFailed;
        public AudioClip shopSell;
        public AudioClip currencyUpdate;
        public AudioClip mapOpen;
        public AudioClip mapClose;
        public AudioClip mapRegionSelect;
        public AudioClip healthRestored;
        public AudioClip healthLow;
        public AudioClip staminaLow;
        public AudioClip staminaRestored;
        public AudioClip inventoryOpen;
        public AudioClip inventoryClose;
        public AudioClip shopOpen;
        public AudioClip shopClose;
        public AudioClip notification;

        [Header("Misturador UI")]
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float uiVolume = 0.85f;
        public bool muted = false;

        [Header("Persistência")]
        public bool dontDestroyOnLoad = true;

        public event Action OnMixerChanged;

        private AudioSource _source;
        private float _lastHoverTime;
        private float _lastSelectTime;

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

            _source = GetComponent<AudioSource>();
            if (_source == null)
                _source = gameObject.AddComponent<AudioSource>();

            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;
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
            if (muted || _source == null) return;

            float now = Time.unscaledTime;
            if (soundId == UIKitSoundId.Hover)
            {
                if (now - _lastHoverTime < 0.045f) return;
                _lastHoverTime = now;
            }
            else if (soundId == UIKitSoundId.Select)
            {
                if (now - _lastSelectTime < 0.03f) return;
                _lastSelectTime = now;
            }

            AudioClip clip = ResolveClip(soundId);
            if (clip == null) return;

            float vol = Mathf.Clamp01(masterVolume * uiVolume);
            if (soundId == UIKitSoundId.Hover) vol *= 0.45f;
            _source.PlayOneShot(clip, vol);
        }

        public void PlaySelect()      => Play(UIKitSoundId.Select);
        public void PlayEnter()       => Play(UIKitSoundId.Enter);
        public void PlayExit()        => Play(UIKitSoundId.Exit);
        public void PlayHover()       => Play(UIKitSoundId.Hover);
        public void PlayClick()       => Play(UIKitSoundId.Click);
        public void PlayWindowOpen()  => Play(UIKitSoundId.WindowOpen);
        public void PlayWindowClose() => Play(UIKitSoundId.WindowClose);

        public AudioClip ResolveClip(UIKitSoundId id)
        {
            switch (id)
            {
                case UIKitSoundId.Select:          return uiSelect;
                case UIKitSoundId.Enter:           return uiEnter;
                case UIKitSoundId.Exit:            return uiExit;
                case UIKitSoundId.Hover:           return buttonHover != null ? buttonHover : uiSelect;
                case UIKitSoundId.Click:           return buttonClick != null ? buttonClick : uiEnter;
                case UIKitSoundId.Disabled:        return buttonDisabled != null ? buttonDisabled : uiExit;
                case UIKitSoundId.WindowOpen:      return windowOpen != null ? windowOpen : uiEnter;
                case UIKitSoundId.WindowClose:     return windowClose != null ? windowClose : uiExit;
                case UIKitSoundId.TabSwitch:       return tabSwitch != null ? tabSwitch : uiSelect;
                case UIKitSoundId.Equip:           return itemEquip != null ? itemEquip : uiEnter;
                case UIKitSoundId.Unequip:         return itemUnequip != null ? itemUnequip : uiExit;
                case UIKitSoundId.Purchase:        return shopPurchase != null ? shopPurchase : uiEnter;
                case UIKitSoundId.PurchaseFailed:  return shopPurchaseFailed != null ? shopPurchaseFailed : uiExit;
                case UIKitSoundId.Sell:            return shopSell != null ? shopSell : uiEnter;
                case UIKitSoundId.CurrencyUpdate:  return currencyUpdate != null ? currencyUpdate : uiSelect;
                case UIKitSoundId.MapOpen:         return mapOpen != null ? mapOpen : uiEnter;
                case UIKitSoundId.MapClose:        return mapClose != null ? mapClose : uiExit;
                case UIKitSoundId.MapRegionSelect: return mapRegionSelect != null ? mapRegionSelect : uiSelect;
                case UIKitSoundId.HealthRestored:  return healthRestored != null ? healthRestored : uiEnter;
                case UIKitSoundId.HealthLow:       return healthLow != null ? healthLow : uiExit;
                case UIKitSoundId.StaminaLow:      return staminaLow != null ? staminaLow : uiExit;
                case UIKitSoundId.StaminaRestored: return staminaRestored != null ? staminaRestored : uiSelect;
                case UIKitSoundId.InventoryOpen:   return inventoryOpen != null ? inventoryOpen : uiEnter;
                case UIKitSoundId.InventoryClose:  return inventoryClose != null ? inventoryClose : uiExit;
                case UIKitSoundId.ShopOpen:        return shopOpen != null ? shopOpen : uiEnter;
                case UIKitSoundId.ShopClose:       return shopClose != null ? shopClose : uiExit;
                case UIKitSoundId.Notification:    return notification != null ? notification : uiEnter;
                default:                           return uiSelect;
            }
        }

        public static void PlaySafe(UIKitSoundId id)
        {
            if (Instance != null)
                Instance.Play(id);
        }
    }
}
