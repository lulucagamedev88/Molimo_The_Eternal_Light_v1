using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Coordenador central do UI Kit de MOLIMO.
    /// Gere alternância entre painéis dentro do Gameplay UI (HUD, Map, Inventory, Equipment, Shop, Pause Menu),
    /// saldo de Aurum, nome da guardiã da sessão e eventos partilhados sem carregamentos desnecessários de Scenes.
    /// </summary>
    public class MolimoUIManager : MonoBehaviour
    {
        [Header("Base de Dados de Demonstração (Opcional para Teste Isolado)")]
        [SerializeField] private MolimoDemoDatabaseSO demoDatabase;

        [Header("Controladores dos Módulos")]
        [SerializeField] private MolimoHudController hudController;
        [SerializeField] private MolimoInventoryController inventoryController;
        [SerializeField] private MolimoEquipmentController equipmentController;
        [SerializeField] private MolimoShopController shopController;
        [SerializeField] private MolimoWorldMapController mapController;
        [SerializeField] private MolimoPauseMenuController pauseMenuController;

        [Header("Raízes dos Painéis Modulares")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private GameObject inventoryRoot;
        [SerializeField] private GameObject equipmentRoot;
        [SerializeField] private GameObject shopRoot;
        [SerializeField] private GameObject mapRoot;
        [SerializeField] private GameObject pauseMenuRoot;

        [Header("Sessão & Atalhos de Teclado")]
        [SerializeField] private TMP_Text playerNameBadgeText;
        [SerializeField] private bool enableGameplayHotkeys = true;

        [Header("Configuração Global das Veias do Reino")]
        [SerializeField] private bool veinsEnabled = true;

        private int _aurumBalance;

        public int AurumBalance => _aurumBalance;
        public bool VeinsEnabled => veinsEnabled;

        public event Action<int> OnAurumChanged;
        public event Action<bool> OnVeinsToggled;

        private void Awake()
        {
            if (demoDatabase != null)
            {
                InitializeFromDemoDatabase(demoDatabase);
            }
        }

        private void Start()
        {
            SyncSessionState();
            ShowHudOnly();
        }

        private void Update()
        {
            if (!enableGameplayHotkeys) return;

#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) HandleEscapeKey();
                else if (kb.mKey.wasPressedThisFrame) ToggleMap();
                else if (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) ToggleInventory();
                else if (kb.eKey.wasPressedThisFrame) ToggleEquipment();
                else if (kb.bKey.wasPressedThisFrame) ToggleShop();
            }

            var gp = UnityEngine.InputSystem.Gamepad.current;
            if (gp != null)
            {
                if (gp.buttonEast.wasPressedThisFrame) HandleEscapeKey();
                else if (gp.startButton.wasPressedThisFrame) TogglePauseMenu();
            }

            EnsureNavigationSelection();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) HandleEscapeKey();
            else if (Input.GetKeyDown(KeyCode.M)) ToggleMap();
            else if (Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Tab)) ToggleInventory();
            else if (Input.GetKeyDown(KeyCode.E)) ToggleEquipment();
            else if (Input.GetKeyDown(KeyCode.B)) ToggleShop();
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private void EnsureNavigationSelection()
        {
            EventSystem es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject != null) return;

            Selectable first = null;
            foreach (Selectable candidate in GetComponentsInChildren<Selectable>(true))
            {
                if (candidate.IsActive())
                {
                    first = candidate;
                    break;
                }
            }

            if (first != null) es.SetSelectedGameObject(first.gameObject);
        }
#endif

        private void OnEnable()
        {
            if (inventoryController != null)
            {
                inventoryController.OnItemEquipRequested += HandleEquipFromInventory;
                inventoryController.OnItemConsumed += HandleItemConsumed;
            }

            if (equipmentController != null)
            {
                equipmentController.OnActiveWeaponChanged += HandleActiveWeaponChanged;
            }

            if (pauseMenuController != null)
            {
                pauseMenuController.OnResumed += HandlePauseResumed;
            }

            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.OnSessionChanged += HandleSessionUpdated;
            }
        }

        private void OnDisable()
        {
            if (inventoryController != null)
            {
                inventoryController.OnItemEquipRequested -= HandleEquipFromInventory;
                inventoryController.OnItemConsumed -= HandleItemConsumed;
            }

            if (equipmentController != null)
            {
                equipmentController.OnActiveWeaponChanged -= HandleActiveWeaponChanged;
            }

            if (pauseMenuController != null)
            {
                pauseMenuController.OnResumed -= HandlePauseResumed;
            }

            if (GameSessionManager.Instance != null)
            {
                GameSessionManager.Instance.OnSessionChanged -= HandleSessionUpdated;
            }
        }

        public void SyncSessionState()
        {
            if (GameSessionManager.Instance == null) return;

            string pName = GameSessionManager.Instance.PlayerName;
            if (playerNameBadgeText != null && !string.IsNullOrWhiteSpace(pName))
            {
                playerNameBadgeText.text = pName;
            }

            if (GameSessionManager.Instance.HasActiveSave)
            {
                SetAurum(GameSessionManager.Instance.AurumBalance);
            }
        }

        public void InitializeFromDemoDatabase(MolimoDemoDatabaseSO database)
        {
            if (database == null) return;

            SetAurum(database.StartingAurum);

            if (inventoryController != null)
            {
                inventoryController.LoadFromSeeds(database.InitialInventory);
            }

            if (equipmentController != null)
            {
                equipmentController.LoadFromSeeds(database.InitialEquipment);
            }

            if (shopController != null)
            {
                shopController.LoadFromSeeds(database.InitialShopStock);
            }
        }

        public void SetAurum(int newBalance)
        {
            _aurumBalance = Mathf.Max(0, newBalance);
            OnAurumChanged?.Invoke(_aurumBalance);

            if (hudController != null)
            {
                hudController.SetAurum(_aurumBalance);
            }
        }

        public bool TrySpendAurum(int amount)
        {
            if (amount < 0 || _aurumBalance < amount)
            {
                return false;
            }

            SetAurum(_aurumBalance - amount);
            return true;
        }

        public void AddAurum(int amount)
        {
            if (amount <= 0) return;
            SetAurum(_aurumBalance + amount);
        }

        public void SetVeinsEnabled(bool enabled)
        {
            veinsEnabled = enabled;
            VeinsPatternController[] allVeins = GetComponentsInChildren<VeinsPatternController>(true);
            for (int i = 0; i < allVeins.Length; i++)
            {
                allVeins[i].SetPatternActive(enabled);
            }
            OnVeinsToggled?.Invoke(enabled);
        }

        public void ShowHudOnly()
        {
            SetActivePanel(hud: true, inventory: false, equipment: false, shop: false, map: false, pause: false);
            Time.timeScale = 1f;
        }

        public void ToggleInventory()
        {
            if (IsPaused()) return;
            bool next = inventoryRoot != null && !inventoryRoot.activeSelf;
            SetActivePanel(hud: true, inventory: next, equipment: false, shop: false, map: false, pause: false);
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Inventory_Open : UISoundId.UI_Inventory_Close);
        }

        public void ToggleEquipment()
        {
            if (IsPaused()) return;
            bool next = equipmentRoot != null && !equipmentRoot.activeSelf;
            SetActivePanel(hud: true, inventory: false, equipment: next, shop: false, map: false, pause: false);
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Panel_Open : UISoundId.UI_Panel_Close);
        }

        public void ToggleShop()
        {
            if (IsPaused()) return;
            bool next = shopRoot != null && !shopRoot.activeSelf;
            SetActivePanel(hud: true, inventory: false, equipment: false, shop: next, map: false, pause: false);
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Shop_Open : UISoundId.UI_Shop_Close);
        }

        public void ToggleMap()
        {
            if (IsPaused()) return;
            bool next = mapRoot != null && !mapRoot.activeSelf;
            SetActivePanel(hud: true, inventory: false, equipment: false, shop: false, map: next, pause: false);
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Map_Open : UISoundId.UI_Map_Close);
        }

        public void TogglePauseMenu()
        {
            bool next = pauseMenuRoot != null && !pauseMenuRoot.activeSelf;
            if (next)
            {
                SetActivePanel(hud: true, inventory: false, equipment: false, shop: false, map: false, pause: true);
                if (pauseMenuController != null)
                {
                    pauseMenuController.OpenPause();
                }
                else
                {
                    Time.timeScale = 0f;
                    UIAudioManager.Instance?.Play(UISoundId.UI_Menu_Open);
                }
            }
            else
            {
                if (pauseMenuController != null)
                {
                    pauseMenuController.ResumeGame();
                }
                else
                {
                    ShowHudOnly();
                    UIAudioManager.Instance?.Play(UISoundId.UI_Menu_Close);
                }
            }
        }

        public void ShowAllDemoPanels()
        {
            SetActivePanel(hud: true, inventory: true, equipment: true, shop: true, map: false, pause: false);
        }

        private void HandleEscapeKey()
        {
            if ((inventoryRoot != null && inventoryRoot.activeSelf) ||
                (equipmentRoot != null && equipmentRoot.activeSelf) ||
                (shopRoot != null && shopRoot.activeSelf) ||
                (mapRoot != null && mapRoot.activeSelf))
            {
                ShowHudOnly();
                UIAudioManager.Instance?.Play(UISoundId.UI_Back);
                return;
            }

            TogglePauseMenu();
        }

        private bool IsPaused()
        {
            return pauseMenuRoot != null && pauseMenuRoot.activeSelf;
        }

        private void HandlePauseResumed()
        {
            ShowHudOnly();
        }

        private void HandleSessionUpdated(MolimoPlayerSessionData data)
        {
            SyncSessionState();
        }

        private void SetActivePanel(bool hud, bool inventory, bool equipment, bool shop, bool map, bool pause)
        {
            if (hudRoot != null) hudRoot.SetActive(hud);
            if (inventoryRoot != null) inventoryRoot.SetActive(inventory);
            if (equipmentRoot != null) equipmentRoot.SetActive(equipment);
            if (shopRoot != null) shopRoot.SetActive(shop);
            if (mapRoot != null) mapRoot.SetActive(map);
            if (pauseMenuRoot != null) pauseMenuRoot.SetActive(pause);
        }

        private void HandleEquipFromInventory(MolimoItemSO item)
        {
            if (item == null || equipmentController == null || item.EquipSlot == EquipmentSlotType.None)
            {
                return;
            }

            MolimoItemSO previousItem = equipmentController.EquipItem(item);
            if (inventoryController != null)
            {
                inventoryController.RemoveItem(item, 1);
                if (previousItem != null)
                {
                    inventoryController.AddItem(previousItem, 1);
                }
            }
        }

        private void HandleItemConsumed(MolimoItemSO item)
        {
            if (hudController == null || item == null) return;

            if (item.ItemId == "seiva-real")
            {
                hudController.RestoreVitality(90);
            }
            else if (item.ItemId == "ambar-restauracao")
            {
                hudController.RestoreEnergy(45);
            }
        }

        private void HandleActiveWeaponChanged(MolimoItemSO weapon, MolimoItemSO shield)
        {
            if (hudController != null)
            {
                hudController.SetEquippedLoadout(weapon, shield);
            }
        }
    }
}
