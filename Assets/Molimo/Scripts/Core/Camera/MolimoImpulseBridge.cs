using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Ponte única entre os CinemachineImpulseSource (em qualquer cena carregada) e a câmara principal.
    /// O Impulse Manager do Cinemachine é global: esta ponte lê o impulso diretamente do manager
    /// e aplica-o à câmara DEPOIS de o CinemachineBrain escrever a pose (order 3000), pelo que
    /// funciona mesmo com os impactos noutra cena (Levels carregados em aditivo).
    /// </summary>
    [AddComponentMenu("Molimo/Camera/Molimo Impulse Bridge")]
    [DefaultExecutionOrder(3000)]
    public class MolimoImpulseBridge : MonoBehaviour
    {
        [Tooltip("Câmara principal que recebe as vibrações. Vazio = Camera.main (a câmara com tag MainCamera do Core).")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Canais de impulso que a ponte reencaminha para a câmara. Default: todos os canais, de todas as cenas carregadas.")]
        [CinemachineImpulseChannelProperty]
        [SerializeField] private int channelMask = ~0;

        [Tooltip("Ganho aplicado ao sinal reencaminhado. 1 = força normal do impulso.")]
        [SerializeField] private float gain = 1f;

        [Tooltip("Ative para calcular a distância em 2D (ignora a altura da câmara).")]
        [SerializeField] private bool use2DDistance = false;

        [Tooltip("Ative para processar o sinal no espaço da câmara (como o Impulse Listener padrão).")]
        [SerializeField] private bool useCameraSpace = true;

        [Tooltip("Desliga os CinemachineImpulseListener das vcams — a ponte passa a ser o único caminho do shake, evitando shake duplicado.")]
        [SerializeField] private bool disableStandardListeners = true;

        [Tooltip("Regista no Console a câmara escolhida e cada impulso recebido (com limite de frequência) — útil para confirmar a cadeia e afinar o Gain.")]
        [SerializeField] private bool logDiagnostics = true;

        [Tooltip("Injeta um impulso de teste diretamente no manager do Cinemachine (2.5s após o arranque) para validar a cadeia manager→câmara, independente dos ImpulseSources do jogo.")]
        [SerializeField] private bool runSelfTest = true;

        private static MolimoImpulseBridge instance;
        private bool autoCreated;

        private Camera cachedMainCamera;
        private float nextImpulseLogTime;
        private float nextStatusLogTime;
        private int statusLogCount;
        private float lastImpulseSensedTime = -1f;
        private float selfTestInjectTime;
        private float selfTestDeadline;
        private bool selfTestInjected;
        private bool selfTestDone;

        private readonly List<Camera> shakenCameras = new();
        private readonly List<Vector3> shakenFinalPositions = new();
        private readonly List<Quaternion> shakenFinalRotations = new();
        private readonly List<Vector3> appliedPositionOffsets = new();
        private readonly List<Quaternion> appliedRotationOffsets = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<MolimoImpulseBridge>() != null) return;

            var go = new GameObject("Molimo Impulse Bridge");
            MolimoImpulseBridge bridge = go.AddComponent<MolimoImpulseBridge>();
            bridge.autoCreated = true;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                // Um componente colocado à mão na cena tem prioridade sobre o bootstrap automático.
                if (!autoCreated && instance.autoCreated)
                {
                    Destroy(instance.gameObject);
                }
                else
                {
                    Destroy(gameObject);
                    return;
                }
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            DisableStandardListeners();

            nextStatusLogTime = Time.unscaledTime + 2f;
            selfTestInjectTime = Time.unscaledTime + 2.5f;
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => DisableStandardListeners();

        private void DisableStandardListeners()
        {
            if (!disableStandardListeners) return;

            CinemachineImpulseListener[] listeners =
                FindObjectsByType<CinemachineImpulseListener>(FindObjectsInactive.Exclude);

            int disabled = 0;
            for (int i = 0; i < listeners.Length; i++)
            {
                if (listeners[i].enabled)
                {
                    listeners[i].enabled = false;
                    disabled++;
                }
            }

            if (disabled > 0)
                Debug.Log($"[MolimoImpulseBridge] {disabled} CinemachineImpulseListener padrão desligado(s) — a ponte assume o shake.", this);
        }

        private void LateUpdate()
        {
            Camera main = ResolveCamera();
            if (main == null) return;

            RestoreOffsets();

            bool haveImpulse = CinemachineImpulseManager.Instance.GetImpulseAt(
                main.transform.position,
                use2DDistance,
                channelMask,
                out Vector3 impulsePos,
                out Quaternion impulseRot);

            if (logDiagnostics)
            {
                if (haveImpulse) lastImpulseSensedTime = Time.unscaledTime;
                LogStatus(main);
            }

            UpdateSelfTest(main, haveImpulse);

            if (!haveImpulse) return;

            impulseRot = Quaternion.SlerpUnclamped(Quaternion.identity, impulseRot, gain);
            impulsePos *= gain;

            if (useCameraSpace)
                impulsePos = main.transform.rotation * impulsePos;

            if (logDiagnostics && Time.unscaledTime >= nextImpulseLogTime)
            {
                nextImpulseLogTime = Time.unscaledTime + 1f;
                Debug.Log($"[MolimoImpulseBridge] Impulso aplicado a '{main.name}': offset {impulsePos:F3} (magnitude {impulsePos.magnitude:F3}). Tremor subtil demais? Aumenta o Gain no Inspector.", main);
            }

            ApplyShake(main, impulsePos, impulseRot);

            if (main.TryGetComponent(out UniversalAdditionalCameraData urp))
            {
                var stack = urp.cameraStack;
                for (int i = 0; i < stack.Count; i++)
                {
                    Camera overlay = stack[i];
                    if (overlay == null) continue;
                    if (overlay.transform.IsChildOf(main.transform)) continue;
                    ApplyShake(overlay, impulsePos, impulseRot);
                }
            }
        }

        private void ApplyShake(Camera cam, Vector3 pos, Quaternion rot)
        {
            Transform camTransform = cam.transform;
            camTransform.position += pos;
            camTransform.rotation = rot * camTransform.rotation;

            shakenCameras.Add(cam);
            shakenFinalPositions.Add(camTransform.position);
            shakenFinalRotations.Add(camTransform.rotation);
            appliedPositionOffsets.Add(pos);
            appliedRotationOffsets.Add(rot);
        }

        private void RestoreOffsets()
        {
            for (int i = 0; i < shakenCameras.Count; i++)
            {
                Camera cam = shakenCameras[i];
                if (cam == null) continue;

                Transform camTransform = cam.transform;

                // Só devolve o shake se a câmara ainda tiver a pose que a ponte lhe deixou
                // (ninguém a mexeu entretanto). Se o brain já reescreveu a pose este frame,
                // restaurar corromperia a pose nova e anulava o shake.
                if ((camTransform.position - shakenFinalPositions[i]).sqrMagnitude < 0.000001f &&
                    Quaternion.Angle(camTransform.rotation, shakenFinalRotations[i]) < 0.01f)
                {
                    camTransform.position -= appliedPositionOffsets[i];
                    camTransform.rotation = Quaternion.Inverse(appliedRotationOffsets[i]) * camTransform.rotation;
                }
            }

            shakenCameras.Clear();
            shakenFinalPositions.Clear();
            shakenFinalRotations.Clear();
            appliedPositionOffsets.Clear();
            appliedRotationOffsets.Clear();
        }

        private void LogStatus(Camera main)
        {
            if (Time.unscaledTime < nextStatusLogTime || statusLogCount >= 6) return;
            nextStatusLogTime = Time.unscaledTime + 5f;
            statusLogCount++;

            CinemachineImpulseSource[] sources = FindObjectsByType<CinemachineImpulseSource>(FindObjectsInactive.Exclude);
            string since = lastImpulseSensedTime < 0f
                ? "nunca"
                : $"{Time.unscaledTime - lastImpulseSensedTime:F1}s atrás";

            Debug.Log($"[MolimoImpulseBridge] Estado: {sources.Length} ImpulseSource nas cenas carregadas | último impulso sentido: {since}", main);
        }

        private void UpdateSelfTest(Camera main, bool impulseSensed)
        {
            if (!runSelfTest || !logDiagnostics || selfTestDone) return;

            if (!selfTestInjected)
            {
                if (Time.unscaledTime < selfTestInjectTime) return;

                var e = CinemachineImpulseManager.Instance.NewImpulseEvent();
                e.Envelope = new CinemachineImpulseManager.EnvelopeDefinition { SustainTime = 0.25f };
                e.SignalSource = new SelfTestSignal();
                e.Position = main.transform.position;
                e.Radius = 9999999f;
                e.Channel = 1;
                e.DirectionMode = CinemachineImpulseManager.ImpulseEvent.DirectionModes.Fixed;
                e.DissipationDistance = 0f;
                e.PropagationSpeed = 9999999f;
                CinemachineImpulseManager.Instance.AddImpulseEvent(e);

                selfTestInjected = true;
                selfTestDeadline = Time.unscaledTime + 2f;
                Debug.Log("[MolimoImpulseBridge] Auto-teste: impulso injetado diretamente no manager (deves ver a câmara tremer ~0.25s)…", main);
                return;
            }

            if (impulseSensed)
            {
                selfTestDone = true;
                Debug.Log("[MolimoImpulseBridge] Auto-teste OK: a ponte sentiu o impulso injetado — a cadeia manager→câmara funciona. Se os impactos do jogo não abanarem a câmara, o problema está nos ImpulseSources/callers do jogo.", main);
                return;
            }

            if (Time.unscaledTime > selfTestDeadline)
            {
                selfTestDone = true;
                Debug.LogWarning("[MolimoImpulseBridge] Auto-teste FALHOU: o manager do Cinemachine não devolveu o impulso injetado — envia este log ao teu assistente para investigar a versão do pacote.", main);
            }
        }

        private class SelfTestSignal : ISignalSource6D
        {
            public float SignalDuration => 0.25f;

            public void GetSignal(float timeSinceSignalStart, out Vector3 pos, out Quaternion rot)
            {
                float decay = 1f - Mathf.Clamp01(timeSinceSignalStart / SignalDuration);
                pos = new Vector3(0.4f, 0.3f, 0f) * decay;
                rot = Quaternion.identity;
            }
        }

        private Camera ResolveCamera()
        {
            if (targetCamera != null) return targetCamera;

            if (cachedMainCamera != null && cachedMainCamera.isActiveAndEnabled)
                return cachedMainCamera;
            cachedMainCamera = null;

            // A câmara certa é a Base controlada por um CinemachineBrain. Outras câmaras
            // (a overlay Silhouette, ou a câmara solta na própria vcam) também podem ter
            // a tag MainCamera, pelo que Camera.main sozinho não é fiável.
            Camera best = null;
            int bestScore = -1;
            CinemachineBrain[] brains =
                FindObjectsByType<CinemachineBrain>(FindObjectsInactive.Exclude);

            for (int i = 0; i < brains.Length; i++)
            {
                Camera cam = brains[i].OutputCamera;
                if (cam == null || !cam.enabled || !IsBaseCamera(cam)) continue;

                int score = 0;
                if (cam.CompareTag("MainCamera")) score += 2;
                if (HasOverlayCameras(cam)) score += 1;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = cam;
                }
            }

            if (best == null)
                best = Camera.main;

            if (best != null)
            {
                cachedMainCamera = best;
                if (logDiagnostics)
                    Debug.Log($"[MolimoImpulseBridge] Câmara alvo do shake: '{best.name}' (cena '{best.gameObject.scene.name}').", best);
            }
            return best;
        }

        private static bool IsBaseCamera(Camera cam)
        {
            return !cam.TryGetComponent(out UniversalAdditionalCameraData urp)
                || urp.renderType == CameraRenderType.Base;
        }

        private static bool HasOverlayCameras(Camera cam)
        {
            return cam.TryGetComponent(out UniversalAdditionalCameraData urp)
                && urp.cameraStack != null
                && urp.cameraStack.Count > 0;
        }
    }
}
