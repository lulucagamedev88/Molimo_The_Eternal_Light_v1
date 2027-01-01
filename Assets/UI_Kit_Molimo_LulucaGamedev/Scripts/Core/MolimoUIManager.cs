using System;
using TMPro;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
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

        [Header("Sessão & Controlo Híbrido")]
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
            // Garante a ligação dos atalhos mesmo se OnEnable() correr antes de MolimoInputManager.Awake().
            SubscribeGamepadEvents();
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
            input.OnGameplayInventoryPressed += HandleGamepadInventoryPressed;
            input.OnGameplayEquipmentPressed += HandleGamepadEquipmentPressed;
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
                input.OnGameplayInventoryPressed -= HandleGamepadInventoryPressed;
                input.OnGameplayEquipmentPressed -= HandleGamepadEquipmentPressed;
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
                // Aurum removido do HUD compacto v2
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
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Enter : UISoundId.UI_Exit);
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
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Enter : UISoundId.UI_Exit);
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
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Enter : UISoundId.UI_Exit);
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
            UIAudioManager.Instance?.Play(next ? UISoundId.UI_Enter : UISoundId.UI_Exit);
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
                    UIAudioManager.Instance?.PlayEnter();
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
                    UIAudioManager.Instance?.PlayExit();
                }
            }
        }

        public void ShowAllDemoPanels()
        {
            SetActivePanel(hud: true, inventory: true, equipment: true, shop: true, map: false, pause: false);
            MolimoInputManager.Instance?.SetState(MolimoInputState.Inventory);
            MolimoUIInputController.Instance?.SetFocus(inventoryRoot, inventoryRoot);
        }

        private void HandleGamepadStartPressed() => TogglePauseMenu();
        private void HandleGamepadMapPressed() => ToggleMap();
        private void HandleGamepadInventoryPressed() => ToggleInventory();
        private void HandleGamepadEquipmentPressed() => ToggleEquipment();

        private void HandleGamepadBackPressed()
        {
            if (MolimoConfirmationModal.HasActiveModal) return;

            if (IsPaused())
            {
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
                UIAudioManager.Instance?.PlayExit();
            }
        }

        private void HandleGamepadPreviousTab()
        {
            if (inventoryRoot != null && inventoryRoot.activeSelf && inventoryController != null)
            {
                inventoryController.CycleCategory(-1);
                UIAudioManager.Instance?.PlaySelect();
            }
            else if (shopRoot != null && shopRoot.activeSelf && shopController != null)
            {
                shopController.SetMode(ShopTransactionMode.Comprar);
                UIAudioManager.Instance?.PlaySelect();
            }
        }

        private void HandleGamepadNextTab()
        {
            if (inventoryRoot != null && inventoryRoot.activeSelf && inventoryController != null)
            {
                inventoryController.CycleCategory(1);
                UIAudioManager.Instance?.PlaySelect();
            }
            else if (shopRoot != null && shopRoot.activeSelf && shopController != null)
            {
                shopController.SetMode(ShopTransactionMode.Vender);
                UIAudioManager.Instance?.PlaySelect();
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

        private void HandlePauseResumed() => ShowHudOnly();
        private void HandleSessionUpdated(MolimoPlayerSessionData data) => SyncSessionState();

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
            if (item == null || equipmentController == null || item.EquipSlot == EquipmentSlotType.None) return;

            MolimoItemSO previousItem = equipmentController.EquipItem(item);
            if (inventoryController != null)
            {
                inventoryController.RemoveItem(item, 1);
                if (previousItem != null) inventoryController.AddItem(previousItem, 1);
            }
        }

        private void HandleItemConsumed(MolimoItemSO item)
        {
            if (hudController == null || item == null) return;

            if (item.ItemId == "seiva-real") hudController.RestoreVitality(90);
            else if (item.ItemId == "ambar-restauracao") hudController.RestoreEnergy(45);
        }

        private void HandleActiveWeaponChanged(MolimoItemSO weapon, MolimoItemSO shield)
        {
            // Loadout removido do HUD compacto v2
        }
    }
}
