using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra segmentada em Pixel Art para Vida (Rubi Escuro), Stamina (Verde-oliva) e energia.
    /// Inclui animação de rasto de dano e recuperação progressiva.
    /// </summary>
    public class MolimoSegmentedBar : MonoBehaviour
    {
        [Header("Textos")]
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private TMP_Text statusText;

        [Header("Segmentos & Rasto de Dano")]
        [SerializeField] private List<Image> segments = new List<Image>();
        [SerializeField] private Image damageTrailImage;
        [SerializeField] private Sprite rubyFillSprite;
        [SerializeField] private Sprite oliveFillSprite;
        [SerializeField] private Sprite amberFillSprite;
        [SerializeField] private Sprite clayFillSprite;
        [SerializeField] private Sprite goldFillSprite;
        [SerializeField] private Sprite emptySegmentSprite;

        [Header("Configuração")]
        [SerializeField] private string barTitle = "VIDA";
        [SerializeField] private ProgressBarTone activeTone = ProgressBarTone.Ruby;
        [SerializeField] private bool showNumericValue = true;
        [SerializeField] private float trailDelaySeconds = 0.25f;
        [SerializeField] private float trailSpeed = 1.8f;

        private int _current = 85;
        private int _max = 100;
        private float _trailFill = 0.85f;
        private Coroutine _trailRoutine;

        public int Current => _current;
        public int Max => _max;

        public void ConfigureSegments(List<Image> segmentImages, string title, ProgressBarTone tone)
        {
            segments = segmentImages ?? new List<Image>();
            barTitle = title;
            activeTone = tone;
            if (labelText != null) labelText.text = barTitle;
            RefreshVisuals();
        }

        public void SetSprites(Sprite ruby, Sprite olive, Sprite amber, Sprite clay, Sprite gold, Sprite empty)
        {
            rubyFillSprite = ruby;
            oliveFillSprite = olive;
            amberFillSprite = amber;
            clayFillSprite = clay;
            goldFillSprite = gold;
            emptySegmentSprite = empty;
            RefreshVisuals();
        }

        public void SetNumericVisible(bool visible)
        {
            showNumericValue = visible;
            if (valueText != null) valueText.gameObject.SetActive(visible);
        }

        public void SetValue(int current, int max, string optionalStatus = null)
        {
            int prevCurrent = _current;
            _max = Mathf.Max(1, max);
            _current = Mathf.Clamp(current, 0, _max);

            if (statusText != null && optionalStatus != null)
            {
                statusText.text = optionalStatus;
            }

            float targetFill = (float)_current / _max;
            if (_current < prevCurrent && damageTrailImage != null && gameObject.activeInHierarchy)
            {
                if (_trailRoutine != null) StopCoroutine(_trailRoutine);
                _trailRoutine = StartCoroutine(AnimateDamageTrail(targetFill));
            }
            else
            {
                _trailFill = targetFill;
                if (damageTrailImage != null) damageTrailImage.fillAmount = _trailFill;
            }

            RefreshVisuals();
        }

        public void SetTone(ProgressBarTone tone)
        {
            activeTone = tone;
            RefreshVisuals();
        }

        private IEnumerator AnimateDamageTrail(float targetFill)
        {
            yield return new WaitForSecondsRealtime(trailDelaySeconds);
            while (_trailFill > targetFill)
            {
                _trailFill = Mathf.MoveTowards(_trailFill, targetFill, Time.unscaledDeltaTime * trailSpeed);
                if (damageTrailImage != null)
                {
                    damageTrailImage.fillAmount = _trailFill;
                }
                yield return null;
            }
            _trailFill = targetFill;
            _trailRoutine = null;
        }

        private void RefreshVisuals()
        {
            if (labelText != null)
            {
                labelText.text = barTitle;
            }

            if (valueText != null)
            {
                valueText.gameObject.SetActive(showNumericValue);
                valueText.text = $"{_current} / {_max}";
            }

            int totalSegments = segments.Count;
            if (totalSegments == 0) return;

            float ratio = (float)_current / _max;
            int filledCount = Mathf.RoundToInt(ratio * totalSegments);
            Sprite activeSprite = ResolveToneSprite(activeTone);

            for (int i = 0; i < totalSegments; i++)
            {
                Image seg = segments[i];
                if (seg == null) continue;

                bool filled = i < filledCount;
                seg.sprite = filled ? activeSprite : emptySegmentSprite;
                seg.color = Color.white;
            }
        }

        private Sprite ResolveToneSprite(ProgressBarTone tone)
        {
            return tone switch
            {
                ProgressBarTone.Ruby => rubyFillSprite != null ? rubyFillSprite : clayFillSprite,
                ProgressBarTone.Amber => amberFillSprite != null ? amberFillSprite : oliveFillSprite,
                ProgressBarTone.Clay => clayFillSprite != null ? clayFillSprite : rubyFillSprite,
                ProgressBarTone.Gold => goldFillSprite != null ? goldFillSprite : amberFillSprite,
                _ => oliveFillSprite
            };
        }
    }
}
