using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// 09. Sound Kit & Mixer UI.
    /// Permite ouvir UI_Select, UI_Enter e UI_Exit e ajustar Master/UI/Mute em tempo real.
    /// </summary>
    public class UIKitSoundKitController : MonoBehaviour
    {
        [Header("Botões de Audição")]
        public Button playSelectButton;
        public Button playEnterButton;
        public Button playExitButton;
        public Image selectCardBorder;
        public Image enterCardBorder;
        public Image exitCardBorder;

        [Header("Mixer UI")]
        public Slider masterSlider;
        public TextMeshProUGUI masterValueText;
        public Slider uiSlider;
        public TextMeshProUGUI uiValueText;
        public Button muteToggleButton;
        public TextMeshProUGUI muteToggleLabel;

        private UIKitSoundId _lastPlayed = UIKitSoundId.Select;

        private void Start()
        {
            SyncFromManager();

            if (UIKitAudioManager.Instance != null)
                UIKitAudioManager.Instance.OnMixerChanged += SyncFromManager;

            if (playSelectButton != null) playSelectButton.onClick.AddListener(() => TriggerTest(UIKitSoundId.Select));
            if (playEnterButton != null) playEnterButton.onClick.AddListener(() => TriggerTest(UIKitSoundId.Enter));
            if (playExitButton != null) playExitButton.onClick.AddListener(() => TriggerTest(UIKitSoundId.Exit));

            if (masterSlider != null)
            {
                masterSlider.onValueChanged.AddListener(v =>
                {
                    if (UIKitAudioManager.Instance != null) UIKitAudioManager.Instance.SetMasterVolume(v);
                    if (UIKitSession.Instance != null)
                    {
                        UIKitSession.Instance.settings.masterVolume = Mathf.RoundToInt(v * 100f);
                        UIKitSession.Instance.SaveSettings();
                    }
                    RefreshUI();
                });
            }

            if (uiSlider != null)
            {
                uiSlider.onValueChanged.AddListener(v =>
                {
                    if (UIKitAudioManager.Instance != null) UIKitAudioManager.Instance.SetUiVolume(v);
                    if (UIKitSession.Instance != null)
                    {
                        UIKitSession.Instance.settings.uiVolume = Mathf.RoundToInt(v * 100f);
                        UIKitSession.Instance.SaveSettings();
                    }
                    RefreshUI();
                });
            }

            if (muteToggleButton != null)
            {
                muteToggleButton.onClick.AddListener(() =>
                {
                    var mgr = UIKitAudioManager.Instance;
                    if (mgr != null) mgr.SetMuted(!mgr.muted);
                    if (UIKitSession.Instance != null && mgr != null)
                    {
                        UIKitSession.Instance.settings.muted = mgr.muted;
                        UIKitSession.Instance.SaveSettings();
                    }
                    RefreshUI();
                });
            }

            RefreshUI();
        }

        private void OnDestroy()
        {
            if (UIKitAudioManager.Instance != null)
                UIKitAudioManager.Instance.OnMixerChanged -= SyncFromManager;
        }

        private void SyncFromManager()
        {
            var audioMgr = UIKitAudioManager.Instance;
            if (audioMgr != null)
            {
                if (masterSlider != null) masterSlider.SetValueWithoutNotify(audioMgr.masterVolume);
                if (uiSlider != null) uiSlider.SetValueWithoutNotify(audioMgr.uiVolume);
            }
            RefreshUI();
        }

        private void TriggerTest(UIKitSoundId id)
        {
            _lastPlayed = id;
            // Toca explicitamente caso o botão de audição tenha playSounds=false no UIKitButtonFX
            UIKitAudioManager.PlaySafe(id);
            RefreshUI();
        }

        private void RefreshUI()
        {
            var mgr = UIKitAudioManager.Instance;
            float m = mgr != null ? mgr.masterVolume : 0.85f;
            float u = mgr != null ? mgr.uiVolume : 0.85f;
            bool muted = mgr != null && mgr.muted;

            if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(m * 100f)}%";
            if (uiValueText != null) uiValueText.text = $"{Mathf.RoundToInt(u * 100f)}%";
            if (muteToggleLabel != null) muteToggleLabel.text = muted ? "Silenciado (Ativar)" : "Áudio Ativo (Silenciar)";

            if (playSelectButton != null) playSelectButton.interactable = !muted;
            if (playEnterButton != null) playEnterButton.interactable = !muted;
            if (playExitButton != null) playExitButton.interactable = !muted;

            if (selectCardBorder != null) selectCardBorder.color = _lastPlayed == UIKitSoundId.Select ? UIKitPalette.Champagne : UIKitPalette.HairlineBronze;
            if (enterCardBorder != null) enterCardBorder.color = _lastPlayed == UIKitSoundId.Enter ? UIKitPalette.Champagne : UIKitPalette.HairlineBronze;
            if (exitCardBorder != null) exitCardBorder.color = _lastPlayed == UIKitSoundId.Exit ? UIKitPalette.Champagne : UIKitPalette.HairlineBronze;
        }
    }
}
