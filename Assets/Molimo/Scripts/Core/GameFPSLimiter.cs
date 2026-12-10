using UnityEngine;
using UnityEngine.SceneManagement;

namespace MolimoByLulucaGameDev
{

    /// <summary>
    /// Alvos de FPS do jogo. Unlimited usa o valor -1 (sem limite, respeitando vSync desligado).
    /// </summary>
    public enum GameFpsTarget
    {
        Unlimited = 0,
        Fps8 = 8,
        Fps12 = 12,
        Fps24 = 24,
        Fps30 = 30
    }

    /// <summary>
    /// Limiter global de FPS para o look retro (8/12/24/30).
    /// Colocar uma unica vez no bootstrap do Core. Persiste entre cenas e
    /// reaplica o alvo a cada sceneLoaded (o editor/build pode repor o valor).
    /// Nota: o vSync e forcado a 0, caso contrario o targetFrameRate nao tem efeito.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Molimo/Core/Game FPS Limiter")]
    public class GameFPSLimiter : MonoBehaviour
    {

        public static GameFPSLimiter Instance { get; private set; }

        [Header("=== FPS Global (retro) ===")]
        [Tooltip("Alvo de FPS do jogo: 8, 12, 24 ou 30 (Unlimited desliga o limite). " +
                 "E o alvo global de render/animacao (Application.targetFrameRate).")]
        [SerializeField] private GameFpsTarget targetFps = GameFpsTarget.Fps30;

        [Tooltip("Reaplica o alvo sempre que uma cena e carregada (Core + Level aditivo). " +
                 "Evita que o valor seja reposto por imports ou scripts de terceiros.")]
        [SerializeField] private bool reapplyOnSceneLoaded = true;

        [Tooltip("Mantem este objeto entre cenas. O Core ja e persistente no fluxo aditivo, " +
                 "mas por seguranca o limiter sobrevive mesmo fora do Core.")]
        [SerializeField] private bool dontDestroyOnLoad = true;

        [Tooltip("Escreve no Console o alvo aplicado (util para confirmar o setup).")]
        [SerializeField] private bool logOnApply = false;

        public GameFpsTarget TargetFps
        {
            get => targetFps;
            set
            {
                targetFps = value;
                ApplyFps();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning(
                    $"[GameFPSLimiter] Ja existe uma instancia ativa ({Instance.name}). " +
                    $"Destruindo duplicata em '{name}'.", this);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject);
            ApplyFps();
        }

        private void OnEnable()
        {
            if (reapplyOnSceneLoaded) SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Muda o FPS em runtime (menus de opcoes, debug, etc).
        /// Sem instancia ativa aplica diretamente (fallback seguro).
        /// </summary>
        public static void SetFps(GameFpsTarget fps)
        {
            if (Instance != null)
            {
                Instance.TargetFps = fps;
                return;
            }
            ApplyTarget(fps);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyFps();
        }

        private void ApplyFps()
        {
            ApplyTarget(targetFps);
        }

        private static void ApplyTarget(GameFpsTarget fps)
        {
            // Sem isto o targetFrameRate e ignorado pelo player.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = fps == GameFpsTarget.Unlimited ? -1 : (int)fps;

            if (Instance != null && Instance.logOnApply)
            {
                Debug.Log($"[GameFPSLimiter] targetFrameRate = {Application.targetFrameRate}", Instance);
            }
        }
    }
}
