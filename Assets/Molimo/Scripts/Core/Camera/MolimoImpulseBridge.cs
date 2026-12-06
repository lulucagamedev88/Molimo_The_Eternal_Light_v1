using UnityEngine;
using Unity.Cinemachine;

namespace MolimoByLulucaGameDev
{
    [AddComponentMenu("Molimo/Camera/Molimo Impulse Bridge")]
    [DefaultExecutionOrder(3000)]
    public class MolimoImpulseBridge : MonoBehaviour
    {
        [Tooltip("Câmara que recebe as vibrações. Vazio = câmara controlada pelo CinemachineBrain (a principal do Core).")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Canais de impulso que a ponte reencaminha para a câmara. Default: todos os canais, de todas as cenas carregadas.")]
        [CinemachineImpulseChannelProperty]
        [SerializeField] private int channelMask = ~0;

        [Tooltip("Ganho aplicado ao sinal reencaminhado. 1 = força normal. Se o shake vier duplicado (alguma vcam com Impulse Listener padrão também ativa), reduz este valor.")]
        [SerializeField] private float gain = 1f;

        [Tooltip("Ative para calcular a distância em 2D (ignora Z).")]
        [SerializeField] private bool use2DDistance = false;

        [Tooltip("Ative para processar o sinal no espaço da câmara.")]
        [SerializeField] private bool useCameraSpace = true;

        private static MolimoImpulseBridge instance;

        private CinemachineBrain cachedBrain;
        private Camera cachedMainCamera;
        private Transform lastShakenTransform;
        private Vector3 lastPositionOffset;
        private Quaternion lastRotationOffset = Quaternion.identity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<MolimoImpulseBridge>() != null) return;

            var go = new GameObject("Molimo Impulse Bridge");
            go.AddComponent<MolimoImpulseBridge>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void LateUpdate()
        {
            Camera cam = ResolveCamera();
            if (cam == null) return;

            Transform camTransform = cam.transform;
            RestoreOffsets(camTransform);

            bool haveImpulse = CinemachineImpulseManager.Instance.GetImpulseAt(
                camTransform.position,
                use2DDistance,
                channelMask,
                out Vector3 impulsePos,
                out Quaternion impulseRot);

            if (!haveImpulse) return;

            impulseRot = Quaternion.SlerpUnclamped(Quaternion.identity, impulseRot, gain);
            impulsePos *= gain;

            if (useCameraSpace)
                impulsePos = camTransform.rotation * impulsePos;

            camTransform.position += impulsePos;
            camTransform.rotation = impulseRot * camTransform.rotation;

            lastShakenTransform = camTransform;
            lastPositionOffset = impulsePos;
            lastRotationOffset = impulseRot;
        }

        private void RestoreOffsets(Transform camTransform)
        {
            if (lastShakenTransform == null) return;

            if (camTransform == lastShakenTransform)
            {
                camTransform.position -= lastPositionOffset;
                camTransform.rotation = Quaternion.Inverse(lastRotationOffset) * camTransform.rotation;
            }

            lastShakenTransform = null;
            lastPositionOffset = Vector3.zero;
            lastRotationOffset = Quaternion.identity;
        }

        private Camera ResolveCamera()
        {
            if (targetCamera != null) return targetCamera;

            if (cachedBrain == null)
                cachedBrain = FindFirstObjectByType<CinemachineBrain>();

            if (cachedBrain != null && cachedBrain.OutputCamera != null)
                return cachedBrain.OutputCamera;

            if (cachedMainCamera == null)
                cachedMainCamera = Camera.main;

            return cachedMainCamera;
        }
    }
}
