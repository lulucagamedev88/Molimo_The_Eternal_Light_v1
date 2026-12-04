using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Barra de vida de mundo GLOBAL para qualquer inimigo que implemente IEnemyHealthUI
    /// (SatanoController, KankroptController e futuros humanoids/spiders). Sem acoplamento
    /// ao tipo concreto: resolve o controller pelo contrato de vida, no Inspector ou nos parents.
    /// </summary>
    public class EnemyHealthUIController : MonoBehaviour
    {
        [Header("references of the UI")]
        [Tooltip("Imagem da barra de vida que se esgota (Image Type deve ser Filled).")]
        [SerializeField] private Image healthFillImage;

        [Tooltip("Controller do inimigo (SatanoController, KankroptController ou qualquer IEnemyHealthUI). " +
                 "Podes arrastar o COMPONENTE do Inspector OU o GameObject da Hierarchy (ele encontra o " +
                 "controller sozinho). Se vazio, procura na hierarquia da UI.")]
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

        private IEnemyHealthUI enemyHealth;

        private void Awake()
        {
            ResolveEnemy();

            ResolveCamera();

            if (healthFillImage == null)
                Debug.LogWarning($"[EnemyHealthUI] '{name}': healthFillImage não atribuído. " +
                                 "Arrasta a Image da barra no Inspector.");

            if (healthFillImage != null && healthFillImage.type != Image.Type.Filled)
                Debug.LogWarning($"[EnemyHealthUI] '{name}': a Image '{healthFillImage.name}' " +
                                 "não está com Image Type = Filled — o fillAmount não vai ter efeito visual!");

            if (enemyHealth == null)
                Debug.LogWarning($"[EnemyHealthUI] nenhum IEnemyHealthUI (SatanoController, KankroptController, " +
                                 $"...) encontrado a partir de '{name}'. A barra não vai atualizar.");
        }

        // Aceita: (1) o componente exato (KankroptController/SatanoController) arrastado no Inspector,
        // (2) o GameObject arrastado da Hierarchy (entra como Transform — procura o contrato no GO e
        // na hierarquia dele), ou (3) vazio — resolve pela própria hierarquia da UI. Funciona com
        // qualquer inimigo atual ou futuro que implemente IEnemyHealthUI.
        private void ResolveEnemy()
        {
            enemyHealth = enemyComponent as IEnemyHealthUI;

            if (enemyHealth == null && enemyComponent != null)
            {
                // O campo guarda qualquer Component (ex.: Transform do GO arrastado).
                // Procura o contrato no mesmo GameObject e depois na hierarquia dele.
                enemyHealth = enemyComponent.GetComponent<IEnemyHealthUI>();

                if (enemyHealth == null)
                    enemyHealth = enemyComponent.GetComponentInParent<IEnemyHealthUI>();

                if (enemyHealth == null)
                    enemyHealth = enemyComponent.GetComponentInChildren<IEnemyHealthUI>();
            }

            if (enemyHealth == null)
                enemyHealth = GetComponentInParent<IEnemyHealthUI>();

            if (enemyHealth == null)
                enemyHealth = GetComponentInChildren<IEnemyHealthUI>();
        }

        private void OnEnable()
        {
            if (enemyHealth == null) return;

            enemyHealth.OnHealthChanged += UpdateHealthBar;
            enemyHealth.OnDeath += HandleEnemyDeath;
        }

        private void Start()
        {
            // Sincronização inicial aqui (e não no OnEnable): o Start corre depois de TODOS os Awake,
            // garantindo que CurrentHealth do controller já está definida (evita barra a começar em 0).
            if (enemyHealth != null)
                UpdateHealthBar(enemyHealth.CurrentHealth, enemyHealth.MaxHealth);
        }

        private void OnDisable()
        {
            if (enemyHealth == null) return;

            enemyHealth.OnHealthChanged -= UpdateHealthBar;
            enemyHealth.OnDeath -= HandleEnemyDeath;
        }

        private void LateUpdate()
        {
            if (!billboardToCamera) return;

            ResolveCamera();

            if (mainCamera != null)
                transform.rotation = mainCamera.transform.rotation;
        }

        private void ResolveCamera()
        {
            if (mainCamera != null) return;
            mainCamera = Camera.main;
        }

        private void UpdateHealthBar(float currentHealth, float maxHealth)
        {
            float fillAmount = maxHealth > 0f
                ? Mathf.Clamp01(currentHealth / maxHealth)
                : 0f;

            if (debugLogs)
                Debug.Log($"[EnemyHealthUI] Evento recebido de '{(enemyComponent != null ? enemyComponent.name : "?")}': " +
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
