using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador da secção Display em Settings:
    /// Screen Resolution, Display Mode (Fullscreen / Windowed / Borderless), VSync, Apply e Cancel/Revert.
    /// </summary>
    public class DisplaySettingsController : MonoBehaviour
    {
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private TMP_Dropdown displayModeDropdown;
        [SerializeField] private Toggle vsyncToggle;

        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

        private void Awake()
        {
            BuildResolutionList();
            BuildDisplayModeList();
        }

        public void BindFromData(MolimoGameSettingsData data)
        {
            if (data == null) return;
            BuildResolutionList();
            BuildDisplayModeList();

            if (resolutionDropdown != null)
            {
                int found = 0;
                for (int i = 0; i < _resolutions.Count; i++)
                {
                    if (_resolutions[i].x == data.resolutionWidth && _resolutions[i].y == data.resolutionHeight)
                    {
                        found = i;
                        break;
                    }
                }
                resolutionDropdown.value = found;
            }

            if (displayModeDropdown != null)
            {
                displayModeDropdown.value = Mathf.Clamp((int)data.displayMode, 0, 2);
            }

            if (vsyncToggle != null)
            {
                vsyncToggle.isOn = data.vSyncEnabled;
            }
        }

        public void WriteToData(MolimoGameSettingsData data)
        {
            if (data == null) return;
            if (resolutionDropdown != null && resolutionDropdown.value >= 0 && resolutionDropdown.value < _resolutions.Count)
            {
                Vector2Int chosen = _resolutions[resolutionDropdown.value];
                data.resolutionWidth = chosen.x;
                data.resolutionHeight = chosen.y;
            }

            if (displayModeDropdown != null)
            {
                data.displayMode = (MolimoDisplayMode)Mathf.Clamp(displayModeDropdown.value, 0, 2);
            }

            if (vsyncToggle != null)
            {
                data.vSyncEnabled = vsyncToggle.isOn;
            }
        }

        private void BuildResolutionList()
        {
            if (_resolutions.Count > 0 && resolutionDropdown != null && resolutionDropdown.options.Count > 0) return;

            _resolutions.Clear();
            _resolutions.Add(new Vector2Int(1920, 1080));
            _resolutions.Add(new Vector2Int(2560, 1080));
            _resolutions.Add(new Vector2Int(3440, 1440));
            _resolutions.Add(new Vector2Int(1280, 720));

            Resolution[] hwResolutions = Screen.resolutions;
            if (hwResolutions != null)
            {
                for (int i = 0; i < hwResolutions.Length; i++)
                {
                    Vector2Int r = new Vector2Int(hwResolutions[i].width, hwResolutions[i].height);
                    if (r.x >= 1280 && r.y >= 720 && !_resolutions.Contains(r))
                    {
                        _resolutions.Add(r);
                    }
                }
            }

            if (resolutionDropdown != null)
            {
                resolutionDropdown.ClearOptions();
                List<string> labels = new List<string>(_resolutions.Count);
                foreach (Vector2Int r in _resolutions)
                {
                    string ratio = Mathf.Abs(((float)r.x / r.y) - (21f / 9f)) < 0.12f ? "21:9" : "16:9";
                    labels.Add($"{r.x} × {r.y} ({ratio})");
                }
                resolutionDropdown.AddOptions(labels);
            }
        }

        private void BuildDisplayModeList()
        {
            if (displayModeDropdown == null || displayModeDropdown.options.Count > 0) return;
            displayModeDropdown.AddOptions(new List<string> { "Fullscreen", "Windowed", "Borderless" });
        }
    }
}
