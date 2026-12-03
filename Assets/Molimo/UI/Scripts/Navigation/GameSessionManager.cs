using System;
using System.Collections;
using System.IO;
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
    /// Gestor persistente da sessão do jogador, gravação do nome e navegação assíncrona entre Scenes.
    /// Reutiliza o Transition Canvas (The Veins) e o UIAudioManager sem duplicar sistemas.
    /// </summary>
    public class GameSessionManager : MonoBehaviour
    {
        private const string SessionPrefsKey = "Molimo_Session_Data_V1";
        private const string SaveFileName = "molimo_player_session.json";

        public static GameSessionManager Instance { get; private set; }

        [Header("Nomes das Scenes (Build Profiles — Unity 6.5)")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string playerRegistrationSceneName = "PlayerRegistration";
        [SerializeField] private string loadingSceneName = "Loading";
        [SerializeField] private string gameplaySceneName = "GameplayUI";

        [Header("Primeiro Nível Configurável")]
        [Tooltip("Nome da Scene do primeiro nível jogável quando existir nos Build Profiles. Caso não esteja carregável, utiliza GameplayUI.")]
        [SerializeField] private string firstLevelSceneName = "GameplayUI";

        [Header("Referências Globais Opcionais")]
        [SerializeField] private MolimoTransitionCanvasController transitionCanvasPrefab;
        [SerializeField] private UIAudioManager audioManagerPrefab;
        [SerializeField] private MolimoInputManager inputManagerPrefab;

        private MolimoPlayerSessionData _sessionData = new MolimoPlayerSessionData();
        private MolimoTransitionCanvasController _transitionCanvas;
        private bool _isTransitioning;

        public string PlayerName => _sessionData.playerName;
        public bool HasActiveSave => _sessionData.hasActiveSave && !string.IsNullOrWhiteSpace(_sessionData.playerName);
        public int AurumBalance => _sessionData.aurumBalance;
        public string CurrentLevelSceneName => string.IsNullOrWhiteSpace(_sessionData.currentLevelSceneName) ? gameplaySceneName : _sessionData.currentLevelSceneName;
        public string PendingTargetScene { get; private set; }
        public string PendingLoadingTip { get; private set; }
        public bool IsTransitioning => _isTransitioning;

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

            LoadSessionFromDisk();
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
            return HasActiveSave;
        }

        /// <summary>
        /// Regista o nome do jogador, inicia os dados da nova partida e persiste a sessão.
        /// </summary>
        public void StartNewGameSession(string validatedPlayerName, int startingAurum = 1450)
        {
            string cleanName = string.IsNullOrWhiteSpace(validatedPlayerName) ? "Guardia" : validatedPlayerName.Trim();
            string resolvedFirstScene = ResolvePlayableTargetScene(firstLevelSceneName);

            _sessionData = new MolimoPlayerSessionData
            {
                playerName = cleanName,
                hasActiveSave = true,
                aurumBalance = Mathf.Max(0, startingAurum),
                currentLevelSceneName = resolvedFirstScene,
                lastSavedUtc = DateTime.UtcNow.ToString("O")
            };

            SaveSessionToDisk();
            OnSessionChanged?.Invoke(_sessionData);
        }

        /// <summary>
        /// Carrega a sessão existente para CONTINUE sem solicitar o nome novamente.
        /// </summary>
        public bool TryLoadExistingSession()
        {
            LoadSessionFromDisk();
            if (!HasValidSave()) return false;

            OnSessionChanged?.Invoke(_sessionData);
            return true;
        }

        public void UpdateProgress(int aurumBalance, string currentScene = null)
        {
            _sessionData.aurumBalance = Mathf.Max(0, aurumBalance);
            if (!string.IsNullOrWhiteSpace(currentScene))
            {
                _sessionData.currentLevelSceneName = currentScene;
            }
            _sessionData.lastSavedUtc = DateTime.UtcNow.ToString("O");
            SaveSessionToDisk();
            OnSessionChanged?.Invoke(_sessionData);
        }

        public void ClearSaveData()
        {
            _sessionData = new MolimoPlayerSessionData();
            PlayerPrefs.DeleteKey(SessionPrefsKey);
            PlayerPrefs.Save();

            string path = GetSaveFilePath();
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            OnSessionChanged?.Invoke(_sessionData);
        }

        public void OpenPlayerRegistrationAsync()
        {
            NavigateDirectAsync(playerRegistrationSceneName);
        }

        public void ReturnToMainMenuAsync()
        {
            Time.timeScale = 1f;
            NavigateDirectAsync(mainMenuSceneName);
        }

        public void StartNewGameFlowAfterRegistration(string validatedPlayerName)
        {
            StartNewGameSession(validatedPlayerName);
            string target = ResolvePlayableTargetScene(firstLevelSceneName);
            NavigateViaLoadingAsync(target, "As Veias do Reino despertam sob os passos de " + _sessionData.playerName + ".");
        }

        public void ContinueExistingGameAsync()
        {
            if (!TryLoadExistingSession()) return;
            string target = ResolvePlayableTargetScene(_sessionData.currentLevelSceneName);
            NavigateViaLoadingAsync(target, "Regresso de " + _sessionData.playerName + " ao santuário ancestral.");
        }

        public void NavigateDirectAsync(string targetSceneName)
        {
            if (_isTransitioning || string.IsNullOrWhiteSpace(targetSceneName)) return;
            StartCoroutine(RunDirectSceneTransition(targetSceneName));
        }

        public void NavigateViaLoadingAsync(string targetSceneName, string loadingTip = null)
        {
            if (_isTransitioning || string.IsNullOrWhiteSpace(targetSceneName)) return;
            PendingTargetScene = ResolvePlayableTargetScene(targetSceneName);
            PendingLoadingTip = loadingTip;
            StartCoroutine(RunDirectSceneTransition(loadingSceneName));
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
            if (_transitionCanvas == null)
            {
                _transitionCanvas = FindFirstObjectByType<MolimoTransitionCanvasController>();
            }
            if (_transitionCanvas == null && transitionCanvasPrefab != null)
            {
                _transitionCanvas = Instantiate(transitionCanvasPrefab);
            }
            return _transitionCanvas;
        }

        private IEnumerator RunDirectSceneTransition(string targetSceneName)
        {
            _isTransitioning = true;
            Time.timeScale = 1f;
            MolimoInputManager.Instance?.SetState(MolimoInputState.Loading);

            MolimoTransitionCanvasController transition = GetTransitionCanvas();
            if (transition != null)
            {
                UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Close_Start);
                yield return transition.CloseTransition();
                UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Close_Complete);
            }

            AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetSceneName);
            if (loadOp != null)
            {
                while (!loadOp.isDone)
                {
                    yield return null;
                }
            }

            yield return null;

            if (transition != null)
            {
                UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Open_Start);
                yield return transition.OpenTransition();
                UIAudioManager.Instance?.Play(UISoundId.UI_Transition_Open_Complete);
            }

            _isTransitioning = false;
        }

        private void EnsureSharedSystems()
        {
            if (_transitionCanvas == null)
            {
                _transitionCanvas = FindFirstObjectByType<MolimoTransitionCanvasController>();
                if (_transitionCanvas == null && transitionCanvasPrefab != null)
                {
                    _transitionCanvas = Instantiate(transitionCanvasPrefab);
                }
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

        private void SaveSessionToDisk()
        {
            string json = JsonUtility.ToJson(_sessionData, true);
            PlayerPrefs.SetString(SessionPrefsKey, json);
            PlayerPrefs.Save();

            try
            {
                string path = GetSaveFilePath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Molimo Session] Fallback para PlayerPrefs ao gravar disco: {ex.Message}");
            }
        }

        private void LoadSessionFromDisk()
        {
            string json = null;
            try
            {
                string path = GetSaveFilePath();
                if (File.Exists(path))
                {
                    json = File.ReadAllText(path);
                }
            }
            catch
            {
                // Ignora leitura em plataformas sem sistema de ficheiros direto e usa PlayerPrefs
            }

            if (string.IsNullOrWhiteSpace(json) && PlayerPrefs.HasKey(SessionPrefsKey))
            {
                json = PlayerPrefs.GetString(SessionPrefsKey, string.Empty);
            }

            if (!string.IsNullOrWhiteSpace(json))
            {
                MolimoPlayerSessionData loaded = JsonUtility.FromJson<MolimoPlayerSessionData>(json);
                if (loaded != null)
                {
                    _sessionData = loaded;
                }
            }
        }

        private static string GetSaveFilePath()
        {
            return Path.Combine(Application.persistentDataPath, SaveFileName);
        }
    }
}
