using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de vida de boss (Zakar) em screen-space: fade-in no centro inferior do ecrã quando a
    /// batalha começa (ZakarBossController.OnEngage), fill suavizado e fade-out na morte.
    /// Diferente das barras de mundo dos inimigos comuns — não usa billboard nem posição na cabeça.
    /// Colocar num Canvas (overlay): root com CanvasGroup + Image de fill (âncoras bottom-center).
    /// </summary>
    public class ZakarBossHealthBarUI : MonoBehaviour
    {
        [Header("referências")]
        [Tooltip("Controller do boss (auto-resolvido na cena se vazio).")]
        [SerializeField] private ZakarBossController boss;

        [Tooltip("CanvasGroup da barra (controla o fade).")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("Image da barra (Image Type = Filled).")]
        [SerializeField] private Image fillImage;

        [Header("comportamento")]
        [Tooltip("Duração do fade-in quando a batalha começa.")]
        [SerializeField] private float fadeInDuration = 0.6f;

        [Tooltip("Espera após a morte antes do fade-out.")]
        [SerializeField] private float fadeOutDelay = 1.6f;

        [SerializeField] private float fadeOutDuration = 0.8f;

        [Tooltip("Velocidade de interpolação do fill (suaviza quedas de vida).")]
        [SerializeField] private float fillLerpSpeed = 10f;

        [Tooltip("Se ON, a barra esconde-se após a morte do boss.")]
        [SerializeField] private bool hideOnDeath = true;

        private float targetFill = 1f;
        private Coroutine fadeRoutine;

        private void Awake()
        {
            if (boss == null) boss = FindAnyObjectByType<ZakarBossController>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        private void OnEnable()
        {
            if (boss == null) return;

            boss.OnEngage += HandleEngage;
            boss.OnHealthChanged += HandleHealthChanged;
            boss.OnDeath += HandleDeath;

            // Boss já em combate quando a UI nasceu (cena recarregada, etc.) — mostra logo.
            if (boss.CurrentState != ZakarBossController.ZakarState.Idle)
                HandleEngage();
            targetFill = boss.MaxHealth > 0f ? boss.CurrentHealth / boss.MaxHealth : 1f;
        }

        private void OnDisable()
        {
            if (boss == null) return;

            boss.OnEngage -= HandleEngage;
            boss.OnHealthChanged -= HandleHealthChanged;
            boss.OnDeath -= HandleDeath;
        }

        private void Update()
        {
            if (fillImage != null)
                fillImage.fillAmount = Mathf.MoveTowards(fillImage.fillAmount, targetFill, fillLerpSpeed * Time.deltaTime);
        }

        private void HandleEngage()
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeRoutine(0f, fadeInDuration, 1f));
        }

        private void HandleHealthChanged(float current, float max)
        {
            targetFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void HandleDeath()
        {
            targetFill = 0f;
            if (!hideOnDeath) return;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeRoutine(fadeOutDelay, fadeOutDuration, 0f));
        }

        private IEnumerator FadeRoutine(float delay, float duration, float targetAlpha)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (canvasGroup == null) yield break;

            float start = canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(start, targetAlpha, duration > 0f ? elapsed / duration : 1f);
                yield return null;
            }
            canvasGroup.alpha = targetAlpha;
        }
    }
}
