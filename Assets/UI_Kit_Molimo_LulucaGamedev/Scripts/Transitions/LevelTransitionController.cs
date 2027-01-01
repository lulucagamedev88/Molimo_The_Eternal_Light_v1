using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador dedicado exclusivamente a transições entre níveis de gameplay
    /// (Cutscene -> Gameplay ou Level 01 -> Level 02).
    /// Aciona o Transition Canvas oficial (The Veins) sem áudio: fecha completamente ->
    /// carrega o nível -> inicializa sistemas -> abre novamente.
    /// </summary>
    public class LevelTransitionController : MonoBehaviour
    {
        public static LevelTransitionController Instance { get; private set; }

        [SerializeField] private MolimoTransitionCanvasController transitionCanvasPrefab;
        [SerializeField] [Min(0f)] private float minimumClosedHoldSeconds = 0.2f;

        private MolimoTransitionCanvasController _transitionCanvas;
        private bool _isTransitioning;

        public bool IsTransitioning => _isTransitioning;

        public static LevelTransitionController EnsureExists()
        {
            if (Instance != null) return Instance;
            LevelTransitionController existing = FindAnyObjectByType<LevelTransitionController>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("Molimo_LevelTransitionController");
            return go.AddComponent<LevelTransitionController>();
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
        }

        public MolimoTransitionCanvasController GetTransitionCanvas()
        {
            if (_transitionCanvas == null)
            {
                _transitionCanvas = FindAnyObjectByType<MolimoTransitionCanvasController>();
            }
            if (_transitionCanvas == null && transitionCanvasPrefab != null)
            {
                _transitionCanvas = Instantiate(transitionCanvasPrefab);
            }
            return _transitionCanvas;
        }

        public Coroutine TransitionToLevel(string targetLevelSceneName, Func<IEnumerator> postLoadInit = null)
        {
            if (_isTransitioning || string.IsNullOrWhiteSpace(targetLevelSceneName)) return null;
            return StartCoroutine(RunLevelTransitionRoutine(targetLevelSceneName, postLoadInit));
        }

        public Coroutine CompleteActivatedLevelReveal(AsyncOperation preloadedOp, Func<IEnumerator> postLoadInit = null)
        {
            if (_isTransitioning || preloadedOp == null) return null;
            return StartCoroutine(RunRevealFromPreloadedAsync(preloadedOp, postLoadInit));
        }

        private IEnumerator RunLevelTransitionRoutine(string targetSceneName, Func<IEnumerator> postLoadInit)
        {
            if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                Debug.LogError($"[LevelTransitionController] Cena '{targetSceneName}' não está registrada no Build Profile. Use Molimo -> UI Kit v2 -> 4. Registrar Cenas no Build Profile.");
                yield break;
            }

            _isTransitioning = true;
            Time.timeScale = 1f;
            MolimoInputManager.Instance?.SetState(MolimoInputState.Loading);

            MolimoTransitionCanvasController veins = GetTransitionCanvas();
            if (veins != null)
            {
                yield return veins.CloseTransition();
            }

            float holdStart = Time.unscaledTime;
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetSceneName);
            if (loadOp != null)
            {
                while (!loadOp.isDone)
                {
                    yield return null;
                }
            }

            if (postLoadInit != null)
            {
                yield return StartCoroutine(postLoadInit());
            }

            float rem = minimumClosedHoldSeconds - (Time.unscaledTime - holdStart);
            if (rem > 0f) yield return new WaitForSecondsRealtime(rem);

            yield return null;

            if (veins != null)
            {
                yield return veins.OpenTransition();
            }

            _isTransitioning = false;
        }

        private IEnumerator RunRevealFromPreloadedAsync(AsyncOperation preloadedOp, Func<IEnumerator> postLoadInit)
        {
            _isTransitioning = true;
            MolimoTransitionCanvasController veins = GetTransitionCanvas();

            if (veins != null)
            {
                yield return veins.CloseTransition();
            }

            preloadedOp.allowSceneActivation = true;
            while (!preloadedOp.isDone)
            {
                yield return null;
            }

            if (postLoadInit != null)
            {
                yield return StartCoroutine(postLoadInit());
            }

            yield return new WaitForSecondsRealtime(minimumClosedHoldSeconds);

            if (veins != null)
            {
                yield return veins.OpenTransition();
            }

            _isTransitioning = false;
        }
    }
}
