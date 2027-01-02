using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// 04. HUD In-Game (Kim) — estilo Hyper Light Drifter outline-free.
    /// 4 segmentos de Vida Rubi com rastro retardado + lerp suave,
    /// 3 micro-blocos de Stamina Champanhe e 3 de XP Ouro com auto-recuperação.
    /// Otimizado: zero rebuilds de TMP quando o estado ESTÁVEL/CRÍTICO não muda.
    /// </summary>
    public class UIKitHudController : MonoBehaviour
    {
        [Header("Identificação")]
        public TextMeshProUGUI playerNameText;
        public TextMeshProUGUI statusText;
        public Image portraitImage;

        [Header("Barras Segmentadas (Outline-Free)")]
        public Image[] hpSegments = new Image[4];
        public Image[] hpTrailSegments = new Image[4];
        public Image[] staminaSegments = new Image[3];
        public Image[] xpSegments = new Image[3];

        [Header("Valores Alvo (0..100)")]
        [Range(0f, 100f)] public float targetHp = 78f;
        [Range(0f, 100f)] public float targetStamina = 62f;
        [Range(0f, 100f)] public float targetXp = 65f;
        public bool autoRecover = true;
        public float recoverInterval = 0.65f;
        public float recoverStep = 2f;

        [Header("Velocidade de Interpolação (Lerp)")]
        public float hpLerpSpeed = 10f;
        public float trailDelaySeconds = 0.36f;
        public float trailLerpSpeed = 4.2f;
        public float staminaLerpSpeed = 8.5f;
        public float xpLerpSpeed = 8.5f;

        [Header("Botões Demo (Opcional)")]
        public Button damageButton;
        public Button healButton;
        public Button staminaCostButton;
        public Button xpGainButton;
        public Toggle autoRecoverToggle;

        private float _displayHp;
        private float _trailHp;
        private float _trailTargetHp;
        private float _trailDelayTimer;
        private float _displayStamina;
        private float _displayXp;
        private float _recoverTimer;
        private float _lastTargetHp;
        private bool _hasCriticalCache;
        private bool _lastCritical;

        private void Start()
        {
            if (UIKitSession.Instance != null)
            {
                targetHp = UIKitSession.Instance.playerHp;
                targetStamina = UIKitSession.Instance.playerStamina;
                targetXp = UIKitSession.Instance.playerXp;
                if (playerNameText != null)
                    playerNameText.text = string.IsNullOrEmpty(UIKitSession.Instance.activePlayerName)
                        ? "KIM"
                        : UIKitSession.Instance.activePlayerName.ToUpperInvariant();
                UIKitSession.Instance.OnSessionChanged += SyncFromSession;
            }

            _displayHp = _trailHp = _trailTargetHp = _lastTargetHp = targetHp;
            _displayStamina = targetStamina;
            _displayXp = targetXp;

            if (damageButton != null) damageButton.onClick.AddListener(() => ApplyDamage(15f));
            if (healButton != null) healButton.onClick.AddListener(() => ApplyHeal(20f));
            if (staminaCostButton != null) staminaCostButton.onClick.AddListener(() => SpendStamina(25f));
            if (xpGainButton != null) xpGainButton.onClick.AddListener(() => AddXp(25f));
            if (autoRecoverToggle != null)
            {
                autoRecoverToggle.SetIsOnWithoutNotify(autoRecover);
                autoRecoverToggle.onValueChanged.AddListener(v => autoRecover = v);
            }

            ApplyVisuals(force: true);
        }

        private void OnDestroy()
        {
            if (UIKitSession.Instance != null)
                UIKitSession.Instance.OnSessionChanged -= SyncFromSession;
        }

        private void SyncFromSession()
        {
            if (UIKitSession.Instance == null) return;
            targetHp = UIKitSession.Instance.playerHp;
            targetStamina = UIKitSession.Instance.playerStamina;
            targetXp = UIKitSession.Instance.playerXp;
            if (playerNameText != null && !string.IsNullOrEmpty(UIKitSession.Instance.activePlayerName))
                playerNameText.text = UIKitSession.Instance.activePlayerName.ToUpperInvariant();
        }

        private void Update()
        {
            if (UIKitSession.Instance != null && UIKitSession.Instance.IsGameplayPaused) return;
            float dt = Time.unscaledDeltaTime;

            if (targetHp < _lastTargetHp)
            {
                _trailDelayTimer = trailDelaySeconds;
            }
            else if (targetHp > _trailTargetHp)
            {
                _trailTargetHp = targetHp;
                _trailHp = Mathf.Max(_trailHp, targetHp);
            }
            _lastTargetHp = targetHp;

            if (_trailDelayTimer > 0f)
            {
                _trailDelayTimer -= dt;
                if (_trailDelayTimer <= 0f)
                    _trailTargetHp = targetHp;
            }

            if (autoRecover && (targetStamina < 100f || targetXp < 100f))
            {
                _recoverTimer += dt;
                if (_recoverTimer >= recoverInterval)
                {
                    _recoverTimer = 0f;
                    if (targetStamina < 100f) targetStamina = Mathf.Min(100f, targetStamina + recoverStep);
                    if (targetXp < 100f) targetXp = Mathf.Min(100f, targetXp + recoverStep);
                    if (UIKitSession.Instance != null)
                    {
                        UIKitSession.Instance.playerStamina = targetStamina;
                        UIKitSession.Instance.playerXp = targetXp;
                    }
                }
            }

            bool dirty = false;
            float nextHp = Mathf.Lerp(_displayHp, targetHp, 1f - Mathf.Exp(-hpLerpSpeed * dt));
            if (Mathf.Abs(nextHp - targetHp) < 0.02f) nextHp = targetHp;
            if (Mathf.Abs(nextHp - _displayHp) > 0.001f) { _displayHp = nextHp; dirty = true; }

            float nextTrail = Mathf.Lerp(_trailHp, _trailTargetHp, 1f - Mathf.Exp(-trailLerpSpeed * dt));
            if (Mathf.Abs(nextTrail - _trailTargetHp) < 0.02f) nextTrail = _trailTargetHp;
            if (Mathf.Abs(nextTrail - _trailHp) > 0.001f) { _trailHp = nextTrail; dirty = true; }

            float nextStam = Mathf.Lerp(_displayStamina, targetStamina, 1f - Mathf.Exp(-staminaLerpSpeed * dt));
            if (Mathf.Abs(nextStam - targetStamina) < 0.02f) nextStam = targetStamina;
            if (Mathf.Abs(nextStam - _displayStamina) > 0.001f) { _displayStamina = nextStam; dirty = true; }

            float nextXp = Mathf.Lerp(_displayXp, targetXp, 1f - Mathf.Exp(-xpLerpSpeed * dt));
            if (Mathf.Abs(nextXp - targetXp) < 0.02f) nextXp = targetXp;
            if (Mathf.Abs(nextXp - _displayXp) > 0.001f) { _displayXp = nextXp; dirty = true; }

            if (dirty || !_hasCriticalCache || (targetHp <= 25f) != _lastCritical)
                ApplyVisuals(force: false);
        }

        private void ApplyVisuals(bool force)
        {
            bool critical = targetHp <= 25f;

            if (force || !_hasCriticalCache || critical != _lastCritical)
            {
                _hasCriticalCache = true;
                _lastCritical = critical;
                if (statusText != null)
                {
                    statusText.text = critical ? "CRÍTICO" : "ESTÁVEL";
                    statusText.color = critical ? UIKitPalette.RubyHighlight : UIKitPalette.Champagne;
                }
                if (playerNameText != null)
                    playerNameText.color = critical ? UIKitPalette.RubyHighlight : UIKitPalette.Ivory;

                Color hpCol = critical ? UIKitPalette.RubyHighlight : UIKitPalette.Ruby;
                for (int i = 0; i < hpSegments.Length; i++)
                {
                    if (hpSegments[i] != null) hpSegments[i].color = hpCol;
                }
            }

            for (int i = 0; i < hpSegments.Length; i++)
            {
                float segMin = i * 25f;
                float hpFill = Mathf.Clamp01((_displayHp - segMin) / 25f);
                float trailFill = Mathf.Clamp01((_trailHp - segMin) / 25f);
                if (hpSegments[i] != null && (force || Mathf.Abs(hpSegments[i].fillAmount - hpFill) > 0.0005f))
                    hpSegments[i].fillAmount = hpFill;
                if (i < hpTrailSegments.Length && hpTrailSegments[i] != null && (force || Mathf.Abs(hpTrailSegments[i].fillAmount - trailFill) > 0.0005f))
                    hpTrailSegments[i].fillAmount = trailFill;
            }

            float segSpan = 100f / 3f;
            for (int i = 0; i < staminaSegments.Length; i++)
            {
                float segMin = i * segSpan;
                float fill = Mathf.Clamp01((_displayStamina - segMin) / segSpan);
                if (staminaSegments[i] != null && (force || Mathf.Abs(staminaSegments[i].fillAmount - fill) > 0.0005f))
                    staminaSegments[i].fillAmount = fill;
            }
            for (int i = 0; i < xpSegments.Length; i++)
            {
                float segMin = i * segSpan;
                float fill = Mathf.Clamp01((_displayXp - segMin) / segSpan);
                if (xpSegments[i] != null && (force || Mathf.Abs(xpSegments[i].fillAmount - fill) > 0.0005f))
                    xpSegments[i].fillAmount = fill;
            }
        }

        public void ApplyDamage(float amount)
        {
            targetHp = Mathf.Clamp(targetHp - amount, 0f, 100f);
            if (targetHp <= 25f) UIKitAudioManager.PlaySafe(UIKitSoundId.HealthLow);
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.playerHp = targetHp;
                UIKitSession.Instance.MarkSessionDirty();
            }
        }

        public void ApplyHeal(float amount)
        {
            targetHp = Mathf.Clamp(targetHp + amount, 0f, 100f);
            UIKitAudioManager.PlaySafe(UIKitSoundId.HealthRestored);
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.playerHp = targetHp;
                UIKitSession.Instance.MarkSessionDirty();
            }
        }

        public void SpendStamina(float amount)
        {
            targetStamina = Mathf.Clamp(targetStamina - amount, 0f, 100f);
            if (targetStamina <= 20f) UIKitAudioManager.PlaySafe(UIKitSoundId.StaminaLow);
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.playerStamina = targetStamina;
                UIKitSession.Instance.MarkSessionDirty();
            }
        }

        public void AddXp(float amount)
        {
            targetXp = Mathf.Clamp(targetXp + amount, 0f, 100f);
            if (UIKitSession.Instance != null)
            {
                UIKitSession.Instance.playerXp = targetXp;
                UIKitSession.Instance.MarkSessionDirty();
            }
        }
    }
}
