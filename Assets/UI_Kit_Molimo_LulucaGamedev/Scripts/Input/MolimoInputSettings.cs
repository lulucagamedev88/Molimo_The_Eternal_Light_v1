using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Configuração centralizada de entrada exclusiva por Gamepad para MOLIMO — A Luz Eterna.
    /// Expõe deadzones, sensibilidade de movimento, temporização de navegação UI e vibração opcional.
    /// </summary>
    [CreateAssetMenu(fileName = "MolimoInputSettings", menuName = "Molimo/Settings/Gamepad Input Settings")]
    public class MolimoInputSettings : ScriptableObject
    {
        [Header("Analógicos (Sticks)")]
        [SerializeField] [Range(0.05f, 0.45f)] private float leftStickDeadzone = 0.18f;
        [SerializeField] [Range(0.05f, 0.45f)] private float rightStickDeadzone = 0.18f;
        [SerializeField] [Range(0.25f, 2.0f)] private float movementSensitivity = 1.0f;

        [Header("Navegação UI por Gamepad")]
        [SerializeField] [Range(0.15f, 1.0f)] private float uiNavigationRepeatDelay = 0.42f;
        [SerializeField] [Range(0.04f, 0.40f)] private float uiNavigationRepeatRate = 0.12f;

        [Header("Vibração / Háptica (Opcional)")]
        [SerializeField] private bool controllerVibrationEnabled = true;
        [SerializeField] [Range(0f, 1f)] private float vibrationIntensity = 0.65f;

        public float LeftStickDeadzone
        {
            get => leftStickDeadzone;
            set => leftStickDeadzone = Mathf.Clamp(value, 0.05f, 0.45f);
        }

        public float RightStickDeadzone
        {
            get => rightStickDeadzone;
            set => rightStickDeadzone = Mathf.Clamp(value, 0.05f, 0.45f);
        }

        public float MovementSensitivity
        {
            get => movementSensitivity;
            set => movementSensitivity = Mathf.Clamp(value, 0.25f, 2.0f);
        }

        public float UINavigationRepeatDelay
        {
            get => uiNavigationRepeatDelay;
            set => uiNavigationRepeatDelay = Mathf.Clamp(value, 0.15f, 1.0f);
        }

        public float UINavigationRepeatRate
        {
            get => uiNavigationRepeatRate;
            set => uiNavigationRepeatRate = Mathf.Clamp(value, 0.04f, 0.40f);
        }

        public bool ControllerVibrationEnabled
        {
            get => controllerVibrationEnabled;
            set => controllerVibrationEnabled = value;
        }

        public float VibrationIntensity
        {
            get => vibrationIntensity;
            set => vibrationIntensity = Mathf.Clamp01(value);
        }

        /// <summary>
        /// Aplica deadzone radial com reescalonamento suave para eliminar drift e garantir diagonais corretas.
        /// </summary>
        public Vector2 ApplyStickDeadzone(Vector2 rawStick, bool isLeftStick = true)
        {
            float deadzone = isLeftStick ? leftStickDeadzone : rightStickDeadzone;
            float mag = rawStick.magnitude;

            if (mag <= deadzone || deadzone >= 0.999f)
            {
                return Vector2.zero;
            }

            float rescaled = Mathf.Clamp01((mag - deadzone) / (1f - deadzone));
            return (rawStick / mag) * rescaled;
        }

        /// <summary>
        /// Calcula a intensidade efetiva dos motores de vibração respeitando a opção global.
        /// </summary>
        public float ResolveVibrationScale()
        {
            return controllerVibrationEnabled ? Mathf.Clamp01(vibrationIntensity) : 0f;
        }
    }
}
