using System.Collections;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador utilitário de animações discretas da interface (pulso do cursor, revelação de painéis
    /// e destaque da Habilidade Especial) sem suavizações incompatíveis com Pixel Art.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIAnimationController : MonoBehaviour
    {
        public enum PresetMode
        {
            None = 0,
            CaretBlink = 1,
            PanelReveal = 2,
            SpecialReadyFlourish = 3
        }

        [Header("Configuração")]
        [SerializeField] private PresetMode mode = PresetMode.None;
        [SerializeField] private Animator targetAnimator;
        [SerializeField] private CanvasGroup targetCanvasGroup;
        [SerializeField] private float cycleIntervalSeconds = 0.55f;
        [SerializeField] private float revealDurationSeconds = 0.16f;

        private Coroutine _activeRoutine;

        private void OnEnable()
        {
            if (targetAnimator != null && targetAnimator.runtimeAnimatorController != null)
            {
                targetAnimator.enabled = true;
                return;
            }

            if (mode == PresetMode.CaretBlink)
            {
                StartSafeRoutine(CaretBlinkLoop());
            }
            else if (mode == PresetMode.PanelReveal)
            {
                PlayPanelReveal();
            }
        }

        private void OnDisable()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
        }

        /// <summary>
        /// Executa a revelação limpa de um painel (0 -> 1 alpha) em tempo real não escalado.
        /// </summary>
        public void PlayPanelReveal()
        {
            if (targetCanvasGroup == null) targetCanvasGroup = GetComponent<CanvasGroup>();
            if (targetCanvasGroup == null) return;
            StartSafeRoutine(PanelRevealRoutine());
        }

        /// <summary>
        /// Dispara um destaque discreto quando a Habilidade Especial atinge 100% da carga.
        /// </summary>
        public void PlaySpecialReadyFlourish()
        {
            if (!gameObject.activeInHierarchy) return;
            if (targetAnimator != null && targetAnimator.runtimeAnimatorController != null)
            {
                targetAnimator.SetTrigger("SpecialReady");
                return;
            }
            StartSafeRoutine(FlourishRoutine());
        }

        private void StartSafeRoutine(IEnumerator routine)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(routine);
        }

        private IEnumerator CaretBlinkLoop()
        {
            if (targetCanvasGroup == null) targetCanvasGroup = GetComponent<CanvasGroup>();
            bool visible = true;
            while (true)
            {
                if (targetCanvasGroup != null)
                {
                    targetCanvasGroup.alpha = visible ? 1f : 0.18f;
                }
                visible = !visible;
                yield return new WaitForSecondsRealtime(Mathf.Max(0.15f, cycleIntervalSeconds));
            }
        }

        private IEnumerator PanelRevealRoutine()
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, revealDurationSeconds);
            targetCanvasGroup.alpha = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                targetCanvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            targetCanvasGroup.alpha = 1f;
            _activeRoutine = null;
        }

        private IEnumerator FlourishRoutine()
        {
            RectTransform rt = transform as RectTransform;
            if (rt == null) yield break;
            rt.localScale = new Vector3(1.06f, 1.06f, 1f);
            yield return new WaitForSecondsRealtime(0.18f);
            rt.localScale = Vector3.one;
            _activeRoutine = null;
        }
    }
}
