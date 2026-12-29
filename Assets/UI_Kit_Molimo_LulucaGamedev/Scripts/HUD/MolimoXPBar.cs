using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de XP compacta (4px) com gradiente dourado, contagem de nível (NV.X)
    /// e flash suave de subida de nível.
    /// </summary>
    public class MolimoXPBar : MonoBehaviour
    {
        [SerializeField] private Image fillImage;
        [SerializeField] private Image flashOverlay;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private float lerpDuration = 0.20f;
        [SerializeField] private bool showNumericValue = true;

        private int _level = 12;
        private int _xp = 65;
        private int _maxXp = 100;
        private float _displayedFill = 0.65f;
        private Coroutine _lerpRoutine;
        private Coroutine _flashRoutine;

        public event Action<int> OnLevelUp;

        public int Level => _level;
        public int CurrentXP => _xp;
        public int MaxXP => _maxXp;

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

        public void Configure(Image fill, TMP_Text lvlLabel, TMP_Text valLabel, Image flash = null)
        {
            fillImage = fill;
            levelText = lvlLabel;
            valueText = valLabel;
            flashOverlay = flash;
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

        public void AddXP(int amount)
        {
            if (amount <= 0) return;
            int total = _xp + amount;
            int gainedLevels = total / Mathf.Max(1, _maxXp);
            _xp = total % Mathf.Max(1, _maxXp);

            if (gainedLevels > 0)
            {
                _level += gainedLevels;
                OnLevelUp?.Invoke(_level);
                TriggerLevelUpFlash();
            }
            SetXP(_xp, _maxXp, _level);
        }

        public void LevelUp()
        {
            _level++;
            _xp = 0;
            OnLevelUp?.Invoke(_level);
            TriggerLevelUpFlash();
            SetXP(_xp, _maxXp, _level);
        }

        public void SetXP(int xp, int maxXp, int level, bool instant = false)
        {
            _maxXp = Mathf.Max(1, maxXp);
            _xp = Mathf.Clamp(xp, 0, _maxXp);
            _level = Mathf.Max(1, level);
            float target = (float)_xp / _maxXp;

            if (levelText != null) levelText.text = $"XP · NV.{_level}";
            if (valueText != null)
            {
                valueText.gameObject.SetActive(showNumericValue);
                valueText.text = $"{_xp}/{_maxXp}";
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
            _displayedFill = (float)_xp / Mathf.Max(1, _maxXp);
            if (fillImage != null) fillImage.fillAmount = _displayedFill;
            if (levelText != null) levelText.text = $"XP · NV.{_level}";
            if (valueText != null)
            {
                valueText.gameObject.SetActive(showNumericValue);
                valueText.text = $"{_xp}/{_maxXp}";
            }
            if (flashOverlay != null)
            {
                Color c = flashOverlay.color;
                c.a = 0f;
                flashOverlay.color = c;
            }
        }

        private void TriggerLevelUpFlash()
        {
            if (flashOverlay == null || !gameObject.activeInHierarchy) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashLevelUp());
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

        private IEnumerator FlashLevelUp()
        {
            float elapsed = 0f;
            const float dur = 0.55f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                Color c = flashOverlay.color;
                c.a = Mathf.Lerp(0.85f, 0f, t);
                flashOverlay.color = c;
                yield return null;
            }
            Color end = flashOverlay.color;
            end.a = 0f;
            flashOverlay.color = end;
            _flashRoutine = null;
        }
    }
}
