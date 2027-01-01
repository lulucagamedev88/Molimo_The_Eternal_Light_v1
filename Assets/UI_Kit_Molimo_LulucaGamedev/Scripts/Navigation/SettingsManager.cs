using System;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    public enum MolimoDisplayMode
    {
        Fullscreen = 0,
        Windowed = 1,
        Borderless = 2
    }

    public enum MolimoSettingsCategory
    {
        Control = 0,
        Audio = 1,
        Language = 2,
        Display = 3
    }

    [Serializable]
    public class MolimoGameSettingsData
    {
        // Control
        public float leftStickDeadzone = 0.18f;
        public float rightStickDeadzone = 0.18f;
        public float movementSensitivity = 1.0f;
        public bool vibrationEnabled = true;

        // Audio
        public float masterVolume = 0.85f;
        public float musicVolume = 0.75f;
        public float sfxVolume = 0.85f;
        public float uiVolume = 0.85f;

        // Display
        public int resolutionWidth = 1920;
        public int resolutionHeight = 1080;
        public MolimoDisplayMode displayMode = MolimoDisplayMode.Borderless;
        public bool vSyncEnabled = true;

        // Language (Temporariamente Indisponível)
        public bool languageUnavailableNotice = true;

        public MolimoGameSettingsData Clone()
        {
            return (MolimoGameSettingsData)MemberwiseClone();
        }
    }

    /// <summary>
    /// Gestor central de definições do jogo (Control, Audio, Display e Language marcado como indisponível).
    /// Persiste preferências em PlayerPrefs e aplica alterações reais ao motor Unity.
    /// </summary>
    public class SettingsManager : MonoBehaviour
    {
        private const string PrefKey = "Molimo_GameSettings_V2";

        public static SettingsManager Instance { get; private set; }

        [SerializeField] private MolimoInputSettings inputSettingsAsset;

        private MolimoGameSettingsData _current = new MolimoGameSettingsData();

        public MolimoGameSettingsData Current => _current;
        public float MasterVolume => _current != null ? _current.masterVolume : 1f;
        public float MusicVolume => _current != null ? _current.musicVolume : 1f;

        public event Action<MolimoGameSettingsData> OnSettingsChanged;

        public static SettingsManager EnsureExists()
        {
            if (Instance != null) return Instance;
            SettingsManager existing = FindAnyObjectByType<SettingsManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("Molimo_SettingsManager");
            return go.AddComponent<SettingsManager>();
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
            LoadSettings();
            ApplyRuntimeAudioAndControls();
        }

        public void ApplyAndSave(MolimoGameSettingsData next, bool applyDisplay = true)
        {
            if (next == null) return;
            _current = next.Clone();
            SaveSettings();

            ApplyRuntimeAudioAndControls();
            if (applyDisplay)
            {
                ApplyRuntimeDisplay();
            }

            OnSettingsChanged?.Invoke(_current);
        }

        public void RestoreDefaultControls()
        {
            _current.leftStickDeadzone = 0.18f;
            _current.rightStickDeadzone = 0.18f;
            _current.movementSensitivity = 1.0f;
            _current.vibrationEnabled = true;
            SaveSettings();
            ApplyRuntimeAudioAndControls();
            OnSettingsChanged?.Invoke(_current);
        }

        public void ApplyRuntimeAudioAndControls()
        {
            AudioListener.volume = Mathf.Clamp01(_current.masterVolume);

            UIAudioSettings uiAudio = FindAnyObjectByType<UIAudioSettings>();
            if (uiAudio != null)
            {
                uiAudio.ApplyAllChannels(_current.masterVolume, _current.musicVolume, _current.sfxVolume, _current.uiVolume, true);
            }

            MolimoInputSettings targetInput = inputSettingsAsset != null
                ? inputSettingsAsset
                : (MolimoInputManager.Instance != null ? MolimoInputManager.Instance.Settings : null);
            if (targetInput != null)
            {
                targetInput.LeftStickDeadzone = _current.leftStickDeadzone;
                targetInput.RightStickDeadzone = _current.rightStickDeadzone;
                targetInput.MovementSensitivity = _current.movementSensitivity;
                targetInput.ControllerVibrationEnabled = _current.vibrationEnabled;
            }
        }

        public void ApplyRuntimeDisplay()
        {
            FullScreenMode mode = _current.displayMode switch
            {
                MolimoDisplayMode.Fullscreen => FullScreenMode.ExclusiveFullScreen,
                MolimoDisplayMode.Windowed => FullScreenMode.Windowed,
                _ => FullScreenMode.FullScreenWindow
            };

            int w = Mathf.Max(1280, _current.resolutionWidth);
            int h = Mathf.Max(720, _current.resolutionHeight);
            Screen.SetResolution(w, h, mode);
            QualitySettings.vSyncCount = _current.vSyncEnabled ? 1 : 0;
        }

        private void SaveSettings()
        {
            string json = JsonUtility.ToJson(_current, true);
            PlayerPrefs.SetString(PrefKey, json);
            PlayerPrefs.Save();
        }

        private void LoadSettings()
        {
            if (PlayerPrefs.HasKey(PrefKey))
            {
                string json = PlayerPrefs.GetString(PrefKey, string.Empty);
                MolimoGameSettingsData loaded = JsonUtility.FromJson<MolimoGameSettingsData>(json);
                if (loaded != null) _current = loaded;
            }
        }
    }
}
