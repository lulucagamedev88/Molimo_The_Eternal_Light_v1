using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MolimoByLulucaGameDev
{
    public enum GamepadFamily
    {
        Unknown = 0,
        Xbox = 1,
        PlayStation = 2,
        GenericGamepad = 3
    }

    public enum GamepadLogicalButton
    {
        South = 0,
        East = 1,
        West = 2,
        North = 3,
        LeftShoulder = 4,
        RightShoulder = 5,
        LeftTrigger = 6,
        RightTrigger = 7,
        DPad = 8,
        LeftStick = 9,
        RightStick = 10,
        Start = 11,
        Select = 12
    }

    [Serializable]
    public class GamepadGlyphEntry
    {
        public GamepadLogicalButton button;
        public string xboxPrompt = "A";
        public string playStationPrompt = "Cross";
        public string genericPrompt = "South";

        [Header("Ícones Opcionais (Atribuir apenas se existir arte aprovada)")]
        public Sprite xboxSprite;
        public Sprite playStationSprite;
        public Sprite genericSprite;
    }

    /// <summary>
    /// Abstração de deteção, ligação, desconexão, identificação de família (Xbox / PlayStation / Genérico),
    /// prompts/glyphs configuráveis e vibração opcional para Gamepads via UnityEngine.InputSystem.
    /// </summary>
    public class MolimoGamepadHandler : MonoBehaviour
    {
        [Header("Definições de Vibração")]
        [SerializeField] private MolimoInputSettings inputSettings;

        [Header("Mapeamento Configurável de Prompts & Glyphs")]
        [SerializeField] private List<GamepadGlyphEntry> glyphCatalog = new List<GamepadGlyphEntry>();

        private Gamepad _activeGamepad;
        private GamepadFamily _activeFamily = GamepadFamily.Unknown;
        private Coroutine _rumbleCoroutine;
        private bool _deviceListenerAttached;

        public Gamepad ActiveGamepad => _activeGamepad;
        public GamepadFamily ActiveFamily => _activeFamily;
        public bool HasConnectedGamepad => _activeGamepad != null && _activeGamepad.added;

        public event Action<Gamepad, GamepadFamily> OnGamepadConnected;
        public event Action<Gamepad> OnGamepadDisconnected;
        public event Action<GamepadFamily> OnGamepadFamilyChanged;

        private void Awake()
        {
            EnsureDefaultGlyphCatalog();
            RefreshConnectedGamepad();
        }

        private void OnEnable()
        {
            if (!_deviceListenerAttached)
            {
                InputSystem.onDeviceChange += HandleDeviceChange;
                _deviceListenerAttached = true;
            }
            RefreshConnectedGamepad();
        }

        private void OnDisable()
        {
            StopVibration();
            if (_deviceListenerAttached)
            {
                InputSystem.onDeviceChange -= HandleDeviceChange;
                _deviceListenerAttached = false;
            }
        }

        public void SetSettings(MolimoInputSettings settings)
        {
            inputSettings = settings;
        }

        public void RefreshConnectedGamepad()
        {
            Gamepad candidate = Gamepad.current;
            if (candidate == null && Gamepad.all.Count > 0)
            {
                candidate = Gamepad.all[0];
            }

            SetActiveGamepad(candidate);
        }

        public string GetPromptLabel(GamepadLogicalButton button)
        {
            GamepadGlyphEntry entry = glyphCatalog.Find(g => g.button == button);
            if (entry == null)
            {
                return button.ToString();
            }

            return _activeFamily switch
            {
                GamepadFamily.PlayStation => entry.playStationPrompt,
                GamepadFamily.Xbox => entry.xboxPrompt,
                GamepadFamily.GenericGamepad => entry.genericPrompt,
                _ => entry.xboxPrompt
            };
        }

        /// <summary>
        /// Devolve o Sprite do ícone do botão apenas se tiver sido configurado no catálogo (não inventa arte).
        /// </summary>
        public Sprite GetPromptSprite(GamepadLogicalButton button)
        {
            GamepadGlyphEntry entry = glyphCatalog.Find(g => g.button == button);
            if (entry == null) return null;

            return _activeFamily switch
            {
                GamepadFamily.PlayStation => entry.playStationSprite,
                GamepadFamily.Xbox => entry.xboxSprite,
                _ => entry.genericSprite != null ? entry.genericSprite : entry.xboxSprite
            };
        }

        public void TriggerVibration(float lowFrequency, float highFrequency, float durationSeconds)
        {
            if (!HasConnectedGamepad) return;

            float scale = inputSettings != null ? inputSettings.ResolveVibrationScale() : 0f;
            if (scale <= 0.001f || durationSeconds <= 0f) return;

            float low = Mathf.Clamp01(lowFrequency) * scale;
            float high = Mathf.Clamp01(highFrequency) * scale;

            if (_rumbleCoroutine != null)
            {
                StopCoroutine(_rumbleCoroutine);
            }
            _rumbleCoroutine = StartCoroutine(RunVibrationPulse(_activeGamepad, low, high, durationSeconds));
        }

        public void StopVibration()
        {
            if (_rumbleCoroutine != null)
            {
                StopCoroutine(_rumbleCoroutine);
                _rumbleCoroutine = null;
            }

            if (_activeGamepad != null && _activeGamepad.added)
            {
                _activeGamepad.SetMotorSpeeds(0f, 0f);
            }
        }

        public static GamepadFamily DetectGamepadFamily(Gamepad gamepad)
        {
            if (gamepad == null) return GamepadFamily.Unknown;

            string descriptor = $"{gamepad.description.manufacturer} {gamepad.description.product} {gamepad.name} {gamepad.displayName}".ToLowerInvariant();

            if (descriptor.Contains("sony") ||
                descriptor.Contains("playstation") ||
                descriptor.Contains("dualshock") ||
                descriptor.Contains("dualsense") ||
                descriptor.Contains("ps4") ||
                descriptor.Contains("ps5"))
            {
                return GamepadFamily.PlayStation;
            }

            if (descriptor.Contains("xbox") ||
                descriptor.Contains("microsoft") ||
                descriptor.Contains("xinput"))
            {
                return GamepadFamily.Xbox;
            }

            return GamepadFamily.GenericGamepad;
        }

        private void HandleDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is not Gamepad gamepad) return;

            switch (change)
            {
                case InputDeviceChange.Added:
                case InputDeviceChange.Reconnected:
                case InputDeviceChange.Enabled:
                    SetActiveGamepad(gamepad);
                    break;

                case InputDeviceChange.Removed:
                case InputDeviceChange.Disconnected:
                case InputDeviceChange.Disabled:
                    if (_activeGamepad == gamepad)
                    {
                        StopVibration();
                        OnGamepadDisconnected?.Invoke(gamepad);
                        Gamepad fallback = null;
                        for (int i = 0; i < Gamepad.all.Count; i++)
                        {
                            if (Gamepad.all[i] != gamepad && Gamepad.all[i].added)
                            {
                                fallback = Gamepad.all[i];
                                break;
                            }
                        }
                        SetActiveGamepad(fallback);
                    }
                    break;
            }
        }

        private void SetActiveGamepad(Gamepad candidate)
        {
            GamepadFamily nextFamily = DetectGamepadFamily(candidate);
            bool deviceChanged = _activeGamepad != candidate;
            bool familyChanged = _activeFamily != nextFamily;

            _activeGamepad = candidate;
            _activeFamily = nextFamily;

            if (deviceChanged && _activeGamepad != null)
            {
                OnGamepadConnected?.Invoke(_activeGamepad, _activeFamily);
            }

            if (familyChanged)
            {
                OnGamepadFamilyChanged?.Invoke(_activeFamily);
            }
        }

        private IEnumerator RunVibrationPulse(Gamepad pad, float low, float high, float duration)
        {
            pad.SetMotorSpeeds(low, high);
            yield return new WaitForSecondsRealtime(duration);
            if (pad != null && pad.added)
            {
                pad.SetMotorSpeeds(0f, 0f);
            }
            _rumbleCoroutine = null;
        }

        private void EnsureDefaultGlyphCatalog()
        {
            if (glyphCatalog.Count > 0) return;

            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.South, xboxPrompt = "A", playStationPrompt = "✕", genericPrompt = "Sul" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.East, xboxPrompt = "B", playStationPrompt = "○", genericPrompt = "Este" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.West, xboxPrompt = "X", playStationPrompt = "□", genericPrompt = "Oeste" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.North, xboxPrompt = "Y", playStationPrompt = "△", genericPrompt = "Norte" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.LeftShoulder, xboxPrompt = "LB", playStationPrompt = "L1", genericPrompt = "LB" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.RightShoulder, xboxPrompt = "RB", playStationPrompt = "R1", genericPrompt = "RB" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.LeftTrigger, xboxPrompt = "LT", playStationPrompt = "L2", genericPrompt = "LT" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.RightTrigger, xboxPrompt = "RT", playStationPrompt = "R2", genericPrompt = "RT" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.DPad, xboxPrompt = "D-Pad", playStationPrompt = "D-Pad", genericPrompt = "D-Pad" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.LeftStick, xboxPrompt = "LS", playStationPrompt = "L3", genericPrompt = "LS" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.RightStick, xboxPrompt = "RS", playStationPrompt = "R3", genericPrompt = "RS" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.Start, xboxPrompt = "Menu", playStationPrompt = "Options", genericPrompt = "Start" });
            glyphCatalog.Add(new GamepadGlyphEntry { button = GamepadLogicalButton.Select, xboxPrompt = "View", playStationPrompt = "Create", genericPrompt = "Select" });
        }
    }
}
