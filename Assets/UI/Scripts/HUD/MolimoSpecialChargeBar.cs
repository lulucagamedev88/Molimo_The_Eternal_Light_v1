using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de Carga da Habilidade Especial de Kim.
    /// REGRA FUNDAMENTAL: A carga só aumenta mediante derrota confirmada de um inimigo.
    /// </summary>
    public class MolimoSpecialChargeBar : MonoBehaviour
    {
        [Header("Configuração da Regra")]
        [SerializeField] [Min(1)] private int requiredDefeats = 10;
        [SerializeField] [Min(0)] private int currentDefeats = 6;

        [Header("Referências Visuais")]
        [SerializeField] private Image fillImage;
        [SerializeField] private Image ornamentalFrameImage;
        [SerializeField] private Image readyCrestIcon;
        [SerializeField] private TMP_Text counterText;
        [SerializeField] private TMP_Text stateLabelText;
        [SerializeField] private GameObject readyHighlightOverlay;

        [Header("Cores & Animação")]
        [SerializeField] private Color chargingFrameColor = new Color(0.788f, 0.620f, 0.298f, 1f);
        [SerializeField] private Color readyFrameColor = new Color(0.957f, 0.937f, 0.894f, 1f);
        [SerializeField] private float readyFlourishDuration = 0.65f;

        private Coroutine _flourishRoutine;

        public int RequiredDefeats => requiredDefeats;
        public int CurrentDefeats => currentDefeats;
        public bool IsReady => currentDefeats >= requiredDefeats;

        public event Action<int, int> OnChargeChanged;
        public event Action OnSpecialReady;
        public event Action OnSpecialConsumed;

        private void Awake()
        {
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
            currentDefeats = Mathf.Clamp(currentDefeats + 1, 0, requiredDefeats);
            RefreshVisuals();
            OnChargeChanged?.Invoke(currentDefeats, requiredDefeats);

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
            OnChargeChanged?.Invoke(currentDefeats, requiredDefeats);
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
            float normalized = Mathf.Clamp01((float)currentDefeats / Mathf.Max(1, requiredDefeats));

            if (fillImage != null)
            {
                fillImage.fillAmount = normalized;
                fillImage.color = IsReady ? MolimoPalette.RoyalIvory : MolimoPalette.ChampagneGold;
            }

            if (counterText != null)
            {
                counterText.text = $"{currentDefeats} / {requiredDefeats}";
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
