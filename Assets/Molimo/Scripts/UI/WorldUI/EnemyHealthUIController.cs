using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de vida de mundo para inimigos humanoides (Satanon, Kankropt e futuros
    /// humanoids baseados na réplica do SatanoController). Réplica genérica do
    /// EnemySpiderHealthUIController, sem acoplamento à EnemySpiderAI.
    /// Aceita qualquer controller de inimigo que exponha OnHealthChanged/OnDeath/
    /// CurrentHealth/MaxHealth (SatanoController ou KankroptController).
    /// </summary>
    public class EnemyHealthUIController : MonoBehaviour
    {
        [Header("references of the UI")]
        [Tooltip("Imagem da barra de vida que se esgota (Image Type deve ser Filled).")]
        [SerializeField] private Image healthFillImage;

        [Tooltip("Controller do inimigo (SatanoController ou KankroptController). Se vazio, " +
                 "procura nos parents. A barra atualiza pelos eventos OnHealthChanged/OnDeath.")]
        [FormerlySerializedAs("enemy")]
        [SerializeField] private Component enemyComponent;

        [Header("settings of display")]
        [Tooltip("Roda o Canvas para estar sempre virado para a câmara principal.")]
        [SerializeField] private bool billboardToCamera = true;

        [Tooltip("Esconde a barra quando a vida do inimigo está cheia (100%).")]
        [SerializeField] private bool hideWhenFullHealth = false;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private Camera mainCamera;

        private SatanoController satanon;
        private KankroptController kankropt;

        private bool HasEnemy => satanon != null || kankropt != null;
        private string EnemyName => satanon != null ? satanon.name : kankropt != null ? kankropt.name : "?";
        private float CurrentHealth => satanon != null ? satanon.CurrentHealth : kankropt != null ? kankropt.CurrentHealth : 0f;
        private float MaxHealth => satanon != null ? satanon.MaxHealth : kankropt != null ? kankropt.MaxHealth : 0f;

        private void Awake()
        {
            ResolveEnemy();

            mainCamera = Camera.main;

            if (healthFillImage == null)
                Debug.LogWarning($"[EnemyHealthUI] '{name}': healthFillImage não atribuído. " +
                                 "Arrasta a Image da barra no Inspector.");

            if (healthFillImage != null && healthFillImage.type != Image.Type.Filled)
                Debug.LogWarning($"[EnemyHealthUI] '{name}': a Image '{healthFillImage.name}' " +
                                 "não está com Image Type = Filled — o fillAmount não vai ter efeito visual!");

            if (!HasEnemy)
                Debug.LogWarning($"[EnemyHealthUI] nenhum SatanoController ou KankroptController encontrado em " +
                                 $"'{name}'. A barra não vai atualizar.");
            else if (enemyComponent != null && satanon == null && kankropt == null)
                Debug.LogWarning($"[EnemyHealthUI] '{enemyComponent.name}' não é um SatanoController nem um " +
                                 "KankroptController — arrasta o componente correto do inimigo.", this);
        }

        // Aceita o componente arrastado no Inspector (SatanoController ou KankroptController) ou
        // resolve nos parents. Tenta o Satanon primeiro e o Kankropt depois — nunca os dois ao mesmo tempo.
        private void ResolveEnemy()
        {
            satanon = enemyComponent as SatanoController;
            if (satanon == null)
                satanon = GetComponentInParent<SatanoController>();

            if (satanon != null)
            {
                kankropt = null;
                return;
            }

            kankropt = enemyComponent as KankroptController;
            if (kankropt == null)
                kankropt = GetComponentInParent<KankroptController>();
        }

        private void OnEnable()
        {
            if (satanon != null)
            {
                satanon.OnHealthChanged += UpdateHealthBar;
                satanon.OnDeath += HandleEnemyDeath;
            }

            if (kankropt != null)
            {
                kankropt.OnHealthChanged += UpdateHealthBar;
                kankropt.OnDeath += HandleEnemyDeath;
            }
        }

        private void Start()
        {
            // Sincronização inicial aqui (e não no OnEnable): o Start corre depois de TODOS os Awake,
            // garantindo que currentHealth do controller já está definida (evita barra a começar em 0).
            if (HasEnemy)
                UpdateHealthBar(CurrentHealth, MaxHealth);
        }

        private void OnDisable()
        {
            if (satanon != null)
            {
                satanon.OnHealthChanged -= UpdateHealthBar;
                satanon.OnDeath -= HandleEnemyDeath;
            }

            if (kankropt != null)
            {
                kankropt.OnHealthChanged -= UpdateHealthBar;
                kankropt.OnDeath -= HandleEnemyDeath;
            }
        }

        private void LateUpdate()
        {
            if (billboardToCamera && mainCamera != null)
            {
                transform.rotation = mainCamera.transform.rotation;
            }
        }

        private void UpdateHealthBar(float currentHealth, float maxHealth)
        {
            float fillAmount = maxHealth > 0f
                ? Mathf.Clamp01(currentHealth / maxHealth)
                : 0f;

            if (debugLogs)
                Debug.Log($"[EnemyHealthUI] Evento recebido de '{EnemyName}': " +
                          $"{currentHealth}/{maxHealth} (fill={fillAmount:F2})");

            if (healthFillImage == null) return;

            healthFillImage.fillAmount = fillAmount;

            if (hideWhenFullHealth)
            {
                bool isFull = currentHealth >= maxHealth;

                if (healthFillImage.transform.parent != null)
                    healthFillImage.transform.parent.gameObject.SetActive(!isFull);
                else
                    healthFillImage.enabled = !isFull;
            }
        }

        private void HandleEnemyDeath()
        {
            if (debugLogs)
                Debug.Log($"[EnemyHealthUI] {name} — morte detetada. A esconder a UI.");

            gameObject.SetActive(false);
        }
    }
}
