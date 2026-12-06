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

        private static MolimoImpulseBridge instance;
        private bool autoCreated;

        private Camera cachedMainCamera;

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
                FindObjectsByType<CinemachineImpulseListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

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

            if (!haveImpulse) return;

            impulseRot = Quaternion.SlerpUnclamped(Quaternion.identity, impulseRot, gain);
            impulsePos *= gain;

            if (useCameraSpace)
                impulsePos = main.transform.rotation * impulsePos;

            ApplyShake(main, impulsePos, impulseRot);

            if (main.TryGetComponent(out UniversalAdditionalCameraData urp))
            {
                var stack = urp.cameraStack;
                for (int i = 0; i < stack.Count; i++)
                {
                    if (stack[i] != null)
                        ApplyShake(stack[i], impulsePos, impulseRot);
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

        private Camera ResolveCamera()
        {
            if (targetCamera != null) return targetCamera;

            if (cachedMainCamera == null)
                cachedMainCamera = Camera.main;

            if (cachedMainCamera == null)
            {
                CinemachineBrain brain = FindFirstObjectByType<CinemachineBrain>();
                if (brain != null)
                    cachedMainCamera = brain.OutputCamera;
            }

            return cachedMainCamera;
        }
    }
}
