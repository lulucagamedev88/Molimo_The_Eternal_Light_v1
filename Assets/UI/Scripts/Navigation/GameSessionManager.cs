using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MolimoByLulucaGameDev
{
    [Serializable]
    public class MolimoPlayerSessionData
    {
        public string playerName = string.Empty;
        public bool hasActiveSave = false;
        public int aurumBalance = 1450;
        public string currentLevelSceneName = "GameplayUI";
        public string lastSavedUtc = string.Empty;
    }

    /// <summary>
    /// Coordenador persistente de sessão, ligado ao SaveSystemManager (4 slots),
    /// UITransitionController (fade UI silencioso) e LevelTransitionController (The Veins para níveis).
    /// </summary>
    public class GameSessionManager : MonoBehaviour
    {
        public static GameSessionManager Instance { get; private set; }

        [Header("Nomes das Scenes (Build Profiles — Unity 6.5)")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string playerRegistrationSceneName = "PlayerRegistration";
        [SerializeField] private string loadingSceneName = "Loading";
        [SerializeField] private string gameplaySceneName = "GameplayUI";

        [Header("Primeiro Nível Configurável")]
        [SerializeField] private string firstLevelSceneName = "GameplayUI";

        [Header("Referências Globais Opcionais")]
        [SerializeField] private MolimoTransitionCanvasController transitionCanvasPrefab;
        [SerializeField] private UIAudioManager audioManagerPrefab;
        [SerializeField] private MolimoInputManager inputManagerPrefab;

        private bool _isTransitioning;

        public string PlayerName
        {
            get
            {
                SaveSlotData active = SaveSystemManager.EnsureExists().GetActiveSlot();
                return active != null && active.isOccupied ? active.playerName : string.Empty;
            }
        }

        public bool HasActiveSave => SaveSystemManager.EnsureExists().HasAnyOccupiedSave();

        public int AurumBalance
        {
            get
            {
                SaveSlotData active = SaveSystemManager.EnsureExists().GetActiveSlot();
                return active != null && active.isOccupied ? active.aurumBalance : 1450;
            }
        }

        public string CurrentLevelSceneName
        {
            get
            {
                SaveSlotData active = SaveSystemManager.EnsureExists().GetActiveSlot();
                return active != null && !string.IsNullOrWhiteSpace(active.currentLevelSceneName)
                    ? active.currentLevelSceneName
                    : gameplaySceneName;
            }
        }

        public int ActiveSlotId => SaveSystemManager.EnsureExists().ActiveSlotId;
        public string PendingTargetScene { get; private set; }
        public string PendingLoadingTip { get; private set; }
        public bool IsTransitioning => _isTransitioning || UITransitionController.EnsureExists().IsFading;

        public event Action<MolimoPlayerSessionData> OnSessionChanged;

        public static GameSessionManager EnsureExists()
        {
            if (Instance != null) return Instance;

            GameSessionManager existing = FindFirstObjectByType<GameSessionManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("Molimo_GameSessionManager");
            return go.AddComponent<GameSessionManager>();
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
            EnsureSharedSystems();
        }

        public void SetFirstLevelSceneName(string sceneName)
        {
            if (!string.IsNullOrWhiteSpace(sceneName))
            {
                firstLevelSceneName = sceneName.Trim();
            }
        }

        public bool HasValidSave()
        {
            return SaveSystemManager.EnsureExists().HasAnyOccupiedSave();
        }

        public void StartNewGameSession(string validatedPlayerName, int startingAurum = 1450)
        {
            SaveSystemManager saveMgr = SaveSystemManager.EnsureExists();
            int slotId = Mathf.Clamp(saveMgr.PendingTargetSlotId, 1, SaveSystemManager.MaxSaveSlots);
            string resolvedFirstScene = ResolvePlayableTargetScene(firstLevelSceneName);
            SaveSlotData slot = saveMgr.CreateOrOverwriteSlot(
                slotId,
                validatedPlayerName,
                resolvedFirstScene,
                "Santuário Interior",
                startingAurum);

            NotifySessionChanged(slot);
        }

        public bool TryLoadExistingSession()
        {
            SaveSystemManager saveMgr = SaveSystemManager.EnsureExists();
            SaveSlotData target = saveMgr.GetActiveSlot() ?? saveMgr.GetMostRecentSlot();
            if (target == null || !target.isOccupied) return false;

            saveMgr.SelectExistingSlot(target.slotId);
            NotifySessionChanged(target);
            return true;
        }

        public void UpdateProgress(int aurumBalance, string currentScene = null, string displayLevel = null, int? progressPercent = null)
        {
            SaveSystemManager saveMgr = SaveSystemManager.EnsureExists();
            saveMgr.UpdateActiveSlotProgress(aurumBalance, currentScene, displayLevel, progressPercent);
            NotifySessionChanged(saveMgr.GetActiveSlot());
        }

        public void ClearSaveData()
        {
            SaveSystemManager.EnsureExists().ClearAllSlots();
            OnSessionChanged?.Invoke(new MolimoPlayerSessionData());
        }

        public void OpenPlayerRegistrationAsync()
        {
            OpenPlayerRegistrationForSlotAsync(SaveSystemManager.EnsureExists().PendingTargetSlotId);
        }

        public void OpenPlayerRegistrationForSlotAsync(int slotId)
        {
            SaveSystemManager.EnsureExists().SetPendingSlotId(slotId);
            NavigateUISceneWithFadeAsync(playerRegistrationSceneName);
        }

        public void ReturnToMainMenuAsync()
        {
            Time.timeScale = 1f;
            NavigateUISceneWithFadeAsync(mainMenuSceneName);
        }

        public void StartNewGameFlowAfterRegistration(string validatedPlayerName)
        {
            StartNewGameSession(validatedPlayerName);
            string target = ResolvePlayableTargetScene(firstLevelSceneName);
            NavigateViaLoadingAsync(target, $"As Veias do Reino despertam sob os passos de {PlayerName}.");
        }

        public void ContinueExistingGameAsync()
        {
            if (!TryLoadExistingSession()) return;
            string target = ResolvePlayableTargetScene(CurrentLevelSceneName);
            NavigateViaLoadingAsync(target, $"Regresso de {PlayerName} ao santuário ancestral.");
        }

        public void ContinueSlotAsync(int slotId)
        {
            SaveSystemManager saveMgr = SaveSystemManager.EnsureExists();
            if (!saveMgr.SelectExistingSlot(slotId)) return;
            SaveSlotData slot = saveMgr.GetSlot(slotId);
            NotifySessionChanged(slot);
            string target = ResolvePlayableTargetScene(slot.currentLevelSceneName);
            NavigateViaLoadingAsync(target, $"Regresso de {slot.playerName} ({slot.currentLevelDisplayName}).");
        }

        public void TransitionGameplayLevelAsync(string targetLevelSceneName)
        {
            string resolved = ResolvePlayableTargetScene(targetLevelSceneName);
            LevelTransitionController.EnsureExists().TransitionToLevel(resolved);
        }

        public void NavigateDirectAsync(string targetSceneName)
        {
            NavigateUISceneWithFadeAsync(targetSceneName);
        }

        public void NavigateViaLoadingAsync(string targetSceneName, string loadingTip = null)
        {
            if (string.IsNullOrWhiteSpace(targetSceneName)) return;
            PendingTargetScene = ResolvePlayableTargetScene(targetSceneName);
            PendingLoadingTip = loadingTip;
            NavigateUISceneWithFadeAsync(loadingSceneName);
        }

        public string ConsumePendingTargetScene()
        {
            string target = string.IsNullOrWhiteSpace(PendingTargetScene) ? gameplaySceneName : PendingTargetScene;
            return ResolvePlayableTargetScene(target);
        }

        public string ConsumePendingLoadingTip()
        {
            string tip = PendingLoadingTip;
            PendingLoadingTip = null;
            return tip;
        }

        public string ResolvePlayableTargetScene(string preferredScene)
        {
            if (!string.IsNullOrWhiteSpace(preferredScene) && Application.CanStreamedLevelBeLoaded(preferredScene))
            {
                return preferredScene;
            }
            if (Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                return gameplaySceneName;
            }
            return preferredScene ?? gameplaySceneName;
        }

        public MolimoTransitionCanvasController GetTransitionCanvas()
        {
            return LevelTransitionController.EnsureExists().GetTransitionCanvas();
        }

        private void NavigateUISceneWithFadeAsync(string targetSceneName)
        {
            if (string.IsNullOrWhiteSpace(targetSceneName)) return;
            _isTransitioning = true;
            MolimoInputManager.Instance?.SetState(MolimoInputState.Loading);
            StartCoroutine(WaitFadeRoutine(targetSceneName));
        }

        private IEnumerator WaitFadeRoutine(string targetSceneName)
        {
            yield return UITransitionController.EnsureExists().FadeToSceneAsync(targetSceneName);
            _isTransitioning = false;
        }

        private void NotifySessionChanged(SaveSlotData slot)
        {
            OnSessionChanged?.Invoke(new MolimoPlayerSessionData
            {
                playerName = slot != null ? slot.playerName : string.Empty,
                hasActiveSave = slot != null && slot.isOccupied,
                aurumBalance = slot != null ? slot.aurumBalance : 1450,
                currentLevelSceneName = slot != null ? slot.currentLevelSceneName : gameplaySceneName,
                lastSavedUtc = slot != null ? slot.lastSavedIso : string.Empty
            });
        }

        private void EnsureSharedSystems()
        {
            SaveSystemManager.EnsureExists();
            SettingsManager.EnsureExists();
            UITransitionController.EnsureExists();
            LevelTransitionController levelCtrl = LevelTransitionController.EnsureExists();
            if (levelCtrl != null && transitionCanvasPrefab != null)
            {
                // Ensures The Veins prefab can be spawned on level load if not already present
                levelCtrl.GetTransitionCanvas();
            }

            if (UIAudioManager.Instance == null && audioManagerPrefab != null)
            {
                Instantiate(audioManagerPrefab);
            }

            if (MolimoInputManager.Instance == null && inputManagerPrefab != null)
            {
                Instantiate(inputManagerPrefab);
            }
        }
    }
}
