using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de Stamina compacta com consumo suave e recuperação progressiva configurável.
    /// </summary>
    public class MolimoStaminaBar : MonoBehaviour
    {
        [SerializeField] private Image fillImage;
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private bool autoRecover = true;
        [SerializeField] private float recoverDelaySeconds = 0.65f;
        [SerializeField] private float recoverPerTick = 2f;
        [SerializeField] private float recoverTickInterval = 0.65f;
        [SerializeField] private float lerpDuration = 0.15f;
        [SerializeField] private bool showNumericValue = true;

        private float _current = 62f;
        private float _max = 100f;
        private float _displayedFill = 0.62f;
        private float _lastConsumeTime = -10f;
        private float _nextTickTime;
        private Coroutine _lerpRoutine;

        public int Current => Mathf.RoundToInt(_current);
        public int Max => Mathf.RoundToInt(_max);

        private void Awake()
        {
            if (fillImage != null)
            {
                fillImage.type = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Horizontal;
                fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
            SyncImmediate();
        }

        private void Update()
        {
            if (!autoRecover || _current >= _max) return;
            if (Time.unscaledTime - _lastConsumeTime < recoverDelaySeconds) return;
            if (Time.unscaledTime >= _nextTickTime)
            {
                _nextTickTime = Time.unscaledTime + recoverTickInterval;
                SetValue(Mathf.Min(_max, _current + recoverPerTick), _max);
            }
        }

        public void Configure(Image fill, TMP_Text label)
        {
            fillImage = fill;
            valueText = label;
            if (fillImage != null)
            {
                fillImage.type = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Horizontal;
                fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
            SyncImmediate();
        }

        public void SetNumericVisible(bool visible)
        {
            showNumericValue = visible;
            if (valueText != null) valueText.gameObject.SetActive(visible);
        }

        public void SetAutoRecover(bool enabled) => autoRecover = enabled;

        public void Consume(float amount)
        {
            _lastConsumeTime = Time.unscaledTime;
            _nextTickTime = Time.unscaledTime + recoverDelaySeconds;
            SetValue(_current - Mathf.Max(0f, amount), _max);
        }

        public void Restore(float amount)
        {
            SetValue(_current + Mathf.Max(0f, amount), _max);
        }

        public void SetValue(float current, float max, bool instant = false)
        {
            _max = Mathf.Max(1f, max);
            _current = Mathf.Clamp(current, 0f, _max);
            float target = _current / _max;

            if (valueText != null)
            {
                valueText.gameObject.SetActive(showNumericValue);
                valueText.text = $"{Mathf.RoundToInt(_current)}/{Mathf.RoundToInt(_max)}";
            }

            if (instant || !gameObject.activeInHierarchy)
            {
                _displayedFill = target;
                if (fillImage != null) fillImage.fillAmount = target;
                return;
            }

            if (_lerpRoutine != null) StopCoroutine(_lerpRoutine);
            _lerpRoutine = StartCoroutine(LerpFill(target));
        }

        private void SyncImmediate()
        {
            _displayedFill = _current / Mathf.Max(1f, _max);
            if (fillImage != null) fillImage.fillAmount = _displayedFill;
            if (valueText != null)
            {
                valueText.gameObject.SetActive(showNumericValue);
                valueText.text = $"{Mathf.RoundToInt(_current)}/{Mathf.RoundToInt(_max)}";
            }
        }

        private IEnumerator LerpFill(float target)
        {
            float start = _displayedFill;
            float elapsed = 0f;
            while (elapsed < lerpDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, lerpDuration));
                _displayedFill = Mathf.Lerp(start, target, 1f - Mathf.Pow(1f - t, 3f));
                if (fillImage != null) fillImage.fillAmount = _displayedFill;
                yield return null;
            }
            _displayedFill = target;
            if (fillImage != null) fillImage.fillAmount = target;
            _lerpRoutine = null;
        }
    }
}
