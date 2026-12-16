using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de vida do Boss Zakar (na Core). Fade IN quando o Player entra no
    /// perímetro do Zakar; fade OUT quando o Zakar morre (e, opcionalmente, quando
    /// o Player sai do perímetro). O preenchimento usa a Image Filled do Fill.
    /// Liga-se ao ZakarBossController pelos eventos IEnemyHealthUI.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    [AddComponentMenu("Molimo/UI/Zakar Boss Health Bar UI")]
    public class ZakarBossHealthBarUI : MonoBehaviour
    {
        [Header("=== alvo ===")]
        [Tooltip("ZakarBossController observado (auto-resolvido se vazio).")]
        [SerializeField] private ZakarBossController boss;
        [Tooltip("Raio do perímetro do Zakar: o Player entra nele e a barra faz fade in.")]
        [SerializeField, Min(0.5f)] private float barShowRadius = 12f;
        [Tooltip("Velocidade do fade (alpha por segundo).")]
        [SerializeField, Min(0.1f)] private float fadeSpeed = 3f;
        [Tooltip("ON: a barra também faz fade out quando o Player sai do perímetro.")]
        [SerializeField] private bool hideWhenPlayerLeaves = true;

        [Header("=== referências (auto-resolvidas) ===")]
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image fill;

        private Transform player;
        private float nextPlayerResolveTime;
        private bool bossDead;
        private bool shownOnce;
        private float nextBossResolveTime;

        private void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            ResolveFillImage();
        }

        /// <summary>
        /// Resolve the actual fill image instead of accidentally selecting the
        /// background/border image based on hierarchy order.
        /// </summary>
        private void ResolveFillImage()
        {
            if (fill != null) return;

            Image[] images = GetComponentsInChildren<Image>(true);
            // Prefer a Filled Image named Fill (or HealthFill), regardless of hierarchy order.
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] == null) continue;
                string imageName = images[i].name;
                if (images[i].type == Image.Type.Filled &&
                    (imageName.Equals("Fill", System.StringComparison.OrdinalIgnoreCase) ||
                     imageName.Equals("HealthFill", System.StringComparison.OrdinalIgnoreCase)))
                {
                    fill = images[i];
                    return;
                }
            }

            // Otherwise prefer any Filled Image before falling back to the first Image.
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null && images[i].type == Image.Type.Filled)
                {
                    fill = images[i];
                    return;
                }
            }

            if (images.Length > 0) fill = images[0];
        }

        private void Start()
        {
            if (group != null) group.alpha = 0f;
            TryBindBoss();
        }

        private void OnDestroy()
        {
            UnbindBoss();
        }

        private void TryBindBoss()
        {
            if (boss != null && boss.gameObject.activeInHierarchy) return;
            if (Time.unscaledTime < nextBossResolveTime) return;

            nextBossResolveTime = Time.unscaledTime + 0.5f;
            UnbindBoss();

            boss = FindAnyObjectByType<ZakarBossController>();
            if (boss == null) return;

            bossDead = !boss.IsAlive;
            boss.OnHealthChanged += HandleHealthChanged;
            boss.OnDeath += HandleDeath;
            HandleHealthChanged(boss.CurrentHealth, boss.MaxHealth);
        }

        private void UnbindBoss()
        {
            if (boss != null)
            {
                boss.OnHealthChanged -= HandleHealthChanged;
                boss.OnDeath -= HandleDeath;
            }
            boss = null;
        }

        private void Update()
        {
            ResolvePlayerThrottled();
            TryBindBoss();

            // Keep the visual value synchronized with the authoritative boss health.
            // This also recovers automatically if an event was missed or binding happened late.
            if (!bossDead && boss != null && boss.IsAlive)
                HandleHealthChanged(boss.CurrentHealth, boss.MaxHealth);

            bool inRange = false;
            if (!bossDead && player != null && boss != null && boss.IsAlive &&
                boss.gameObject.activeInHierarchy)
            {
                Vector3 delta = player.position - boss.transform.position;
                float radius = barShowRadius;
                inRange = delta.x * delta.x + delta.z * delta.z <= radius * radius;
            }

            bool wantShow = inRange || (!bossDead && !hideWhenPlayerLeaves && shownOnce);
            FadeTowards(wantShow ? 1f : 0f);
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (fill == null) return;
            fill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void HandleDeath()
        {
            bossDead = true;
            shownOnce = false;
        }

        private void FadeTowards(float target)
        {
            if (group == null) return;
            if (target > 0f) shownOnce = true;
            float speed = fadeSpeed * Time.unscaledDeltaTime;
            group.alpha = Mathf.MoveTowards(group.alpha, target, speed);
        }

        private void ResolvePlayerThrottled()
        {
            if (Time.unscaledTime < nextPlayerResolveTime) return;
            nextPlayerResolveTime = Time.unscaledTime + 0.5f;

            if (player != null && !player.gameObject.activeInHierarchy) player = null;
            if (player == null)
            {
                PlayerBrain brain = FindAnyObjectByType<PlayerBrain>();
                if (brain != null) player = brain.transform;
            }
        }
    }
}
