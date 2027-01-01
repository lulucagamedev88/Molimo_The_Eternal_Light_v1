using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Estado global partilhado entre todas as cenas/janelas do MOLIMO UI_Kit:
    /// Save Slots (01..04), Definições, Créditos editáveis, Vida/Stamina/XP de Kim, Aurum, Sacola e Loja.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIKitSession : MonoBehaviour
    {
        public static UIKitSession Instance { get; private set; }

        private const string PrefsSlotsKey = "molimo_uikit_save_slots_v2";
        private const string PrefsSettingsKey = "molimo_uikit_settings_v2";
        private const string PrefsCreditsKey = "molimo_uikit_credits_v2";

        [Header("Referências")]
        public UIKitAssetCatalog catalog;
        public bool dontDestroyOnLoad = true;

        [Header("Nomes de Cenas (Build Settings)")]
        public string mainMenuSceneName = "UIKit_MainMenu";
        public string registrationSceneName = "UIKit_Registration";
        public string cutsceneSceneName = "UIKit_Cutscene";
        public string coreSceneName = "Core";
        public string levelSceneName = "Level_01";
        public string hudSceneName = "UIKit_HUD";
        public string worldMapSceneName = "UIKit_WorldMap";
        public string inventorySceneName = "UIKit_Inventory";
        public string equipmentSceneName = "UIKit_Equipment";
        public string shopSceneName = "UIKit_Shop";

        [Header("Estado de Sessão")]
        public int activeSlotId = 1;
        public string activePlayerName = "KIM";
        public float playerHp = 78f;
        public float playerStamina = 62f;
        public float playerXp = 65f;
        public int aurumBalance = 1450;

        public List<UIKitSaveSlotData> saveSlots = new List<UIKitSaveSlotData>();
        public UIKitSettingsData settings = new UIKitSettingsData();
        public UIKitCreditsData credits = new UIKitCreditsData();
        public List<UIKitItemData> inventoryItems = new List<UIKitItemData>();
        public List<UIKitBagItemData> bagItems = new List<UIKitBagItemData>();
        public List<UIKitItemData> shopStock = new List<UIKitItemData>();
        public List<UIKitItemData> sellableItems = new List<UIKitItemData>();
        public string equippedShieldId = "egide-guardia";
        public string equippedWeaponId = "lamina-aurora";
        public float sellPriceMultiplier = 0.6f;

        public event Action OnSessionChanged;
        public event Action<string> OnStatusMessage;

        private bool _dataInitialized;
        private bool _isLoadingGameplay;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Instance.catalog == null)
                {
                    var incoming = catalog != null ? catalog : GetComponent<UIKitAssetCatalog>();
                    if (incoming != null)
                    {
                        Instance.catalog = incoming;
                        Instance._dataInitialized = false;
                        Instance.EnsureDatabaseLoaded();
                    }
                }
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (dontDestroyOnLoad && transform.parent == null)
                DontDestroyOnLoad(gameObject);

            if (catalog == null)
                catalog = GetComponent<UIKitAssetCatalog>();

            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnsureEventSystemActions();

            LoadSettings();
            LoadCredits();
            LoadSaveSlots();
            EnsureDatabaseLoaded();
            ApplyDisplaySettings(false);
            ApplyAudioSettings();
        }

        private void Start()
        {
            EnsureEventSystemActions();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (Instance == this)
                Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureEventSystemActions();
        }

        public static void EnsureEventSystemActions()
        {
            var modules = FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None);
            for (int i = 0; i < modules.Length; i++)
            {
                InputSystemUIInputModule module = modules[i];
                if (module == null) continue;

                if (module.actionsAsset == null)
                {
                    module.AssignDefaultActions();
                    continue;
                }

                ConfigureInputModule(module, module.actionsAsset);
            }
        }

        public static void ConfigureInputModule(InputSystemUIInputModule module, InputActionAsset asset)
        {
            if (module == null || asset == null) return;
            module.actionsAsset = asset;

            if (asset.FindAction("UI/Navigate", false) == null)
            {
                if (module.point == null) module.AssignDefaultActions();
                return;
            }

            module.point = CreateActionReference(asset, "UI/Point");
            module.move = CreateActionReference(asset, "UI/Navigate");
            module.submit = CreateActionReference(asset, "UI/Submit");
            module.cancel = CreateActionReference(asset, "UI/Cancel");
            module.leftClick = CreateActionReference(asset, "UI/Click");
            module.middleClick = CreateActionReference(asset, "UI/MiddleClick");
            module.rightClick = CreateActionReference(asset, "UI/RightClick");
            module.scrollWheel = CreateActionReference(asset, "UI/ScrollWheel");
            module.trackedDevicePosition = CreateActionReference(asset, "UI/TrackedDevicePosition");
            module.trackedDeviceOrientation = CreateActionReference(asset, "UI/TrackedDeviceOrientation");
        }

        private static InputActionReference CreateActionReference(InputActionAsset asset, string actionPath)
        {
            InputAction action = asset.FindAction(actionPath, false);
            return action != null ? InputActionReference.Create(action) : null;
        }

        public void EnsureDatabaseLoaded()
        {
            if (_dataInitialized || catalog == null) return;

            var itemsDb = catalog.LoadItems();
            var shopDb = catalog.LoadShop();

            inventoryItems = itemsDb.items ?? new List<UIKitItemData>();
            bagItems = itemsDb.initialBag ?? new List<UIKitBagItemData>();
            if (itemsDb.initialEquipment != null)
            {
                if (!string.IsNullOrEmpty(itemsDb.initialEquipment.shieldId))
                    equippedShieldId = itemsDb.initialEquipment.shieldId;
                if (!string.IsNullOrEmpty(itemsDb.initialEquipment.weaponId))
                    equippedWeaponId = itemsDb.initialEquipment.weaponId;
            }

            aurumBalance = shopDb.initialAurumBalance;
            sellPriceMultiplier = shopDb.sellPriceMultiplier > 0f ? shopDb.sellPriceMultiplier : 0.6f;

            shopStock.Clear();
            foreach (var entry in shopDb.stock)
            {
                var found = FindItemById(entry.itemId);
                if (found != null)
                {
                    var copy = found.Clone();
                    copy.stock = entry.stock;
                    shopStock.Add(copy);
                }
            }

            sellableItems.Clear();
            foreach (var id in shopDb.initialSellableIds)
            {
                var found = FindItemById(id);
                if (found != null)
                    sellableItems.Add(found.Clone());
            }

            _dataInitialized = true;
        }

        public void NotifySessionChanged()
        {
            OnSessionChanged?.Invoke();
        }

        public UIKitItemData FindItemById(string id)
        {
            for (int i = 0; i < inventoryItems.Count; i++)
            {
                if (inventoryItems[i].id == id) return inventoryItems[i];
            }
            return null;
        }

        public void SetEquippedItem(string slotName, string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            if (slotName == "Escudo Ancestral") equippedShieldId = itemId;
            else if (slotName == "Arma Principal") equippedWeaponId = itemId;
            OnSessionChanged?.Invoke();
        }

        public void SetPlayerStats(float hp, float stamina, float xp)
        {
            playerHp = Mathf.Clamp(hp, 0f, 100f);
            playerStamina = Mathf.Clamp(stamina, 0f, 100f);
            playerXp = Mathf.Clamp(xp, 0f, 100f);
            OnSessionChanged?.Invoke();
        }

        public void ModifyHp(float delta)
        {
            playerHp = Mathf.Clamp(playerHp + delta, 0f, 100f);
            if (delta < 0f && playerHp <= 25f)
                UIKitAudioManager.PlaySafe(UIKitSoundId.HealthLow);
            else if (delta > 0f)
                UIKitAudioManager.PlaySafe(UIKitSoundId.HealthRestored);
            OnSessionChanged?.Invoke();
        }

        public bool TryUseHealthKit(out string message)
        {
            if (playerHp > 25f)
            {
                message = $"Saúde atual ({Mathf.RoundToInt(playerHp)} PV) não está crítica. O Kit Base só cura em estado crítico (≤ 25 PV).";
                UIKitAudioManager.PlaySafe(UIKitSoundId.Exit);
                OnStatusMessage?.Invoke(message);
                return false;
            }

            var kit = bagItems.Find(b => b.kind == "health_kit");
            if (kit == null || kit.quantity <= 0)
            {
                message = "Não há Kit Base de Saúde na Sacola.";
                UIKitAudioManager.PlaySafe(UIKitSoundId.Exit);
                return false;
            }

            playerHp = Mathf.Min(100f, playerHp + 35f);
            kit.quantity--;
            if (kit.quantity <= 0)
                bagItems.Remove(kit);

            UIKitAudioManager.PlaySafe(UIKitSoundId.HealthRestored);
            message = "Kit Base de Saúde aplicado: +35 PV restaurados em estado crítico.";
            OnStatusMessage?.Invoke(message);
            OnSessionChanged?.Invoke();
            return true;
        }

        public bool TryBuyItem(UIKitItemData item, out string message)
        {
            if (item == null || item.stock <= 0 || aurumBalance < item.price)
            {
                message = "Aurum insuficiente ou sem estoque.";
                UIKitAudioManager.PlaySafe(UIKitSoundId.PurchaseFailed);
                OnStatusMessage?.Invoke(message);
                return false;
            }

            aurumBalance -= item.price;
            item.stock = Mathf.Max(0, item.stock - 1);

            var existingBag = bagItems.Find(b => b.id == item.id);
            if (existingBag != null)
            {
                existingBag.quantity++;
            }
            else
            {
                bagItems.Add(new UIKitBagItemData
                {
                    id = item.id,
                    name = item.name,
                    kind = "loot",
                    spritePath = item.spritePath,
                    cachedSprite = item.cachedSprite,
                    quantity = 1,
                    category = item.category,
                    rarity = item.rarity,
                    description = item.description,
                    stats = new List<UIKitItemStat>(item.stats ?? new List<UIKitItemStat>())
                });
            }

            UIKitAudioManager.PlaySafe(UIKitSoundId.Purchase);
            message = $"Adquirido: {item.name} (-{item.price} Aurum) · Guardado na Sacola";
            OnStatusMessage?.Invoke(message);
            OnSessionChanged?.Invoke();
            return true;
        }

        public bool TrySellItem(UIKitItemData item, out string message)
        {
            if (item == null || item.quantity <= 0)
            {
                message = "Item indisponível para venda.";
                UIKitAudioManager.PlaySafe(UIKitSoundId.PurchaseFailed);
                OnStatusMessage?.Invoke(message);
                return false;
            }

            int sellPrice = Mathf.FloorToInt(item.price * sellPriceMultiplier);
            aurumBalance += sellPrice;
            item.quantity--;
            if (item.quantity <= 0)
                sellableItems.Remove(item);

            UIKitAudioManager.PlaySafe(UIKitSoundId.Sell);
            message = $"Vendido: {item.name} (+{sellPrice} Aurum)";
            OnStatusMessage?.Invoke(message);
            OnSessionChanged?.Invoke();
            return true;
        }

        public void SaveRegistration(string playerName, int slotId)
        {
            activeSlotId = Mathf.Clamp(slotId, 1, 4);
            activePlayerName = string.IsNullOrWhiteSpace(playerName) ? "KIM" : playerName.Trim().ToUpperInvariant();

            var slot = saveSlots.Find(s => s.slotId == activeSlotId);
            if (slot != null)
            {
                slot.isOccupied = true;
                slot.playerName = activePlayerName;
                slot.currentLevelDisplayName = "Santuário Exterior de Solis";
                slot.playtimeSeconds = Math.Max(slot.playtimeSeconds, 120);
                slot.progressPercent = Math.Max(slot.progressPercent, 5);
                slot.aurumBalance = aurumBalance;
                slot.lastSavedIso = DateTime.UtcNow.ToString("o");
            }
            PersistSaveSlots();
            OnStatusMessage?.Invoke($"Save gravado em Slot 0{activeSlotId} ({activePlayerName})");
            OnSessionChanged?.Invoke();
        }

        public void ClearAllSaves()
        {
            saveSlots.Clear();
            for (int i = 1; i <= 4; i++)
            {
                saveSlots.Add(new UIKitSaveSlotData
                {
                    slotId = i,
                    isOccupied = false,
                    playerName = "",
                    currentLevelDisplayName = "Santuário Exterior de Solis",
                    playtimeSeconds = 0,
                    progressPercent = 0,
                    aurumBalance = 0
                });
            }
            PersistSaveSlots();
            OnStatusMessage?.Invoke("Todos os Save Slots foram limpos");
            OnSessionChanged?.Invoke();
        }

        public void SaveCredits()
        {
            PlayerPrefs.SetString(PrefsCreditsKey, JsonUtility.ToJson(credits));
            PlayerPrefs.Save();
        }

        public void SaveSettings(bool applyScreen = false)
        {
            ApplyAudioSettings();
            ApplyDisplaySettings(applyScreen);
            PlayerPrefs.SetString(PrefsSettingsKey, JsonUtility.ToJson(settings));
            PlayerPrefs.Save();
            OnSessionChanged?.Invoke();
        }

        public void ResetSettings()
        {
            settings = new UIKitSettingsData();
            SaveSettings(true);
        }

        public void ApplyAudioSettings()
        {
            if (UIKitAudioManager.Instance != null)
            {
                UIKitAudioManager.Instance.Configure(
                    settings.masterVolume / 100f,
                    settings.uiVolume / 100f,
                    settings.muted
                );
            }
        }

        public void ApplyDisplaySettings(bool changeResolution)
        {
            QualitySettings.vSyncCount = settings.vSync ? 1 : 0;
#if !UNITY_EDITOR
            if (changeResolution && !string.IsNullOrEmpty(settings.resolution))
            {
                var parts = settings.resolution.Split('x');
                if (parts.Length == 2 && int.TryParse(parts[0], out int w) && int.TryParse(parts[1], out int h))
                {
                    var mode = settings.displayMode == "Windowed"
                        ? FullScreenMode.Windowed
                        : settings.displayMode == "Borderless"
                            ? FullScreenMode.FullScreenWindow
                            : FullScreenMode.ExclusiveFullScreen;
                    Screen.SetResolution(w, h, mode);
                }
            }
#endif
        }

        private void LoadSaveSlots()
        {
            saveSlots.Clear();
            string raw = PlayerPrefs.GetString(PrefsSlotsKey, "");
            if (!string.IsNullOrEmpty(raw))
            {
                var wrapper = JsonUtility.FromJson<UIKitSaveSlotList>(raw);
                if (wrapper != null && wrapper.slots != null && wrapper.slots.Count == 4)
                {
                    saveSlots = wrapper.slots;
                    return;
                }
            }
            ClearAllSaves();
        }

        private void PersistSaveSlots()
        {
            var wrapper = new UIKitSaveSlotList { slots = saveSlots };
            PlayerPrefs.SetString(PrefsSlotsKey, JsonUtility.ToJson(wrapper));
            PlayerPrefs.Save();
        }

        private void LoadSettings()
        {
            string raw = PlayerPrefs.GetString(PrefsSettingsKey, "");
            if (!string.IsNullOrEmpty(raw))
            {
                var parsed = JsonUtility.FromJson<UIKitSettingsData>(raw);
                if (parsed != null)
                {
                    settings = parsed;
                    return;
                }
            }
            settings = new UIKitSettingsData();
        }

        private void LoadCredits()
        {
            string raw = PlayerPrefs.GetString(PrefsCreditsKey, "");
            if (!string.IsNullOrEmpty(raw))
            {
                var parsed = JsonUtility.FromJson<UIKitCreditsData>(raw);
                if (parsed != null)
                {
                    credits = parsed;
                    return;
                }
            }
            credits = new UIKitCreditsData();
        }

        public void LoadGameplay()
        {
            if (_isLoadingGameplay) return;
            if (!Application.CanStreamedLevelBeLoaded(coreSceneName) || !Application.CanStreamedLevelBeLoaded(levelSceneName))
            {
                Debug.LogWarning($"[MOLIMO UI_Kit] '{coreSceneName}' ou '{levelSceneName}' não está registado em Build Settings.");
                return;
            }

            _isLoadingGameplay = true;
            Time.timeScale = 1f;
            StartCoroutine(LoadGameplayRoutine());
        }

        private IEnumerator LoadGameplayRoutine()
        {
            AsyncOperation coreLoad = SceneManager.LoadSceneAsync(coreSceneName, LoadSceneMode.Single);
            while (!coreLoad.isDone) yield return null;

            AsyncOperation levelLoad = SceneManager.LoadSceneAsync(levelSceneName, LoadSceneMode.Additive);
            while (!levelLoad.isDone) yield return null;

            _isLoadingGameplay = false;
        }

        public void LoadSceneIfAvailable(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
                return;
            }
#if UNITY_EDITOR
            string scenePath = $"Assets/UI_Kit_Molimo_LulucaGamedev/UI_Kit/Scenes/{sceneName}.unity";
            if (System.IO.File.Exists(scenePath))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    scenePath,
                    new LoadSceneParameters(LoadSceneMode.Single)
                );
                return;
            }
#endif
            Debug.LogWarning($"[MOLIMO UI_Kit] Cena '{sceneName}' não está registada em Build Settings. Execute 'Molimo > Register UI_Kit Scenes in Build Settings'.");
        }
    }
}
