using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de Vida compacta com animação oficial de esgotamento de MOLIMO:
    /// 1. Queda rápida da barra frontal rubi (150ms).
    /// 2. Flash curto de impacto no hit.
    /// 3. Rasto de dano escuro (#4A1212) aguarda 360ms e esgota suavemente (ease-out 500ms).
    /// 4. Pulso discreto quando a vida atinge o limiar crítico (padrão: <= 25%).
    /// </summary>
    public class MolimoHealthDrainBar : MonoBehaviour
    {
        [Header("Referências UI")]
        [SerializeField] private Image fillImage;
        [SerializeField] private Image trailImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private TMP_Text valueText;

        [Header("Sprites")]
        [SerializeField] private Sprite normalRubySprite;
        [SerializeField] private Sprite criticalRubySprite;
        [SerializeField] private Sprite trailSprite;

        [Header("Cores")]
        [SerializeField] private Color normalFillColor = new Color(0.549f, 0.176f, 0.176f, 1f);     // #8C2D2D
        [SerializeField] private Color criticalFillColor = new Color(0.659f, 0.231f, 0.231f, 1f);   // #A83B3B
        [SerializeField] private Color trailColor = new Color(0.290f, 0.071f, 0.071f, 0.92f);       // #4A1212
        [SerializeField] private Color damageFlashColor = new Color(0.941f, 0.478f, 0.408f, 1f);    // #F07A68
        [SerializeField] private Color healFlashColor = new Color(0.937f, 0.890f, 0.784f, 1f);      // #EFE3C8
        [SerializeField] private Color normalBorderColor = new Color(0.478f, 0.369f, 0.231f, 0.65f);
        [SerializeField] private Color criticalBorderColor = new Color(0.659f, 0.231f, 0.231f, 0.95f);

        [Header("Tempos da Animação")]
        [SerializeField] private float foregroundLerpDuration = 0.15f;
        [SerializeField] private float trailHoldDelay = 0.36f;
        [SerializeField] private float trailDrainDuration = 0.50f;
        [SerializeField] private float flashDuration = 0.12f;
        [SerializeField] [Range(0.1f, 0.5f)] private float criticalThreshold = 0.25f;
        [SerializeField] private bool showNumericValue = true;

        private int _current = 78;
        private int _max = 100;
        private float _displayedFill = 0.78f;
        private float _trailFill = 0.78f;
        private bool _isCritical;
        private Coroutine _fgRoutine;
        private Coroutine _trailRoutine;
        private Coroutine _flashRoutine;

        public int Current => _current;
        public int Max => _max;
        public bool IsCritical => _isCritical;

        private void Awake()
        {
            ApplySprites();
            SyncImmediate();
        }

        private void Update()
        {
            if (_isCritical && fillImage != null && _flashRoutine == null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f);
                fillImage.color = Color.Lerp(criticalFillColor, damageFlashColor, pulse * 0.28f);
            }
        }

        public void Configure(
            Image fill,
            Image trail,
            Image border,
            TMP_Text label,
            Sprite rubySprite = null,
            Sprite critSprite = null,
            Sprite trailTex = null)
        {
            fillImage = fill;
            trailImage = trail;
            borderImage = border;
            valueText = label;
            if (rubySprite != null) normalRubySprite = rubySprite;
            if (critSprite != null) criticalRubySprite = critSprite;
            if (trailTex != null) trailSprite = trailTex;
            ApplySprites();
            SyncImmediate();
        }

        public void SetNumericVisible(bool visible)
        {
            showNumericValue = visible;
            if (valueText != null) valueText.gameObject.SetActive(visible);
        }

        public void SetCriticalThreshold(float ratio01)
        {
            criticalThreshold = Mathf.Clamp(ratio01, 0.1f, 0.5f);
            UpdateCriticalState();
        }

        public void ApplyDamage(int amount)
        {
            SetValue(_current - Mathf.Max(0, amount), _max);
        }

        public void Heal(int amount)
        {
            SetValue(_current + Mathf.Max(0, amount), _max);
        }

        public void SetValue(int current, int max, bool instant = false)
        {
            int prev = _current;
            _max = Mathf.Max(1, max);
            _current = Mathf.Clamp(current, 0, _max);
            float target = (float)_current / _max;

            UpdateText();
            UpdateCriticalState();

            if (instant || !gameObject.activeInHierarchy)
            {
                _displayedFill = target;
                _trailFill = target;
                if (fillImage != null) fillImage.fillAmount = target;
                if (trailImage != null) trailImage.fillAmount = target;
                return;
            }

            if (_fgRoutine != null) StopCoroutine(_fgRoutine);
            _fgRoutine = StartCoroutine(AnimateForeground(target));

            if (_current < prev)
            {
                if (_trailRoutine != null) StopCoroutine(_trailRoutine);
                _trailRoutine = StartCoroutine(AnimateDelayedTrail(target));
                TriggerFlash(damageFlashColor);
            }
            else if (_current > prev)
            {
                _trailFill = Mathf.Max(_trailFill, target);
                if (trailImage != null) trailImage.fillAmount = _trailFill;
                TriggerFlash(healFlashColor);
            }
        }

        private void ApplySprites()
        {
            if (fillImage != null)
            {
                fillImage.type = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Horizontal;
                fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                if (normalRubySprite != null) fillImage.sprite = normalRubySprite;
            }
            if (trailImage != null)
            {
                trailImage.type = Image.Type.Filled;
                trailImage.fillMethod = Image.FillMethod.Horizontal;
                trailImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                if (trailSprite != null) trailImage.sprite = trailSprite;
                trailImage.color = trailColor;
            }
        }

        private void SyncImmediate()
        {
            float target = (float)_current / Mathf.Max(1, _max);
            _displayedFill = target;
            _trailFill = target;
            if (fillImage != null) fillImage.fillAmount = target;
            if (trailImage != null) trailImage.fillAmount = target;
            UpdateText();
            UpdateCriticalState();
        }

        private void UpdateText()
        {
            if (valueText == null) return;
            valueText.gameObject.SetActive(showNumericValue);
            valueText.text = $"{_current}/{_max}";
            valueText.color = _isCritical ? new Color(0.878f, 0.478f, 0.408f, 1f) : MolimoPalette.RoyalIvory;
        }

        private void UpdateCriticalState()
        {
            _isCritical = ((float)_current / Mathf.Max(1, _max)) <= criticalThreshold;
            if (borderImage != null)
            {
                borderImage.color = _isCritical ? criticalBorderColor : normalBorderColor;
            }
            if (fillImage != null)
            {
                if (_isCritical && criticalRubySprite != null) fillImage.sprite = criticalRubySprite;
                else if (!_isCritical && normalRubySprite != null) fillImage.sprite = normalRubySprite;
                if (_flashRoutine == null)
                {
                    fillImage.color = _isCritical ? criticalFillColor : normalFillColor;
                }
            }
        }

        private void TriggerFlash(Color flashColor)
        {
            if (fillImage == null) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(flashColor));
        }

        private IEnumerator FlashRoutine(Color flashColor)
        {
            Color baseCol = _isCritical ? criticalFillColor : normalFillColor;
            float elapsed = 0f;
            while (elapsed < flashDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, flashDuration));
                fillImage.color = Color.Lerp(flashColor, baseCol, t);
                yield return null;
            }
            fillImage.color = baseCol;
            _flashRoutine = null;
        }

        private IEnumerator AnimateForeground(float target)
        {
            float start = _displayedFill;
            float elapsed = 0f;
            while (elapsed < foregroundLerpDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, foregroundLerpDuration));
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _displayedFill = Mathf.Lerp(start, target, eased);
                if (fillImage != null) fillImage.fillAmount = _displayedFill;
                yield return null;
            }
            _displayedFill = target;
            if (fillImage != null) fillImage.fillAmount = target;
            _fgRoutine = null;
        }

        private IEnumerator AnimateDelayedTrail(float target)
        {
            // Mantém o rasto imóvel por 360ms para leitura clara do dano sofrido
            yield return new WaitForSecondsRealtime(trailHoldDelay);

            float start = _trailFill;
            float elapsed = 0f;
            while (elapsed < trailDrainDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, trailDrainDuration));
                // Ease-out cúbico idêntico à pré-visualização web
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _trailFill = Mathf.Lerp(start, target, eased);
                if (trailImage != null) trailImage.fillAmount = _trailFill;
                yield return null;
            }
            _trailFill = target;
            if (trailImage != null) trailImage.fillAmount = target;
            _trailRoutine = null;
        }
    }
}
