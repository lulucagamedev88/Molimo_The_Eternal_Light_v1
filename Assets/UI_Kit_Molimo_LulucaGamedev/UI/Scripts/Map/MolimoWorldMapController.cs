using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Controlador modular do Mapa do Mundo (World Map) para Unity 6.5 (uGUI).
    /// Inclui setas minimalistas (< > ↑ ↓) nas extremidades, drag direto do rato sem interferir nos marcadores,
    /// zoom suave por ScrollWheel / teclado / gatilhos, e navegação Gamepad/Keyboard separada por contexto.
    /// </summary>
    public class MolimoWorldMapController : MonoBehaviour
    {
        [Header("Área Cartográfica Substituível")]
        [SerializeField] private RectTransform mapViewportRect;
        [SerializeField] private RectTransform mapContentRect;
        [SerializeField] private Image cartographyArtworkImage;

        [Header("Controlos Direcionais Minimalistas (< > ↑ ↓)")]
        [SerializeField] private Button northButton;
        [SerializeField] private Button southButton;
        [SerializeField] private Button eastButton;
        [SerializeField] private Button westButton;
        [SerializeField] private Button centerKimButton;
        [SerializeField] private float panStepPixels = 160f;
        [SerializeField] private float gamepadAnalogPanSpeed = 480f;
        [SerializeField] private float panSmoothSpeed = 12f;
        [SerializeField] private bool enableGamepadPan = true;

        [Header("Zoom Suave & Drag")]
        [SerializeField] [Range(0.5f, 1.0f)] private float minZoom = 0.75f;
        [SerializeField] [Range(1.2f, 3.0f)] private float maxZoom = 2.25f;
        [SerializeField] private float defaultZoom = 1.0f;
        [SerializeField] private float zoomStep = 0.15f;
        [SerializeField] private float zoomSmoothSpeed = 12f;
        [SerializeField] private TMP_Text zoomReadoutText;

        [Header("Sprites & Cores dos Botões Direcionais")]
        [SerializeField] private Sprite dirNormalSprite;
        [SerializeField] private Sprite dirActiveSprite;
        [SerializeField] private Sprite dirDisabledSprite;
        [SerializeField] private Color dirNormalColor = new Color(0.84f, 0.77f, 0.62f, 0.78f);
        [SerializeField] private Color dirActiveColor = new Color(0.910f, 0.804f, 0.541f, 1f);
        [SerializeField] private Color dirDisabledColor = new Color(0.36f, 0.31f, 0.25f, 0.45f);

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
        private float _targetZoom = 1f;
        private float _currentZoom = 1f;
        private CompassDirection? _activeDirection;
        private float _activeDirResetTime = -1f;
        private int _selectedMarkerIndex = -1;
        private Canvas _parentCanvas;
        private bool _viewportHooked;
        private bool _isDraggingViewport;

        public float CurrentZoom => _currentZoom;
        public float MinZoom => minZoom;
        public float MaxZoom => maxZoom;
        public Vector2 CurrentOffset => _currentOffset;

        public event Action<MapRegionData> OnRegionSelected;
        public event Action<MapMarkerData> OnMarkerSelected;
        public event Action<float> OnZoomChanged;

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>();
            _targetZoom = Mathf.Clamp(defaultZoom, minZoom, maxZoom);
            _currentZoom = _targetZoom;
            if (mapContentRect != null)
            {
                mapContentRect.localScale = Vector3.one * _currentZoom;
            }

            BindDirectionButtons();
            AttachViewportPointerHandler();
            CenterOnKim();
            RefreshZoomReadout();
        }

        private void OnEnable()
        {
            AttachViewportPointerHandler();
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUIDetailsOrFilterPressed -= CenterOnKim;
                MolimoInputManager.Instance.OnUIDetailsOrFilterPressed += CenterOnKim;
                MolimoInputManager.Instance.OnUIPrevTabPressed -= SelectPreviousMarker;
                MolimoInputManager.Instance.OnUIPrevTabPressed += SelectPreviousMarker;
                MolimoInputManager.Instance.OnUINextTabPressed -= SelectNextMarker;
                MolimoInputManager.Instance.OnUINextTabPressed += SelectNextMarker;
            }
            RefreshDirectionButtonStates();
            RefreshZoomReadout();
        }

        private void OnDisable()
        {
            _isDraggingViewport = false;
            _activeDirection = null;
            if (MolimoInputManager.Instance != null)
            {
                MolimoInputManager.Instance.OnUIDetailsOrFilterPressed -= CenterOnKim;
                MolimoInputManager.Instance.OnUIPrevTabPressed -= SelectPreviousMarker;
                MolimoInputManager.Instance.OnUINextTabPressed -= SelectNextMarker;
            }
        }

        private void Update()
        {
            if (enableGamepadPan)
            {
                HandleGamepadAndKeyboardPanInput();
            }

            HandleZoomShortcuts();

            if (_activeDirection.HasValue && !_isDraggingViewport && _activeDirResetTime > 0f && Time.unscaledTime >= _activeDirResetTime)
            {
                _activeDirection = null;
                _activeDirResetTime = -1f;
                RefreshDirectionButtonStates();
            }

            if (mapContentRect != null)
            {
                if (!Mathf.Approximately(_currentZoom, _targetZoom))
                {
                    _currentZoom = Mathf.Lerp(_currentZoom, _targetZoom, Time.unscaledDeltaTime * zoomSmoothSpeed);
                    if (Mathf.Abs(_currentZoom - _targetZoom) < 0.001f) _currentZoom = _targetZoom;
                    mapContentRect.localScale = new Vector3(_currentZoom, _currentZoom, 1f);
                    RefreshZoomReadout();
                }

                _targetOffset = ClampOffset(_targetOffset);
                _currentOffset = _isDraggingViewport
                    ? _targetOffset
                    : Vector2.Lerp(_currentOffset, _targetOffset, Time.unscaledDeltaTime * panSmoothSpeed);
                mapContentRect.anchoredPosition = _currentOffset;
            }
        }

        private void BindDirectionButtons()
        {
            if (northButton != null) northButton.onClick.AddListener(PanNorth);
            if (southButton != null) southButton.onClick.AddListener(PanSouth);
            if (eastButton != null) eastButton.onClick.AddListener(PanEast);
            if (westButton != null) westButton.onClick.AddListener(PanWest);
            if (centerKimButton != null) centerKimButton.onClick.AddListener(CenterOnKim);
        }

        private void AttachViewportPointerHandler()
        {
            if (_viewportHooked || mapViewportRect == null) return;

            Image viewportImg = mapViewportRect.GetComponent<Image>();
            if (viewportImg == null)
            {
                viewportImg = mapViewportRect.gameObject.AddComponent<Image>();
                viewportImg.color = new Color(0f, 0f, 0f, 0f);
            }
            viewportImg.raycastTarget = true;

            ViewportPointerRelay relay = mapViewportRect.GetComponent<ViewportPointerRelay>();
            if (relay == null)
            {
                relay = mapViewportRect.gameObject.AddComponent<ViewportPointerRelay>();
            }
            relay.Owner = this;
            _viewportHooked = true;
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
                -(kimNormalizedPosition.x - 0.5f) * size.x * _targetZoom,
                -(kimNormalizedPosition.y - 0.5f) * size.y * _targetZoom
            ));
            _currentOffset = _targetOffset;
            _activeDirection = null;
            mapContentRect.anchoredPosition = _currentOffset;
            RefreshDirectionButtonStates();
        }

        public void SetZoom(float desiredZoom, bool immediate = false)
        {
            float clamped = Mathf.Clamp(desiredZoom, minZoom, maxZoom);
            if (Mathf.Approximately(clamped, _targetZoom) && !immediate) return;

            _targetZoom = clamped;
            if (immediate && mapContentRect != null)
            {
                _currentZoom = _targetZoom;
                mapContentRect.localScale = new Vector3(_currentZoom, _currentZoom, 1f);
            }
            _targetOffset = ClampOffset(_targetOffset);
            RefreshDirectionButtonStates();
            RefreshZoomReadout();
            OnZoomChanged?.Invoke(_targetZoom);
        }

        public void ZoomBy(float delta) => SetZoom(_targetZoom + delta, immediate: false);
        public void ZoomIn() => ZoomBy(zoomStep);
        public void ZoomOut() => ZoomBy(-zoomStep);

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
                _activeDirResetTime = Time.unscaledTime + 0.22f;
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
            int idx = markers.FindIndex(m => m.markerId == markerId);
            if (idx < 0) return;
            _selectedMarkerIndex = idx;
            MapMarkerData found = markers[idx];
            if (infoPanel != null) infoPanel.DisplayMarker(found, regions.Find(r => r.regionId == found.regionId));
            OnMarkerSelected?.Invoke(found);
        }

        public void SelectNextMarker() => CycleMarker(1);
        public void SelectPreviousMarker() => CycleMarker(-1);

        public void CycleMarker(int direction)
        {
            if (markers == null || markers.Count == 0) return;
            _selectedMarkerIndex = ((_selectedMarkerIndex + direction) % markers.Count + markers.Count) % markers.Count;
            MapMarkerData marker = markers[_selectedMarkerIndex];
            if (marker != null)
            {
                SelectMarker(marker.markerId);
                UIAudioManager.Instance?.PlaySelect();
            }
        }

        public void SetRegionExplorationState(string regionId, ExplorationState newState)
        {
            MapRegionData found = regions.Find(r => r.regionId == regionId);
            if (found == null) return;
            found.explorationState = newState;
            if (infoPanel != null) infoPanel.DisplayRegion(found);
        }

        private void HandleGamepadAndKeyboardPanInput()
        {
            MolimoInputManager input = MolimoInputManager.Instance;
            if (input == null || input.CurrentState != MolimoInputState.Map) return;

            Vector2 panInput = input.UIMapPanZoomInput;
            Vector2 nav = panInput.sqrMagnitude >= 0.04f ? panInput : input.UINavigateInput;
            if (nav.sqrMagnitude < 0.04f)
            {
                if (_activeDirection.HasValue && !_isDraggingViewport && _activeDirResetTime < 0f)
                {
                    _activeDirection = null;
                    RefreshDirectionButtonStates();
                }
                return;
            }

            Vector2 delta = new Vector2(-nav.x, -nav.y) * (gamepadAnalogPanSpeed * Time.unscaledDeltaTime);
            _targetOffset = ClampOffset(_targetOffset + delta);

            if (Mathf.Abs(nav.y) >= Mathf.Abs(nav.x))
            {
                _activeDirection = nav.y > 0f ? CompassDirection.North : CompassDirection.South;
            }
            else
            {
                _activeDirection = nav.x > 0f ? CompassDirection.East : CompassDirection.West;
            }
            _activeDirResetTime = -1f; // Fica ativo enquanto o comando contínuo estiver premido

            RefreshDirectionButtonStates();
        }

        private void HandleZoomShortcuts()
        {
            MolimoInputManager input = MolimoInputManager.Instance;
            if (input == null || input.CurrentState != MolimoInputState.Map) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame)
                {
                    ZoomIn();
                }
                else if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame)
                {
                    ZoomOut();
                }
            }

            Gamepad pad = input.GamepadHandler != null ? input.GamepadHandler.ActiveGamepad : Gamepad.current;
            if (pad != null && input.ActiveInputMode == MolimoActiveInputMode.Gamepad)
            {
                float zoomAxis = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                if (Mathf.Abs(zoomAxis) > 0.2f)
                {
                    ZoomBy(zoomAxis * zoomStep * 4f * Time.unscaledDeltaTime);
                }
            }
        }

        internal bool CanBeginViewportDrag(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return false;
            GameObject hit = eventData.pointerPressRaycast.gameObject != null
                ? eventData.pointerPressRaycast.gameObject
                : eventData.pointerCurrentRaycast.gameObject;

            if (hit == null) return true;

            // Nunca captura drag se o toque começou em botões direcionais, marcadores ou selectables
            Transform t = hit.transform;
            Transform stopAt = mapViewportRect != null ? mapViewportRect.transform : null;
            while (t != null)
            {
                if (t.GetComponent<Selectable>() != null)
                {
                    return false;
                }
                if (stopAt != null && t == stopAt)
                {
                    break;
                }
                t = t.parent;
            }

            return true;
        }

        internal void OnViewportBeginDrag(PointerEventData eventData)
        {
            if (!CanBeginViewportDrag(eventData))
            {
                _isDraggingViewport = false;
                return;
            }
            _isDraggingViewport = true;
            _activeDirResetTime = -1f;
        }

        internal void OnViewportDrag(PointerEventData eventData)
        {
            if (!_isDraggingViewport || eventData == null) return;
            float scale = _parentCanvas != null && _parentCanvas.scaleFactor > 0.01f ? _parentCanvas.scaleFactor : 1f;
            Vector2 delta = eventData.delta / scale;
            _targetOffset = ClampOffset(_targetOffset + delta);

            if (delta.sqrMagnitude > 1f)
            {
                if (Mathf.Abs(delta.y) >= Mathf.Abs(delta.x))
                {
                    _activeDirection = delta.y < 0f ? CompassDirection.North : CompassDirection.South;
                }
                else
                {
                    _activeDirection = delta.x < 0f ? CompassDirection.East : CompassDirection.West;
                }
            }

            RefreshDirectionButtonStates();
        }

        internal void OnViewportEndDrag()
        {
            if (!_isDraggingViewport) return;
            _isDraggingViewport = false;
            _activeDirection = null;
            _activeDirResetTime = -1f;
            RefreshDirectionButtonStates();
        }

        internal void OnViewportScroll(PointerEventData eventData)
        {
            if (eventData == null) return;
            if (Mathf.Abs(eventData.scrollDelta.y) > 0.01f)
            {
                ZoomBy(Mathf.Sign(eventData.scrollDelta.y) * zoomStep);
            }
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

            float scaledWidth = mapContentRect.rect.width * _targetZoom;
            float scaledHeight = mapContentRect.rect.height * _targetZoom;
            float halfExtraX = Mathf.Max(0f, (scaledWidth - mapViewportRect.rect.width) * 0.5f);
            float halfExtraY = Mathf.Max(0f, (scaledHeight - mapViewportRect.rect.height) * 0.5f);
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

        private void RefreshZoomReadout()
        {
            if (zoomReadoutText != null)
            {
                zoomReadoutText.text = $"{Mathf.RoundToInt(_currentZoom * 100f)}%";
            }
        }

        private void ApplyDirectionVisual(Button btn, bool interactable, bool isActive)
        {
            if (btn == null) return;
            btn.interactable = interactable;

            Image target = btn.targetGraphic as Image;
            if (target != null)
            {
                if (!interactable && dirDisabledSprite != null) target.sprite = dirDisabledSprite;
                else if (isActive && dirActiveSprite != null) target.sprite = dirActiveSprite;
                else if (dirNormalSprite != null) target.sprite = dirNormalSprite;
            }

            TMP_Text symbol = btn.GetComponentInChildren<TMP_Text>(true);
            if (symbol != null)
            {
                symbol.color = !interactable ? dirDisabledColor : (isActive ? dirActiveColor : dirNormalColor);
            }

            PixelButtonVisuals visuals = btn.GetComponent<PixelButtonVisuals>();
            visuals?.SyncInteractableVisuals();
        }

        private sealed class ViewportPointerRelay : MonoBehaviour,
            IBeginDragHandler,
            IDragHandler,
            IEndDragHandler,
            IScrollHandler
        {
            public MolimoWorldMapController Owner;

            public void OnBeginDrag(PointerEventData eventData) => Owner?.OnViewportBeginDrag(eventData);
            public void OnDrag(PointerEventData eventData) => Owner?.OnViewportDrag(eventData);
            public void OnEndDrag(PointerEventData eventData) => Owner?.OnViewportEndDrag();
            public void OnScroll(PointerEventData eventData) => Owner?.OnViewportScroll(eventData);
        }
    }
}
