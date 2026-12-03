using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador modular do Mapa do Mundo (World Map) para Unity 6.5 (uGUI).
    /// Separa a navegação direcional (N/S/E/O), marcadores, posição de Kim e painéis
    /// da imagem cartográfica final substituível.
    /// </summary>
    public class MolimoWorldMapController : MonoBehaviour
    {
        [Header("Área Cartográfica Substituível")]
        [SerializeField] private RectTransform mapViewportRect;
        [SerializeField] private RectTransform mapContentRect;
        [SerializeField] private Image cartographyArtworkImage;

        [Header("Navegação Direcional (Norte / Sul / Este / Oeste)")]
        [SerializeField] private Button northButton;
        [SerializeField] private Button southButton;
        [SerializeField] private Button eastButton;
        [SerializeField] private Button westButton;
        [SerializeField] private float panStepPixels = 160f;
        [SerializeField] private float panSmoothSpeed = 10f;
        [SerializeField] private bool enableKeyboardPan = true;

        [Header("Sprites dos Botões Direcionais")]
        [SerializeField] private Sprite dirNormalSprite;
        [SerializeField] private Sprite dirActiveSprite;
        [SerializeField] private Sprite dirDisabledSprite;

        [Header("Marcador Exclusivo da Protagonista (Kim)")]
        [SerializeField] private RectTransform kimMarkerRect;
        [SerializeField] private Vector2 kimNormalizedPosition = new Vector2(0.5f, 0.5f);

        [Header("Submódulos Opcionais")]
        [SerializeField] private MolimoWorldMapInfoPanel infoPanel;
        [SerializeField] private MolimoWorldMapLegendView legendView;

        [Header("Regiões e Marcadores Configuráveis")]
        [SerializeField] private List<MapRegionData> regions = new List<MapRegionData>();
        [SerializeField] private List<MapMarkerData> markers = new List<MapMarkerData>();

        private Vector2 _targetOffset;
        private Vector2 _currentOffset;
        private CompassDirection? _activeDirection;

        public event Action<MapRegionData> OnRegionSelected;
        public event Action<MapMarkerData> OnMarkerSelected;

        private void Awake()
        {
            BindDirectionButtons();
            CenterOnKim();
        }

        private void Update()
        {
            if (enableKeyboardPan)
            {
                HandleKeyboardPanInput();
            }

            if (mapContentRect != null)
            {
                _currentOffset = Vector2.Lerp(_currentOffset, _targetOffset, Time.unscaledDeltaTime * panSmoothSpeed);
                mapContentRect.anchoredPosition = _currentOffset;
            }
        }

        private void BindDirectionButtons()
        {
            if (northButton != null) northButton.onClick.AddListener(PanNorth);
            if (southButton != null) southButton.onClick.AddListener(PanSouth);
            if (eastButton != null) eastButton.onClick.AddListener(PanEast);
            if (westButton != null) westButton.onClick.AddListener(PanWest);
        }

        /// <summary>
        /// Substitui a ilustração cartográfica final sem alterar marcadores ou navegação.
        /// </summary>
        public void SetCartographyArtwork(Sprite finalMapArtwork)
        {
            if (cartographyArtworkImage == null) return;
            cartographyArtworkImage.sprite = finalMapArtwork;
            cartographyArtworkImage.enabled = finalMapArtwork != null;
        }

        /// <summary>
        /// Reposiciona o marcador exclusivo de Kim independentemente da textura de fundo.
        /// </summary>
        public void SetKimNormalizedPosition(Vector2 normalized01)
        {
            kimNormalizedPosition = new Vector2(Mathf.Clamp01(normalized01.x), Mathf.Clamp01(normalized01.y));
            if (kimMarkerRect != null && mapContentRect != null)
            {
                Vector2 size = mapContentRect.rect.size;
                kimMarkerRect.anchoredPosition = new Vector2(
                    (kimNormalizedPosition.x - 0.5f) * size.x,
                    (kimNormalizedPosition.y - 0.5f) * size.y
                );
            }
        }

        public void CenterOnKim()
        {
            SetKimNormalizedPosition(kimNormalizedPosition);
            if (mapContentRect == null) return;
            Vector2 size = mapContentRect.rect.size;
            _targetOffset = ClampOffset(new Vector2(
                -(kimNormalizedPosition.x - 0.5f) * size.x,
                -(kimNormalizedPosition.y - 0.5f) * size.y
            ));
            _currentOffset = _targetOffset;
            mapContentRect.anchoredPosition = _currentOffset;
            RefreshDirectionButtonStates();
        }

        public void PanNorth() => Pan(CompassDirection.North);
        public void PanSouth() => Pan(CompassDirection.South);
        public void PanEast() => Pan(CompassDirection.East);
        public void PanWest() => Pan(CompassDirection.West);

        public void Pan(CompassDirection direction)
        {
            Vector2 delta = direction switch
            {
                CompassDirection.North => new Vector2(0f, -panStepPixels),
                CompassDirection.South => new Vector2(0f, panStepPixels),
                CompassDirection.East => new Vector2(-panStepPixels, 0f),
                CompassDirection.West => new Vector2(panStepPixels, 0f),
                _ => Vector2.zero
            };

            Vector2 next = ClampOffset(_targetOffset + delta);
            if (next != _targetOffset)
            {
                _targetOffset = next;
                _activeDirection = direction;
            }
            RefreshDirectionButtonStates();
        }

        public void SelectRegion(string regionId)
        {
            MapRegionData found = regions.Find(r => r.regionId == regionId);
            if (found == null) return;
            if (infoPanel != null) infoPanel.DisplayRegion(found);
            OnRegionSelected?.Invoke(found);
        }

        public void SelectMarker(string markerId)
        {
            MapMarkerData found = markers.Find(m => m.markerId == markerId);
            if (found == null) return;
            if (infoPanel != null) infoPanel.DisplayMarker(found, regions.Find(r => r.regionId == found.regionId));
            OnMarkerSelected?.Invoke(found);
        }

        public void SetRegionExplorationState(string regionId, ExplorationState newState)
        {
            MapRegionData found = regions.Find(r => r.regionId == regionId);
            if (found == null) return;
            found.explorationState = newState;
            if (infoPanel != null) infoPanel.DisplayRegion(found);
        }

        private void HandleKeyboardPanInput()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) PanNorth();
                else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) PanSouth();
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) PanEast();
                else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) PanWest();
            }

            var gp = UnityEngine.InputSystem.Gamepad.current;
            if (gp != null)
            {
                if (gp.dpad.up.wasPressedThisFrame) PanNorth();
                else if (gp.dpad.down.wasPressedThisFrame) PanSouth();
                else if (gp.dpad.right.wasPressedThisFrame) PanEast();
                else if (gp.dpad.left.wasPressedThisFrame) PanWest();
                else
                {
                    Vector2 stick = gp.leftStick.ReadValue();
                    if (stick.y > 0.6f) PanNorth();
                    else if (stick.y < -0.6f) PanSouth();
                    if (stick.x > 0.6f) PanEast();
                    else if (stick.x < -0.6f) PanWest();
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) PanNorth();
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) PanSouth();
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) PanEast();
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) PanWest();
#endif
        }

        private Vector2 ClampOffset(Vector2 desired)
        {
            GetPanBounds(out Vector2 minOffset, out Vector2 maxOffset);
            return new Vector2(
                Mathf.Clamp(desired.x, minOffset.x, maxOffset.x),
                Mathf.Clamp(desired.y, minOffset.y, maxOffset.y)
            );
        }

        private void GetPanBounds(out Vector2 minOffset, out Vector2 maxOffset)
        {
            if (mapViewportRect == null || mapContentRect == null)
            {
                minOffset = Vector2.zero;
                maxOffset = Vector2.zero;
                return;
            }

            float halfExtraX = Mathf.Max(0f, (mapContentRect.rect.width - mapViewportRect.rect.width) * 0.5f);
            float halfExtraY = Mathf.Max(0f, (mapContentRect.rect.height - mapViewportRect.rect.height) * 0.5f);
            minOffset = new Vector2(-halfExtraX, -halfExtraY);
            maxOffset = new Vector2(halfExtraX, halfExtraY);
        }

        private void RefreshDirectionButtonStates()
        {
            GetPanBounds(out Vector2 minOffset, out Vector2 maxOffset);
            const float eps = 1f;

            bool canNorth = _targetOffset.y > minOffset.y + eps;
            bool canSouth = _targetOffset.y < maxOffset.y - eps;
            bool canEast = _targetOffset.x > minOffset.x + eps;
            bool canWest = _targetOffset.x < maxOffset.x - eps;

            ApplyDirectionVisual(northButton, canNorth, _activeDirection == CompassDirection.North);
            ApplyDirectionVisual(southButton, canSouth, _activeDirection == CompassDirection.South);
            ApplyDirectionVisual(eastButton, canEast, _activeDirection == CompassDirection.East);
            ApplyDirectionVisual(westButton, canWest, _activeDirection == CompassDirection.West);
        }

        private void ApplyDirectionVisual(Button btn, bool interactable, bool isActive)
        {
            if (btn == null) return;
            btn.interactable = interactable;
            Image target = btn.targetGraphic as Image;
            if (target == null) return;

            if (!interactable && dirDisabledSprite != null) target.sprite = dirDisabledSprite;
            else if (isActive && dirActiveSprite != null) target.sprite = dirActiveSprite;
            else if (dirNormalSprite != null) target.sprite = dirNormalSprite;
        }
    }
}
