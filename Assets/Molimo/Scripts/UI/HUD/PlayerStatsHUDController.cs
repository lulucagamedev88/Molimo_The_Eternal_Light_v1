using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Ponte de produção entre os sistemas reais de Kim e o novo HUD do UI Kit.
    /// Mantém o componente antigo como ponto de entrada da cena Core, mas substitui
    /// a apresentação antiga pelo prefab oficial Molimo_HUD.
    /// </summary>
    public class PlayerStatsHUDController : MonoBehaviour
    {
        // Referências antigas mantidas para preservar os dados serializados da cena Core.
        [Header("Legacy references (kept for scene migration)")]
        [SerializeField] private PlayerHealth health;
        [SerializeField] private MolimoHealthContainer healthContainer;
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image staminaFillImage;
        [SerializeField] private Image[] healLayerFillImages;
        [SerializeField] private Image containerFillImage;
        [SerializeField] private float barChangeSpeed = 2f;
        [SerializeField] private bool instantDrain = true;
        [SerializeField] private bool enableHealthAlerts = true;
        [SerializeField] private float alertThreshold = 30f;
        [SerializeField] private float criticalThreshold = 25f;
        [SerializeField] private float severThreshold = 10f;
        [SerializeField] private float terminalThreshold = 5f;

        [Header("New HUD")]
        [SerializeField] private string hudResourceName = "Molimo_HUD";
        [SerializeField] private bool hideLegacyCanvasAfterSuccessfulSpawn = true;

        private MolimoHudController hud;
        private GameObject hudInstance;
        private Canvas legacyCanvas;
        private GraphicRaycaster legacyRaycaster;
        private readonly HashSet<IEnemyHealthUI> trackedEnemies = new HashSet<IEnemyHealthUI>();
        private Coroutine enemyScanRoutine;

        private void Awake()
        {
            legacyCanvas = GetComponent<Canvas>();
            legacyRaycaster = GetComponent<GraphicRaycaster>();

            GameObject prefab = Resources.Load<GameObject>(hudResourceName);
            if (prefab == null)
            {
                Debug.LogError("[Molimo HUD] Não foi possível carregar Resources/" + hudResourceName +
                               ". O HUD antigo foi mantido ativo.", this);
                return;
            }

            Transform parent = transform.parent;
            hudInstance = Instantiate(prefab, parent, false);
            hud = hudInstance.GetComponentInChildren<MolimoHudController>(true);

            if (hud == null)
            {
                Debug.LogError("[Molimo HUD] O prefab carregado não contém MolimoHudController. " +
                               "O HUD antigo foi mantido ativo.", hudInstance);
                Destroy(hudInstance);
                hudInstance = null;
                return;
            }

            Canvas newCanvas = hudInstance.GetComponent<Canvas>();
            if (newCanvas == null)
                newCanvas = hudInstance.GetComponentInChildren<Canvas>(true);

            if (newCanvas != null)
                newCanvas.sortingOrder = Mathf.Max(newCanvas.sortingOrder, legacyCanvas != null ? legacyCanvas.sortingOrder + 1 : 1);

            if (hideLegacyCanvasAfterSuccessfulSpawn)
            {
                if (legacyCanvas != null) legacyCanvas.enabled = false;
                if (legacyRaycaster != null) legacyRaycaster.enabled = false;
            }
        }

        private void Start()
        {
            if (health == null)
                health = FindFirstObjectByType<PlayerHealth>();

            if (health != null)
            {
                health.OnHealthChanged += HandleHealthChanged;
                health.OnStaminaChanged += HandleStaminaChanged;
                health.OnDeath += HandlePlayerDeath;
                PushCurrentPlayerStats();
            }
            else
            {
                Debug.LogWarning("[Molimo HUD] PlayerHealth não foi encontrado. " +
                                 "O novo HUD será mantido, mas aguarda a referência de Kim.", this);
            }

            if (hud != null)
            {
                MolimoSpecialChargeBar charge = hud.SpecialChargeBar;
                if (charge != null)
                    charge.SetChargeImmediate(0, charge.RequiredDefeats);

                hud.SetCondition("GUARDIÃ", MolimoPalette.ChampagneGold);
                hud.SetInteractionPrompt(string.Empty);
                hud.SetRegion(string.Empty, string.Empty);
                hud.SetStance("Equilibrada");
                hud.RefreshSpecialStatusWidget();
            }

            MolimoEnemyDefeatEvents.EnemyDefeated += HandleEnemyDefeated;
            enemyScanRoutine = StartCoroutine(TrackEnemyDefeats());
        }

        private void PushCurrentPlayerStats()
        {
            if (hud == null || health == null) return;

            hud.SetVitality(Mathf.RoundToInt(health.CurrentHealth), Mathf.RoundToInt(health.MaxHealth));
            hud.SetStamina(Mathf.RoundToInt(health.CurrentStamina), Mathf.RoundToInt(health.MaxStamina));
        }

        private void HandleHealthChanged(float current, float maximum)
        {
            if (hud != null)
                hud.SetVitality(Mathf.RoundToInt(current), Mathf.RoundToInt(maximum));
        }

        private void HandleStaminaChanged(float current, float maximum)
        {
            if (hud != null)
                hud.SetStamina(Mathf.RoundToInt(current), Mathf.RoundToInt(maximum));
        }

        private void HandlePlayerDeath()
        {
            if (hud != null)
                hud.SetVitality(0, Mathf.Max(1, Mathf.RoundToInt(health != null ? health.MaxHealth : 100f)));
        }

        private IEnumerator TrackEnemyDefeats()
        {
            WaitForSeconds wait = new WaitForSeconds(0.35f);
            while (true)
            {
                DiscoverEnemyHealthComponents();
                yield return wait;
            }
        }

        private void DiscoverEnemyHealthComponents()
        {
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (!(behaviours[i] is IEnemyHealthUI enemy) || trackedEnemies.Contains(enemy))
                    continue;

                trackedEnemies.Add(enemy);
                if (enemy.CurrentHealth > 0f)
                    enemy.OnDeath += HandleTrackedEnemyDeath;
            }
        }

        private void HandleTrackedEnemyDeath()
        {
            if (hud != null)
                hud.RegisterEnemyDefeated();
        }

        private void HandleEnemyDefeated(GameObject defeatedEnemy)
        {
            if (hud != null)
                hud.RegisterEnemyDefeated();
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnHealthChanged -= HandleHealthChanged;
                health.OnStaminaChanged -= HandleStaminaChanged;
                health.OnDeath -= HandlePlayerDeath;
            }

            foreach (IEnemyHealthUI enemy in trackedEnemies)
            {
                if (enemy != null)
                    enemy.OnDeath -= HandleTrackedEnemyDeath;
            }

            MolimoEnemyDefeatEvents.EnemyDefeated -= HandleEnemyDefeated;
            trackedEnemies.Clear();

            if (enemyScanRoutine != null)
                StopCoroutine(enemyScanRoutine);
        }
    }
}

namespace MolimoByLulucaGameDev
{
    /// <summary>Evento comum para inimigos que ainda não implementam IEnemyHealthUI.</summary>
    public static class MolimoEnemyDefeatEvents
    {
        public static event System.Action<GameObject> EnemyDefeated;

        public static void ReportDefeat(GameObject defeatedEnemy)
        {
            EnemyDefeated?.Invoke(defeatedEnemy);
        }
    }
}
