using UnityEngine;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Configuração central do UI Kit de MOLIMO (Resolução de Referência, Safe Area, Pixel Art e Gameplay HUD).
    /// Armazenado em Assets/UI_Kit_Molimo_LulucaGamedev/Settings/MolimoUIConfig.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "MolimoUIConfig", menuName = "Molimo/Settings/UI Config")]
    public class MolimoUIConfigSO : ScriptableObject
    {
        [Header("Resolução & Escala Pixel Art")]
        [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);
        [SerializeField] [Range(0f, 1f)] private float canvasMatchWidthOrHeight = 0.5f;
        [SerializeField] private float referencePixelsPerUnit = 64f;
        [SerializeField] private float spritePixelsPerUnit = 16f;
        [SerializeField] private bool enableSafeAreaHandling = true;

        [Header("Veias do Reino (The Veins)")]
        [SerializeField] [Range(0f, 0.3f)] private float panelVeinsOpacity = 0.085f;
        [SerializeField] [Range(0f, 0.3f)] private float backgroundVeinsOpacity = 0.10f;
        [SerializeField] private Vector2 veinsTileSizePixels = new Vector2(320f, 200f);

        [Header("HUD — Limites & Carga Especial")]
        [SerializeField] [Range(0.1f, 0.5f)] private float criticalHealthThreshold = 0.25f;
        [SerializeField] [Range(0.1f, 0.5f)] private float lowStaminaThreshold = 0.25f;
        [SerializeField] [Range(5, 15)] private int requiredEnemyDefeatsForSpecial = 10;

        [Header("Player Registration")]
        [SerializeField] [Range(8, 24)] private int playerNameMaxLength = 16;
        [SerializeField] private bool virtualKeyboardIncludeNumbers = true;

        public Vector2 ReferenceResolution => referenceResolution;
        public float CanvasMatchWidthOrHeight => canvasMatchWidthOrHeight;
        public float ReferencePixelsPerUnit => referencePixelsPerUnit;
        public float SpritePixelsPerUnit => spritePixelsPerUnit;
        public bool EnableSafeAreaHandling => enableSafeAreaHandling;
        public float PanelVeinsOpacity => panelVeinsOpacity;
        public float BackgroundVeinsOpacity => backgroundVeinsOpacity;
        public Vector2 VeinsTileSizePixels => veinsTileSizePixels;
        public float CriticalHealthThreshold => criticalHealthThreshold;
        public float LowStaminaThreshold => lowStaminaThreshold;
        public int RequiredEnemyDefeatsForSpecial => requiredEnemyDefeatsForSpecial;
        public int PlayerNameMaxLength => playerNameMaxLength;
        public bool VirtualKeyboardIncludeNumbers => virtualKeyboardIncludeNumbers;
    }
}
