using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra segmentada por blocos discretos configuráveis (5 blocos por padrão na demo)
    /// para Vida (Rubi Escuro) e Stamina (Verde-oliva).
    /// Inclui animação de rasto de dano e reconfiguração dinâmica via SetSegmentCount(int).
    /// </summary>
    public class MolimoSegmentedBar : MonoBehaviour
    {
        [Header("Textos")]
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private TMP_Text statusText;

        [Header("Blocos Discretos & Rasto de Dano")]
        [SerializeField] [Min(1)] private int segmentCount = 5;
        [SerializeField] private float segmentSpacing = 4f;
        [SerializeField] private Transform segmentsContainer;
        [SerializeField] private List<Image> segments = new List<Image>();
        [SerializeField] private Image damageTrailImage;
        [SerializeField] private Sprite rubyFillSprite;
        [SerializeField] private Sprite oliveFillSprite;
        [SerializeField] private Sprite amberFillSprite;
        [SerializeField] private Sprite clayFillSprite;
        [SerializeField] private Sprite goldFillSprite;
        [SerializeField] private Sprite emptySegmentSprite;

        [Header("Cores dos Blocos")]
        [SerializeField] private Color rubyBlockColor = new Color(0.549f, 0.176f, 0.176f, 1f);      // #8C2D2D
        [SerializeField] private Color criticalBlockColor = new Color(0.780f, 0.427f, 0.361f, 1f);  // #C76D5C
        [SerializeField] private Color oliveBlockColor = new Color(0.875f, 0.812f, 0.651f, 1f);     // #DFCFA6
        [SerializeField] private Color amberBlockColor = new Color(0.784f, 0.635f, 0.353f, 1f);     // #C8A25A
        [SerializeField] private Color emptyBlockColor = new Color(0.118f, 0.098f, 0.078f, 0.92f);  // #1E1914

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
        public int SegmentCount => Mathf.Max(1, segmentCount);
        public int FilledSegmentCount
        {
            get
            {
                int total = Mathf.Max(1, segments.Count > 0 ? segments.Count : segmentCount);
                if (_current <= 0) return 0;
                float ratio = (float)_current / Mathf.Max(1, _max);
                return Mathf.Clamp(Mathf.RoundToInt(ratio * total), 1, total);
            }
        }

        private void Awake()
        {
            EnsureSegmentsMatchCount();
            RefreshVisuals();
        }

        private void OnValidate()
        {
            segmentCount = Mathf.Max(1, segmentCount);
            if (!Application.isPlaying && segments != null && segments.Count > 0)
            {
                RefreshVisuals();
            }
        }

        public void ConfigureSegments(List<Image> segmentImages, string title, ProgressBarTone tone)
        {
            segments = segmentImages ?? new List<Image>();
            if (segments.Count > 0)
            {
                segmentCount = segments.Count;
                if (segmentsContainer == null && segments[0] != null)
                {
                    segmentsContainer = segments[0].transform.parent;
                }
            }
            barTitle = title;
            activeTone = tone;
            if (labelText != null) labelText.text = barTitle;
            RefreshVisuals();
        }

        /// <summary>
        /// Altera dinamicamente a quantidade de blocos discretos da barra (ex: 5 na demo -> 8 por upgrade).
        /// </summary>
        public void SetSegmentCount(int newCount)
        {
            segmentCount = Mathf.Max(1, newCount);
            EnsureSegmentsMatchCount();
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

        private void EnsureSegmentsMatchCount()
        {
            Transform container = segmentsContainer;
            if (container == null && segments.Count > 0 && segments[0] != null)
            {
                container = segments[0].transform.parent;
                segmentsContainer = container;
            }
            if (container == null) return;

            segments.RemoveAll(s => s == null);

            HorizontalLayoutGroup layout = container.GetComponent<HorizontalLayoutGroup>();
            if (layout != null)
            {
                layout.spacing = segmentSpacing;
            }

            // Cria blocos extra se segmentCount aumentou
            Sprite refFill = ResolveToneSprite(activeTone);
            while (segments.Count < segmentCount)
            {
                GameObject segGo = new GameObject($"Segment_{segments.Count}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                segGo.transform.SetParent(container, false);
                Image img = segGo.GetComponent<Image>();
                img.raycastTarget = false;
                img.type = Image.Type.Sliced;
                img.sprite = emptySegmentSprite != null ? emptySegmentSprite : refFill;
                segments.Add(img);
            }

            // Ativa exatamente segmentCount blocos e oculta excedentes
            for (int i = 0; i < segments.Count; i++)
            {
                if (segments[i] != null)
                {
                    segments[i].gameObject.SetActive(i < segmentCount);
                    segments[i].raycastTarget = false;
                }
            }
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

            int totalSegments = Mathf.Min(segmentCount, segments.Count);
            if (totalSegments <= 0) return;

            float ratio = (float)_current / _max;
            int filledCount = _current <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(ratio * totalSegments), 1, totalSegments);
            Sprite activeSprite = ResolveToneSprite(activeTone);
            Color fillTint = ResolveToneColor(activeTone);

            for (int i = 0; i < segments.Count; i++)
            {
                Image seg = segments[i];
                if (seg == null) continue;
                bool activeSlot = i < totalSegments;
                seg.gameObject.SetActive(activeSlot);
                if (!activeSlot) continue;

                bool filled = i < filledCount;
                seg.sprite = filled ? activeSprite : (emptySegmentSprite != null ? emptySegmentSprite : activeSprite);
                seg.color = filled ? fillTint : emptyBlockColor;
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

        private Color ResolveToneColor(ProgressBarTone tone)
        {
            bool hasSprite = ResolveToneSprite(tone) != null;
            return tone switch
            {
                ProgressBarTone.Ruby => hasSprite ? Color.white : rubyBlockColor,
                ProgressBarTone.Clay => criticalBlockColor,
                ProgressBarTone.Amber => amberBlockColor,
                ProgressBarTone.Gold => MolimoPalette.ChampagneGold,
                _ => hasSprite ? oliveBlockColor : oliveBlockColor
            };
        }
    }
}
