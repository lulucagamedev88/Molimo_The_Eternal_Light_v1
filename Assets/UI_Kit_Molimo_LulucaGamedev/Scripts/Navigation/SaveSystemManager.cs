using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Gestor centralizado dos 4 Save Slots de MOLIMO — A Luz Eterna.
    /// Partilhado entre Main Menu, Save Slot Selection, Player Name Entry,
    /// Loading Screen, Pause Menu e Gameplay HUD.
    /// </summary>
    public class SaveSystemManager : MonoBehaviour
    {
        public const int MaxSaveSlots = 4;
        private const string PrefsKey = "Molimo_SaveSlots_V2";
        private const string LegacySessionKey = "Molimo_Session_Data_V1";
        private const string SaveFileName = "molimo_save_slots_v2.json";

        public static SaveSystemManager Instance { get; private set; }

        private SaveSlotCollection _collection = new SaveSlotCollection();
        private float _sessionTickAccumulator;

        public int ActiveSlotId => _collection.activeSlotId;
        public int PendingTargetSlotId { get; private set; } = 1;

        public event Action OnSlotsChanged;

        public static SaveSystemManager EnsureExists()
        {
            if (Instance != null) return Instance;
            SaveSystemManager existing = FindAnyObjectByType<SaveSystemManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("Molimo_SaveSystemManager");
            return go.AddComponent<SaveSystemManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAll();
        }

        private void Update()
        {
            if (MolimoInputManager.Instance != null &&
                MolimoInputManager.Instance.CurrentState == MolimoInputState.Gameplay &&
                Time.timeScale > 0f)
            {
                SaveSlotData active = GetActiveSlot();
                if (active != null && active.isOccupied)
                {
                    _sessionTickAccumulator += Time.unscaledDeltaTime;
                    if (_sessionTickAccumulator >= 1f)
                    {
                        active.playtimeSeconds += _sessionTickAccumulator;
                        _sessionTickAccumulator = 0f;
                    }
                }
            }
        }

        public void SetPendingSlotId(int slotId)
        {
            PendingTargetSlotId = Mathf.Clamp(slotId, 1, MaxSaveSlots);
        }

        public IReadOnlyList<SaveSlotData> GetAllSlots()
        {
            EnsureFourSlots();
            return _collection.slots;
        }

        public SaveSlotData GetSlot(int slotId)
        {
            EnsureFourSlots();
            int clamped = Mathf.Clamp(slotId, 1, MaxSaveSlots);
            return _collection.slots[clamped - 1];
        }

        public SaveSlotData GetActiveSlot()
        {
            if (_collection.activeSlotId < 1 || _collection.activeSlotId > MaxSaveSlots) return null;
            return GetSlot(_collection.activeSlotId);
        }

        public bool HasAnyOccupiedSave()
        {
            EnsureFourSlots();
            for (int i = 0; i < _collection.slots.Count; i++)
            {
                if (_collection.slots[i].isOccupied && !string.IsNullOrWhiteSpace(_collection.slots[i].playerName))
                {
                    return true;
                }
            }
            return false;
        }

        public SaveSlotData GetMostRecentSlot()
        {
            EnsureFourSlots();
            SaveSlotData best = null;
            DateTime bestTime = DateTime.MinValue;

            for (int i = 0; i < _collection.slots.Count; i++)
            {
                SaveSlotData slot = _collection.slots[i];
                if (!slot.isOccupied || string.IsNullOrWhiteSpace(slot.playerName)) continue;
                DateTime parsed = DateTime.TryParse(slot.lastSavedIso, out DateTime dt) ? dt : DateTime.MinValue;
                if (best == null || parsed >= bestTime)
                {
                    best = slot;
                    bestTime = parsed;
                }
            }
            return best;
        }

        public SaveSlotData CreateOrOverwriteSlot(
            int slotId,
            string playerName,
            string levelSceneName = "GameplayHUD",
            string levelDisplayName = "Santuário Interior",
            int startingAurum = 1450)
        {
            SaveSlotData slot = GetSlot(slotId);
            slot.slotId = Mathf.Clamp(slotId, 1, MaxSaveSlots);
            slot.isOccupied = true;
            slot.playerName = string.IsNullOrWhiteSpace(playerName) ? "KIM" : playerName.Trim();
            slot.currentLevelSceneName = string.IsNullOrWhiteSpace(levelSceneName) ? "GameplayHUD" : levelSceneName;
            slot.currentLevelDisplayName = string.IsNullOrWhiteSpace(levelDisplayName) ? "Santuário Interior" : levelDisplayName;
            slot.playtimeSeconds = 0f;
            slot.progressPercent = 0;
            slot.aurumBalance = Mathf.Max(0, startingAurum);
            slot.lastSavedIso = DateTime.UtcNow.ToString("O");

            _collection.activeSlotId = slot.slotId;
            SaveAll();
            OnSlotsChanged?.Invoke();
            return slot;
        }

        public bool SelectExistingSlot(int slotId)
        {
            SaveSlotData slot = GetSlot(slotId);
            if (slot == null || !slot.isOccupied || string.IsNullOrWhiteSpace(slot.playerName)) return false;

            _collection.activeSlotId = slot.slotId;
            SaveAll();
            OnSlotsChanged?.Invoke();
            return true;
        }

        public void UpdateActiveSlotProgress(int aurumBalance, string sceneName = null, string levelDisplayName = null, int? progressPercent = null)
        {
            SaveSlotData active = GetActiveSlot();
            if (active == null || !active.isOccupied) return;

            active.aurumBalance = Mathf.Max(0, aurumBalance);
            if (!string.IsNullOrWhiteSpace(sceneName)) active.currentLevelSceneName = sceneName;
            if (!string.IsNullOrWhiteSpace(levelDisplayName)) active.currentLevelDisplayName = levelDisplayName;
            if (progressPercent.HasValue) active.progressPercent = Mathf.Clamp(progressPercent.Value, 0, 100);
            active.lastSavedIso = DateTime.UtcNow.ToString("O");

            SaveAll();
            OnSlotsChanged?.Invoke();
        }

        public void DeleteSlot(int slotId)
        {
            SaveSlotData slot = GetSlot(slotId);
            slot.isOccupied = false;
            slot.playerName = string.Empty;
            slot.playtimeSeconds = 0f;
            slot.progressPercent = 0;
            slot.aurumBalance = 1450;
            slot.lastSavedIso = string.Empty;
            slot.currentLevelSceneName = "GameplayHUD";
            slot.currentLevelDisplayName = "Santuário Interior";

            if (_collection.activeSlotId == slot.slotId)
            {
                _collection.activeSlotId = 0;
            }

            SaveAll();
            OnSlotsChanged?.Invoke();
        }

        public void ClearAllSlots()
        {
            _collection = new SaveSlotCollection();
            EnsureFourSlots();
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
            string path = GetSavePath();
            if (File.Exists(path)) File.Delete(path);
            OnSlotsChanged?.Invoke();
        }

        private void EnsureFourSlots()
        {
            if (_collection == null) _collection = new SaveSlotCollection();
            if (_collection.slots == null) _collection.slots = new List<SaveSlotData>();

            while (_collection.slots.Count < MaxSaveSlots)
            {
                int nextId = _collection.slots.Count + 1;
                _collection.slots.Add(new SaveSlotData { slotId = nextId, isOccupied = false });
            }

            if (_collection.slots.Count > MaxSaveSlots)
            {
                _collection.slots.RemoveRange(MaxSaveSlots, _collection.slots.Count - MaxSaveSlots);
            }

            for (int i = 0; i < MaxSaveSlots; i++)
            {
                _collection.slots[i].slotId = i + 1;
            }
        }

        private void SaveAll()
        {
            EnsureFourSlots();
            string json = JsonUtility.ToJson(_collection, true);
            PlayerPrefs.SetString(PrefsKey, json);
            PlayerPrefs.Save();

            try
            {
                string path = GetSavePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Molimo SaveSystem] Fallback PlayerPrefs: {ex.Message}");
            }
        }

        private void LoadAll()
        {
            string json = null;
            try
            {
                string path = GetSavePath();
                if (File.Exists(path)) json = File.ReadAllText(path);
            }
            catch
            {
                // Ignore direct filesystem error on constrained platforms
            }

            if (string.IsNullOrWhiteSpace(json) && PlayerPrefs.HasKey(PrefsKey))
            {
                json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            }

            if (!string.IsNullOrWhiteSpace(json))
            {
                SaveSlotCollection loaded = JsonUtility.FromJson<SaveSlotCollection>(json);
                if (loaded != null) _collection = loaded;
            }
            else if (PlayerPrefs.HasKey(LegacySessionKey))
            {
                // Migração automática de gravação anterior para Slot 1
                string legacyJson = PlayerPrefs.GetString(LegacySessionKey, string.Empty);
                MolimoPlayerSessionData legacy = JsonUtility.FromJson<MolimoPlayerSessionData>(legacyJson);
                if (legacy != null && legacy.hasActiveSave && !string.IsNullOrWhiteSpace(legacy.playerName))
                {
                    EnsureFourSlots();
                    SaveSlotData s1 = _collection.slots[0];
                    s1.isOccupied = true;
                    s1.playerName = legacy.playerName;
                    s1.aurumBalance = legacy.aurumBalance;
                    s1.currentLevelSceneName = legacy.currentLevelSceneName;
                    s1.lastSavedIso = legacy.lastSavedUtc;
                    _collection.activeSlotId = 1;
                }
            }

            EnsureFourSlots();
        }

        private static string GetSavePath()
        {
            return Path.Combine(Application.persistentDataPath, SaveFileName);
        }
    }
}
