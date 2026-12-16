using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de Carga da Habilidade Especial de Kim em blocos discretos configuráveis (5 por padrão na demo).
    /// REGRA FUNDAMENTAL: A carga só aumenta mediante derrota confirmada de um inimigo.
    /// </summary>
    public class MolimoSpecialChargeBar : MonoBehaviour
    {
        [Header("Configuração da Regra")]
        [SerializeField] [Min(1)] private int requiredDefeats = 5;
        [SerializeField] [Min(0)] private int currentDefeats = 3;
        [SerializeField] [Min(1)] private int segmentCount = 5;

        [Header("Blocos Discretos & Referências Visuais")]
        [SerializeField] private Transform segmentsContainer;
        [SerializeField] private List<Image> segments = new List<Image>();
        [SerializeField] private Sprite filledSegmentSprite;
        [SerializeField] private Sprite emptySegmentSprite;
        [SerializeField] private Image fillImage; // Fallback legado opcional
        [SerializeField] private Image ornamentalFrameImage;
        [SerializeField] private Image readyCrestIcon;
        [SerializeField] private TMP_Text counterText;
        [SerializeField] private TMP_Text stateLabelText;
        [SerializeField] private GameObject readyHighlightOverlay;

        [Header("Cores & Animação")]
        [SerializeField] private Color chargingSegmentColor = new Color(0.910f, 0.804f, 0.541f, 1f); // Champagne Gold #E8CD8A
        [SerializeField] private Color readySegmentColor = new Color(0.957f, 0.937f, 0.894f, 1f);    // Royal Ivory #F4EFE4
        [SerializeField] private Color emptySegmentColor = new Color(0.118f, 0.098f, 0.078f, 0.92f);   // Obsidian #1E1914
        [SerializeField] private Color chargingFrameColor = new Color(0.788f, 0.620f, 0.298f, 1f);
        [SerializeField] private Color readyFrameColor = new Color(0.957f, 0.937f, 0.894f, 1f);
        [SerializeField] private float readyFlourishDuration = 0.65f;

        private Coroutine _flourishRoutine;

        public int RequiredDefeats => Mathf.Max(1, requiredDefeats);
        public int CurrentDefeats => currentDefeats;
        public int SegmentCount => Mathf.Max(1, segmentCount);
        public bool IsReady => currentDefeats >= RequiredDefeats;

        public event Action<int, int> OnChargeChanged;
        public event Action OnSpecialReady;
        public event Action OnSpecialConsumed;

        private void Awake()
        {
            EnsureSegmentsMatchCount();
            RefreshVisuals();
        }

        private void OnValidate()
        {
            segmentCount = Mathf.Max(1, segmentCount);
            requiredDefeats = Mathf.Max(1, requiredDefeats);
            if (!Application.isPlaying && segments != null && segments.Count > 0)
            {
                RefreshVisuals();
            }
        }

        public void ConfigureSegments(List<Image> segs, Sprite filledSprite = null, Sprite emptySprite = null)
        {
            segments = segs ?? new List<Image>();
            if (segments.Count > 0)
            {
                segmentCount = segments.Count;
                if (segmentsContainer == null && segments[0] != null)
                {
                    segmentsContainer = segments[0].transform.parent;
                }
            }
            if (filledSprite != null) filledSegmentSprite = filledSprite;
            if (emptySprite != null) emptySegmentSprite = emptySprite;
            RefreshVisuals();
        }

        public void SetSegmentCount(int newCount)
        {
            segmentCount = Mathf.Max(1, newCount);
            EnsureSegmentsMatchCount();
            RefreshVisuals();
        }

        /// <summary>
        /// Único ponto de incremento válido: chamado apenas quando um inimigo é derrotado por Kim.
        /// </summary>
        public void RegisterConfirmedEnemyDefeat()
        {
            if (IsReady)
            {
                return;
            }

            bool wasReady = IsReady;
            currentDefeats = Mathf.Clamp(currentDefeats + 1, 0, RequiredDefeats);
            RefreshVisuals();
            OnChargeChanged?.Invoke(currentDefeats, RequiredDefeats);

            if (!wasReady && IsReady)
            {
                PlayReadyFlourish();
                OnSpecialReady?.Invoke();
            }
        }

        /// <summary>
        /// Consome a carga apenas quando a habilidade especial for efetivamente utilizada.
        /// </summary>
        public bool TryConsumeSpecialSkill()
        {
            if (!IsReady)
            {
                return false;
            }

            currentDefeats = 0;
            if (_flourishRoutine != null)
            {
                StopCoroutine(_flourishRoutine);
                _flourishRoutine = null;
            }

            RefreshVisuals();
            OnChargeChanged?.Invoke(currentDefeats, RequiredDefeats);
            OnSpecialConsumed?.Invoke();
            return true;
        }

        public void SetRequiredDefeats(int newLimit)
        {
            bool wasReady = IsReady;
            requiredDefeats = Mathf.Max(1, newLimit);
            currentDefeats = Mathf.Clamp(currentDefeats, 0, requiredDefeats);
            RefreshVisuals();
            OnChargeChanged?.Invoke(currentDefeats, requiredDefeats);

            if (!wasReady && IsReady)
            {
                PlayReadyFlourish();
                OnSpecialReady?.Invoke();
            }
        }

        public void SetChargeImmediate(int defeats, int limit)
        {
            requiredDefeats = Mathf.Max(1, limit);
            currentDefeats = Mathf.Clamp(defeats, 0, requiredDefeats);
            RefreshVisuals();
            OnChargeChanged?.Invoke(currentDefeats, requiredDefeats);
        }

        public void RefreshVisuals()
        {
            float normalized = Mathf.Clamp01((float)currentDefeats / RequiredDefeats);

            int totalSegments = Mathf.Min(SegmentCount, segments.Count);
            if (totalSegments > 0)
            {
                int filledCount = IsReady
                    ? totalSegments
                    : (currentDefeats <= 0 ? 0 : Mathf.Clamp(Mathf.FloorToInt(normalized * totalSegments), 1, totalSegments - 1));

                Color activeColor = IsReady ? readySegmentColor : chargingSegmentColor;
                for (int i = 0; i < segments.Count; i++)
                {
                    Image seg = segments[i];
                    if (seg == null) continue;

                    bool activeSlot = i < totalSegments;
                    seg.gameObject.SetActive(activeSlot);
                    if (!activeSlot) continue;

                    bool isFilled = i < filledCount;
                    if (isFilled && filledSegmentSprite != null) seg.sprite = filledSegmentSprite;
                    else if (!isFilled && emptySegmentSprite != null) seg.sprite = emptySegmentSprite;

                    seg.color = isFilled ? activeColor : emptySegmentColor;
                }
            }
            else if (fillImage != null)
            {
                fillImage.fillAmount = normalized;
                fillImage.color = IsReady ? MolimoPalette.RoyalIvory : MolimoPalette.ChampagneGold;
            }

            if (counterText != null)
            {
                counterText.text = $"{currentDefeats} / {RequiredDefeats}";
                counterText.color = IsReady ? MolimoPalette.RoyalIvory : MolimoPalette.ChampagneGold;
            }

            if (stateLabelText != null)
            {
                stateLabelText.text = IsReady ? "DISPONÍVEL" : "EM CARREGAMENTO";
                stateLabelText.color = IsReady ? MolimoPalette.ChampagneGold : MolimoPalette.SandDust;
            }

            if (ornamentalFrameImage != null)
            {
                ornamentalFrameImage.color = IsReady ? readyFrameColor : chargingFrameColor;
            }

            if (readyCrestIcon != null)
            {
                readyCrestIcon.color = IsReady ? MolimoPalette.RoyalIvory : MolimoPalette.DeepBronze;
            }

            if (readyHighlightOverlay != null)
            {
                readyHighlightOverlay.SetActive(IsReady);
            }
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
            while (segments.Count < segmentCount)
            {
                GameObject segGo = new GameObject($"ChargeBlock_{segments.Count}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                segGo.transform.SetParent(container, false);
                Image img = segGo.GetComponent<Image>();
                img.raycastTarget = false;
                img.sprite = emptySegmentSprite != null ? emptySegmentSprite : filledSegmentSprite;
                segments.Add(img);
            }

            for (int i = 0; i < segments.Count; i++)
            {
                if (segments[i] != null)
                {
                    segments[i].gameObject.SetActive(i < segmentCount);
                    segments[i].raycastTarget = false;
                }
            }
        }

        private void PlayReadyFlourish()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_flourishRoutine != null) StopCoroutine(_flourishRoutine);
            _flourishRoutine = StartCoroutine(ReadyFlourishCoroutine());
        }

        private IEnumerator ReadyFlourishCoroutine()
        {
            float elapsed = 0f;
            while (elapsed < readyFlourishDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / readyFlourishDuration);
                float pulse = Mathf.Sin(t * Mathf.PI);

                if (readyCrestIcon != null)
                {
                    float scale = 1f + pulse * 0.16f;
                    readyCrestIcon.rectTransform.localScale = new Vector3(scale, scale, 1f);
                }

                if (ornamentalFrameImage != null)
                {
                    ornamentalFrameImage.color = Color.Lerp(readyFrameColor, MolimoPalette.ChampagneGold, pulse * 0.5f);
                }

                yield return null;
            }

            if (readyCrestIcon != null)
            {
                readyCrestIcon.rectTransform.localScale = Vector3.one;
            }
            RefreshVisuals();
            _flourishRoutine = null;
        }
    }
}
