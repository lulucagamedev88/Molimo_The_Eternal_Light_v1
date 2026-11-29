using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de vida de mundo para inimigos humanoides (Satanon e futuros humanoids baseados
    /// no SatanoController). Réplica genérica do EnemySpiderHealthUIController, sem acoplamento
    /// à EnemySpiderAI.
    /// </summary>
    public class EnemyHealthUIController : MonoBehaviour
    {
        [Header("references of the UI")]
        [Tooltip("Imagem da barra de vida que se esgota (Image Type deve ser Filled).")]
        [SerializeField] private Image healthFillImage;

        [Tooltip("Referência ao SatanoController do inimigo. Se vazio, procura nos parents.")]
        [SerializeField] private SatanoController enemy;

        [Header("settings of display")]
        [Tooltip("Roda o Canvas para estar sempre virado para a câmara principal.")]
        [SerializeField] private bool billboardToCamera = true;

        [Tooltip("Esconde a barra quando a vida do inimigo está cheia (100%).")]
        [SerializeField] private bool hideWhenFullHealth = false;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private Camera mainCamera;

        private void Awake()
        {
            if (enemy == null)
                enemy = GetComponentInParent<SatanoController>();

            mainCamera = Camera.main;

            if (healthFillImage == null)
                Debug.LogWarning($"[EnemyHealthUI] '{name}': healthFillImage não atribuído. " +
                                 "Arrasta a Image da barra no Inspector.");

            if (healthFillImage != null && healthFillImage.type != Image.Type.Filled)
                Debug.LogWarning($"[EnemyHealthUI] '{name}': a Image '{healthFillImage.name}' " +
                                 "não está com Image Type = Filled — o fillAmount não vai ter efeito visual!");

            if (enemy == null)
                Debug.LogWarning($"[EnemyHealthUI] nenhum SatanoController encontrado em " +
                                 $"'{name}'. A barra não vai atualizar.");
        }

        private void OnEnable()
        {
            if (enemy == null) return;

            enemy.OnHealthChanged += UpdateHealthBar;
            enemy.OnDeath += HandleEnemyDeath;
        }

        private void Start()
        {
            // Sincronização inicial aqui (e não no OnEnable): o Start corre depois de TODOS os Awake,
            // garantindo que currentHealth do SatanoController já está definida (evita barra a começar em 0).
            if (enemy != null)
                UpdateHealthBar(enemy.CurrentHealth, enemy.MaxHealth);
        }

        private void OnDisable()
        {
            if (enemy == null) return;

            enemy.OnHealthChanged -= UpdateHealthBar;
            enemy.OnDeath -= HandleEnemyDeath;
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
                Debug.Log($"[EnemyHealthUI] Evento recebido de '{(enemy != null ? enemy.name : "?")}': " +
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
