using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// 05. Mapa do Mundo · Cartografia (Hyper Light Drifter outline-free).
    /// Filtros Todos/Descoberto/Em Progresso/Bloqueado, nós SEC-01..SEC-06 e ???,
    /// rotas sólidas e tracejadas, drag/pan, scroll zoom, Right-Stick pan,
    /// Focar Região [A], Alternar Estado [X], Rotas [Y].
    /// </summary>
    public class UIKitWorldMapController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        private static readonly string[] Filters = { "Todos", "Descoberto", "Em Progresso", "Bloqueado" };

        [Header("Dados")]
        public UIKitAssetCatalog catalog;

        [Header("Canvas Interativo")]
        public RectTransform mapViewport;
        public RectTransform mapCanvas;
        public GameObject routesContainer;
        public List<RectTransform> routeLines = new List<RectTransform>();
        public List<UIKitMapRouteData> routePairs = new List<UIKitMapRouteData>();
        public Sprite solidRouteSprite;
        public Sprite dashedRouteSprite;

        [Header("Nós das Regiões")]
        public List<Button> nodeButtons = new List<Button>();
        public List<Image> nodeDiamonds = new List<Image>();
        public List<TextMeshProUGUI> nodeLabels = new List<TextMeshProUGUI>();
        public List<string> nodeRegionIds = new List<string>();
        public RectTransform kimPulseRing;

        [Header("Filtros & Controlos")]
        public Button[] filterButtons = new Button[4];
        public Button routesToggleButton;
        public Button zoomInButton;
        public Button zoomOutButton;
        public Button centerKimButton;
        public TextMeshProUGUI zoomText;

        [Header("Inspetor Lateral")]
        public TextMeshProUGUI tabCodeText;
        public TextMeshProUGUI inspectorCodeText;
        public TextMeshProUGUI inspectorNameText;
        public Image inspectorStateDiamond;
        public TextMeshProUGUI inspectorStateText;
        public TextMeshProUGUI inspectorObjectiveText;
        public TextMeshProUGUI inspectorDescText;
        public Button focusRegionButton;
        public Button cycleStateButton;

        [Header("Limites & Animação")]
        public float minZoom = 0.75f;
        public float maxZoom = 2.2f;
        public Vector2 panLimit = new Vector2(220f, 150f);
        public float smoothSpeed = 10f;

        private List<UIKitMapRegionData> _regions = new List<UIKitMapRegionData>();
        private Image _kimPulseImage;
        private string _selectedId = "central";
        private string _activeFilter = "Todos";
        private bool _showRoutes = true;
        private bool _hasInteracted;
        private bool _isDragging;
        private Vector2 _dragStartLocal;
        private Vector2 _dragStartPan;

        private float _targetZoom = 1f;
        private float _currentZoom = 1f;
        private Vector2 _targetPan = Vector2.zero;
        private Vector2 _currentPan = Vector2.zero;
        private float _pulseTime;

        private void Start()
        {
            if (catalog == null && UIKitSession.Instance != null)
                catalog = UIKitSession.Instance.catalog;

            if (catalog != null)
            {
                var db = catalog.LoadMap();
                _regions = db.regions ?? new List<UIKitMapRegionData>();
            }

            if (_regions.Count > 0)
                _selectedId = _regions[0].id;

            if (kimPulseRing != null)
                _kimPulseImage = kimPulseRing.GetComponent<Image>();

            WireEvents();
            RefreshAll();
        }

        private void WireEvents()
        {
            for (int i = 0; i < nodeButtons.Count && i < nodeRegionIds.Count; i++)
            {
                string id = nodeRegionIds[i];
                if (nodeButtons[i] != null)
                    nodeButtons[i].onClick.AddListener(() => SelectAndFocus(id));
            }

            for (int i = 0; i < filterButtons.Length && i < Filters.Length; i++)
            {
                string filter = Filters[i];
                if (filterButtons[i] != null)
                {
                    filterButtons[i].onClick.AddListener(() =>
                    {
                        _activeFilter = filter;
                        RefreshAll();
                    });
                }
            }

            if (routesToggleButton != null)
                routesToggleButton.onClick.AddListener(() => ToggleRoutes(false));
            if (zoomInButton != null)
                zoomInButton.onClick.AddListener(() => { _targetZoom = Mathf.Clamp(_targetZoom + 0.2f, minZoom, maxZoom); RefreshZoomText(); });
            if (zoomOutButton != null)
                zoomOutButton.onClick.AddListener(() => { _targetZoom = Mathf.Clamp(_targetZoom - 0.2f, minZoom, maxZoom); RefreshZoomText(); });
            if (centerKimButton != null)
                centerKimButton.onClick.AddListener(CenterOnKim);
            if (focusRegionButton != null)
                focusRegionButton.onClick.AddListener(() => SelectAndFocus(_selectedId));
            if (cycleStateButton != null)
                cycleStateButton.onClick.AddListener(() => CycleState(_selectedId));
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.xKey.wasPressedThisFrame) { UIKitAudioManager.PlaySafe(UIKitSoundId.Enter); CycleState(_selectedId); }
                if (Keyboard.current.yKey.wasPressedThisFrame) ToggleRoutes(true);
            }
            if (Gamepad.current != null)
            {
                if (Gamepad.current.buttonWest.wasPressedThisFrame) { UIKitAudioManager.PlaySafe(UIKitSoundId.Enter); CycleState(_selectedId); }
                if (Gamepad.current.buttonNorth.wasPressedThisFrame) ToggleRoutes(true);
                if (Gamepad.current.buttonSouth.wasPressedThisFrame) { UIKitAudioManager.PlaySafe(UIKitSoundId.MapRegionSelect); SelectAndFocus(_selectedId); }
                if (!UIKitGamepadRouter.IsRouting && Gamepad.current.leftShoulder.wasPressedThisFrame) StepFilter(-1);
                if (!UIKitGamepadRouter.IsRouting && Gamepad.current.rightShoulder.wasPressedThisFrame) StepFilter(1);

                Vector2 rs = Gamepad.current.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.04f)
                {
                    _targetPan.x = Mathf.Clamp(_targetPan.x - rs.x * 260f * dt, -panLimit.x, panLimit.x);
                    _targetPan.y = Mathf.Clamp(_targetPan.y - rs.y * 260f * dt, -panLimit.y, panLimit.y);
                }
            }

            if (_isDragging)
            {
                _currentPan = _targetPan;
            }
            else
            {
                float t = 1f - Mathf.Exp(-smoothSpeed * dt);
                _currentPan = Vector2.Lerp(_currentPan, _targetPan, t);
            }
            _currentZoom = Mathf.Lerp(_currentZoom, _targetZoom, 1f - Mathf.Exp(-smoothSpeed * dt));

            if (mapCanvas != null)
            {
                if ((mapCanvas.anchoredPosition - _currentPan).sqrMagnitude > 0.001f)
                    mapCanvas.anchoredPosition = _currentPan;
                if (Mathf.Abs(mapCanvas.localScale.x - _currentZoom) > 0.0005f)
                    mapCanvas.localScale = new Vector3(_currentZoom, _currentZoom, 1f);
            }

            if (kimPulseRing != null)
            {
                _pulseTime += dt * 1.4f;
                float cycle = _pulseTime % 1f;
                float s = Mathf.Lerp(0.75f, 1.85f, cycle);
                kimPulseRing.localScale = new Vector3(s, s, 1f);
                if (_kimPulseImage != null)
                {
                    Color c = UIKitPalette.Champagne;
                    c.a = (1f - cycle) * 0.65f;
                    _kimPulseImage.color = c;
                }
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (mapViewport == null) return;
            _isDragging = true;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(mapViewport, eventData.position, eventData.pressEventCamera, out _dragStartLocal);
            _dragStartPan = _targetPan;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || mapViewport == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(mapViewport, eventData.position, eventData.pressEventCamera, out Vector2 currentLocal);
            Vector2 delta = currentLocal - _dragStartLocal;
            _targetPan.x = Mathf.Clamp(_dragStartPan.x + delta.x, -panLimit.x, panLimit.x);
            _targetPan.y = Mathf.Clamp(_dragStartPan.y + delta.y, -panLimit.y, panLimit.y);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
        }

        public void OnScroll(PointerEventData eventData)
        {
            float delta = eventData.scrollDelta.y > 0f ? 0.12f : -0.12f;
            _targetZoom = Mathf.Clamp(_targetZoom + delta, minZoom, maxZoom);
            RefreshZoomText();
        }

        public void SelectAndFocus(string regionId)
        {
            var reg = FindRegion(regionId);
            if (reg == null) return;
            _hasInteracted = true;
            _selectedId = reg.id;
            _targetZoom = Mathf.Max(1.12f, _targetZoom);
            _targetPan.x = Mathf.Clamp((50f - reg.x) * 4.5f, -panLimit.x, panLimit.x);
            _targetPan.y = Mathf.Clamp((reg.y - 50f) * 3.0f, -panLimit.y, panLimit.y);
            RefreshAll();
        }

        public void CenterOnKim()
        {
            var kim = _regions.Find(r => r.isKimHere) ?? (_regions.Count > 0 ? _regions[0] : null);
            if (kim != null)
            {
                _selectedId = kim.id;
                _hasInteracted = true;
            }
            _targetPan = Vector2.zero;
            _targetZoom = 1f;
            RefreshAll();
        }

        public void CycleState(string regionId)
        {
            var reg = FindRegion(regionId);
            if (reg == null) return;
            if (reg.state == "Bloqueado") reg.state = "Descoberto";
            else if (reg.state == "Descoberto") reg.state = "Em Progresso";
            else reg.state = "Bloqueado";
            RefreshAll();
        }

        public void ToggleRoutes()
        {
            ToggleRoutes(true);
        }

        private void ToggleRoutes(bool playSound)
        {
            if (playSound) UIKitAudioManager.PlaySafe(UIKitSoundId.TabSwitch);
            _showRoutes = !_showRoutes;
            if (routesContainer != null) routesContainer.SetActive(_showRoutes);
            RefreshFilterVisuals();
        }

        private void StepFilter(int step)
        {
            UIKitAudioManager.PlaySafe(UIKitSoundId.TabSwitch);
            int idx = System.Array.IndexOf(Filters, _activeFilter);
            if (idx < 0) idx = 0;
            _activeFilter = Filters[(idx + step + Filters.Length) % Filters.Length];
            RefreshAll();
        }

        private UIKitMapRegionData FindRegion(string id)
        {
            for (int i = 0; i < _regions.Count; i++)
                if (_regions[i].id == id) return _regions[i];
            return null;
        }

        private void RefreshAll()
        {
            RefreshZoomText();
            RefreshFilterVisuals();

            for (int i = 0; i < nodeRegionIds.Count; i++)
            {
                var reg = FindRegion(nodeRegionIds[i]);
                if (reg == null) continue;
                bool isSel = _hasInteracted && reg.id == _selectedId;
                bool dimmed = _activeFilter != "Todos" && reg.state != _activeFilter;
                Color stateCol = UIKitPalette.ForMapState(reg.state);
                if (dimmed) stateCol.a = 0.25f;

                if (i < nodeDiamonds.Count && nodeDiamonds[i] != null)
                {
                    nodeDiamonds[i].color = isSel ? UIKitPalette.ChampagneBright : stateCol;
                    float sc = isSel ? 1.35f : 1f;
                    nodeDiamonds[i].rectTransform.localScale = new Vector3(sc, sc, 1f);
                }
                if (i < nodeLabels.Count && nodeLabels[i] != null)
                {
                    nodeLabels[i].text = reg.state == "Bloqueado" ? "???" : reg.code;
                    Color lc = isSel ? UIKitPalette.Ivory : stateCol;
                    if (dimmed) lc.a = 0.25f;
                    nodeLabels[i].color = lc;
                }
            }

            // Rotas: sólida para caminhos acessíveis, tracejada rubi quando bloqueada
            for (int i = 0; i < routeLines.Count && i < routePairs.Count; i++)
            {
                var rt = routeLines[i];
                if (rt == null) continue;
                var a = FindRegion(routePairs[i].from);
                var b = FindRegion(routePairs[i].to);
                var img = rt.GetComponent<Image>();
                if (img == null || a == null || b == null) continue;

                bool blocked = a.state == "Bloqueado" || b.state == "Bloqueado";
                if (blocked && dashedRouteSprite != null)
                {
                    img.sprite = dashedRouteSprite;
                    img.type = Image.Type.Tiled;
                    img.pixelsPerUnitMultiplier = 1f;
                }
                else
                {
                    img.sprite = solidRouteSprite;
                    img.type = Image.Type.Simple;
                }

                Vector2 sd = rt.sizeDelta;
                sd.y = blocked ? 3f : 2f;
                rt.sizeDelta = sd;

                img.color = blocked
                    ? new Color(0.788f, 0.306f, 0.306f, 0.56f)
                    : new Color(0.875f, 0.812f, 0.651f, 0.38f);
            }

            var sel = FindRegion(_selectedId) ?? (_regions.Count > 0 ? _regions[0] : null);
            if (sel != null)
            {
                if (tabCodeText != null) tabCodeText.text = sel.code;
                if (inspectorCodeText != null)
                    inspectorCodeText.text = sel.isKimHere ? $"{sel.code} · POSIÇÃO ATUAL: KIM" : sel.code;
                if (inspectorNameText != null) inspectorNameText.text = sel.name;
                Color sc = UIKitPalette.ForMapState(sel.state);
                if (inspectorStateDiamond != null) inspectorStateDiamond.color = sc;
                if (inspectorStateText != null)
                {
                    inspectorStateText.text = sel.state.ToUpperInvariant();
                    inspectorStateText.color = sc;
                }
                if (inspectorObjectiveText != null) inspectorObjectiveText.text = sel.objective;
                if (inspectorDescText != null) inspectorDescText.text = sel.desc;
            }
        }

        private void RefreshFilterVisuals()
        {
            for (int i = 0; i < filterButtons.Length && i < Filters.Length; i++)
            {
                if (filterButtons[i] == null) continue;
                var fx = filterButtons[i].GetComponent<UIKitButtonFX>();
                if (fx != null) fx.SetSelected(Filters[i] == _activeFilter);
            }
            if (routesToggleButton != null)
            {
                var fx = routesToggleButton.GetComponent<UIKitButtonFX>();
                if (fx != null) fx.SetSelected(_showRoutes);
            }
        }

        private void RefreshZoomText()
        {
            if (zoomText != null)
                zoomText.text = $"Zoom {Mathf.RoundToInt(_targetZoom * 100f)}%";
        }
    }
}
