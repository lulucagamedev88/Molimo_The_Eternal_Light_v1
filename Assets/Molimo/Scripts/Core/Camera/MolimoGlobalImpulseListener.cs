using UnityEngine;
using Unity.Cinemachine;

namespace MolimoByLulucaGameDev
{
    [AddComponentMenu("Molimo/Camera/Molimo Global Impulse Listener")]
    [ExecuteAlways]
    public class MolimoGlobalImpulseListener : CinemachineExtension
    {
        [Tooltip("Quando aplicar o impulso no pipeline da vcam. Default: depois do Noise (igual ao Impulse Listener padrão).")]
        [SerializeField] private CinemachineCore.Stage applyAfter = CinemachineCore.Stage.Noise;

        [Tooltip("Impulsos em canais fora desta máscara são ignorados. Default: todos os canais.")]
        [CinemachineImpulseChannelProperty]
        [SerializeField] private int channelMask = ~0;

        [Tooltip("Ganho aplicado ao sinal de impulso. 1 = força normal.")]
        [SerializeField] private float gain = 1f;

        [Tooltip("Ative para calcular a distância em 2D (ignora Z).")]
        [SerializeField] private bool use2DDistance = false;

        [Tooltip("Ative para processar o sinal no espaço da câmara.")]
        [SerializeField] private bool useCameraSpace = true;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage,
            ref CameraState state,
            float deltaTime)
        {
            if (stage != applyAfter || deltaTime < 0f) return;

            bool haveImpulse = CinemachineImpulseManager.Instance.GetImpulseAt(
                state.GetFinalPosition(),
                use2DDistance,
                channelMask,
                out Vector3 impulsePos,
                out Quaternion impulseRot);

            if (!haveImpulse) return;

            impulseRot = Quaternion.SlerpUnclamped(Quaternion.identity, impulseRot, gain);
            impulsePos *= gain;

            if (useCameraSpace)
                impulsePos = state.RawOrientation * impulsePos;

            state.PositionCorrection += impulsePos;
            state.OrientationCorrection = state.OrientationCorrection * impulseRot;
        }
    }
}
