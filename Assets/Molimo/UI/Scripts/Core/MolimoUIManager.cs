using System;
using TMPro;
using UnityEngine;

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

        [Header("Sessão & Controlo Gamepad")]
        [SerializeField] private TMP_Text playerNameBadgeText;
        [SerializeField] private bool enableGamepadShortcuts = true;

        [Header("Configuração Global das Veias do Reino")]
        [SerializeField] private bool veinsEnabled = true;

        private int _aurumBalance;
        private bool _gamepadSubscribed;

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

            SubscribeGamepadEvents();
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

            UnsubscribeGamepadEvents();
        }

        private void SubscribeGamepadEvents()
        {
            if (_gamepadSubscribed || !enableGamepadShortcuts) return;
            MolimoInputManager input = MolimoInputManager.Instance;
            if (input == null) return;

            input.OnGameplayPausePressed += HandleGamepadStartPressed;
            input.OnGameplayMapPressed += HandleGamepadMapPressed;
            input.OnUIPausePressed += HandleGamepadStartPressed;
            input.OnUICancelPressed += HandleGamepadBackPressed;
            input.OnUIPreviousTabPressed += HandleGamepadPreviousTab;
            input.OnUINextTabPressed += HandleGamepadNextTab;
            _gamepadSubscribed = true;
        }

        private void UnsubscribeGamepadEvents()
        {
            if (!_gamepadSubscribed) return;
            MolimoInputManager input = MolimoInputManager.Instance;
            if (input != null)
            {
                input.OnGameplayPausePressed -= HandleGamepadStartPressed;
                input.OnGameplayMapPressed -= HandleGamepadMapPressed;
                input.OnUIPausePressed -= HandleGamepadStartPressed;
                input.OnUICancelPressed -= HandleGamepadBackPressed;
                input.OnUIPreviousTabPressed -= HandleGamepadPreviousTab;
                input.OnUINextTabPressed -= HandleGamepadNextTab;
            }
            _gamepadSubscribed = false;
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
            MolimoInputManager.Instance?.SetState(MolimoInputState.Gameplay);
            MolimoUIInputController.Instance?.ClearFocusHistory();
        }

        public void ToggleInventory()
        {
            if (IsPaused()) return;
            bool next = inventoryRoot != null && !inventoryRoot.activeSelf;
            SetActivePanel(hud: true, inventory: next, equipment: false, shop: false, map: false, pause: false);
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Inventory_Open : UISoundId.UI_Inventory_Close);
            if (next)
            {
                MolimoInputManager.Instance?.SetState(MolimoInputState.Inventory);
                MolimoUIInputController.Instance?.SetFocus(inventoryRoot, inventoryRoot);
            }
            else
            {
                MolimoInputManager.Instance?.SetState(MolimoInputState.Gameplay);
            }
        }

        public void ToggleEquipment()
        {
            if (IsPaused()) return;
            bool next = equipmentRoot != null && !equipmentRoot.activeSelf;
            SetActivePanel(hud: true, inventory: false, equipment: next, shop: false, map: false, pause: false);
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Panel_Open : UISoundId.UI_Panel_Close);
            if (next)
            {
                MolimoInputManager.Instance?.SetState(MolimoInputState.Inventory);
                MolimoUIInputController.Instance?.SetFocus(equipmentRoot, equipmentRoot);
            }
            else
            {
                MolimoInputManager.Instance?.SetState(MolimoInputState.Gameplay);
            }
        }

        public void ToggleShop()
        {
            if (IsPaused()) return;
            bool next = shopRoot != null && !shopRoot.activeSelf;
            SetActivePanel(hud: true, inventory: false, equipment: false, shop: next, map: false, pause: false);
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Shop_Open : UISoundId.UI_Shop_Close);
            if (next)
            {
                MolimoInputManager.Instance?.SetState(MolimoInputState.Shop);
                MolimoUIInputController.Instance?.SetFocus(shopRoot, shopRoot);
            }
            else
            {
                MolimoInputManager.Instance?.SetState(MolimoInputState.Gameplay);
            }
        }

        public void ToggleMap()
        {
            if (IsPaused()) return;
            bool next = mapRoot != null && !mapRoot.activeSelf;
            SetActivePanel(hud: true, inventory: false, equipment: false, shop: false, map: next, pause: false);
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Map_Open : UISoundId.UI_Map_Close);
            if (next)
            {
                MolimoInputManager.Instance?.SetState(MolimoInputState.Map);
                MolimoUIInputController.Instance?.SetFocus(mapRoot, mapRoot);
            }
            else
            {
                MolimoInputManager.Instance?.SetState(MolimoInputState.Gameplay);
            }
        }

        public void TogglePauseMenu()
        {
            bool next = pauseMenuRoot != null && !pauseMenuRoot.activeSelf;
            if (next)
            {
                SetActivePanel(hud: true, inventory: false, equipment: false, shop: false, map: false, pause: true);
                MolimoInputManager.Instance?.SetState(MolimoInputState.Pause);
                if (pauseMenuController != null)
                {
                    pauseMenuController.OpenPause();
                }
                else
                {
                    Time.timeScale = 0f;
                    UIAudioManager.Instance?.Play(UISoundId.UI_Menu_Open);
                }
                MolimoUIInputController.Instance?.SetFocus(pauseMenuRoot, pauseMenuRoot);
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
            MolimoInputManager.Instance?.SetState(MolimoInputState.Inventory);
            MolimoUIInputController.Instance?.SetFocus(inventoryRoot, inventoryRoot);
        }

        private void HandleGamepadStartPressed()
        {
            TogglePauseMenu();
        }

        private void HandleGamepadMapPressed()
        {
            ToggleMap();
        }

        private void HandleGamepadBackPressed()
        {
            if (MolimoConfirmationModal.HasActiveModal)
            {
                return;
            }

            if (IsPaused())
            {
                // Subpainéis da pausa (Settings / Quit) gerem o seu próprio fecho primeiro
                if (pauseMenuController != null && pauseMenuController.HasOpenSubpanel)
                {
                    pauseMenuController.CloseActiveSubpanel();
                    return;
                }
                TogglePauseMenu();
                return;
            }

            if (HasAnyOverlayPanelOpen())
            {
                ShowHudOnly();
                UIAudioManager.Instance?.Play(UISoundId.UI_Back);
            }
        }

        private void HandleGamepadPreviousTab()
        {
            if (inventoryRoot != null && inventoryRoot.activeSelf && inventoryController != null)
            {
                inventoryController.CycleCategory(-1);
                UIAudioManager.Instance?.Play(UISoundId.UI_Tab_Switch);
            }
            else if (shopRoot != null && shopRoot.activeSelf && shopController != null)
            {
                shopController.SetMode(ShopTransactionMode.Comprar);
                UIAudioManager.Instance?.Play(UISoundId.UI_Tab_Switch);
            }
        }

        private void HandleGamepadNextTab()
        {
            if (inventoryRoot != null && inventoryRoot.activeSelf && inventoryController != null)
            {
                inventoryController.CycleCategory(1);
                UIAudioManager.Instance?.Play(UISoundId.UI_Tab_Switch);
            }
            else if (shopRoot != null && shopRoot.activeSelf && shopController != null)
            {
                shopController.SetMode(ShopTransactionMode.Vender);
                UIAudioManager.Instance?.Play(UISoundId.UI_Tab_Switch);
            }
        }

        private bool HasAnyOverlayPanelOpen()
        {
            return (inventoryRoot != null && inventoryRoot.activeSelf) ||
                   (equipmentRoot != null && equipmentRoot.activeSelf) ||
                   (shopRoot != null && shopRoot.activeSelf) ||
                   (mapRoot != null && mapRoot.activeSelf);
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
