using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    public enum MolimoButtonVisualState
    {
        Normal = 0,
        Hover = 1,
        Selected = 2,
        Pressed = 3,
        Disabled = 4
    }

    /// <summary>
    /// Aplica os 5 estados visuais completos (Normal, Hover, Selected, Pressed, Disabled)
    /// no estilo Minimalista Royal de MOLIMO para Gamepad, Keyboard e Mouse sem conflitos.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PixelButtonVisuals : MonoBehaviour,
        ISubmitHandler,
        ISelectHandler,
        IDeselectHandler,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler
    {
        [Header("Referências Visuais")]
        [SerializeField] private RectTransform contentTarget;
        [SerializeField] private float pressedOffsetY = -2f;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Image silhouetteIcon;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image accentBorderImage;

        [Header("Cores de Texto")]
        [SerializeField] private Color normalTextColor = new Color(0.957f, 0.937f, 0.894f, 1f);    // RoyalIvory #F4EFE4
        [SerializeField] private Color hoverTextColor = new Color(0.910f, 0.804f, 0.541f, 1f);     // ChampagneGold #E8CD8A
        [SerializeField] private Color focusedTextColor = new Color(0.910f, 0.804f, 0.541f, 1f);   // ChampagneGold #E8CD8A
        [SerializeField] private Color pressedTextColor = new Color(1.000f, 0.965f, 0.867f, 1f);   // Highlighted Ivory
        [SerializeField] private Color disabledTextColor = new Color(0.431f, 0.388f, 0.329f, 1f);  // Muted Bronze #6E6354

        [Header("Cores de Fundo / Realce (Opcional por Imagem)")]
        [SerializeField] private bool tintBackgroundImage = false;
        [SerializeField] private Color normalBackgroundColor = Color.white;
        [SerializeField] private Color hoverBackgroundColor = new Color(1.08f, 1.04f, 0.96f, 1f);
        [SerializeField] private Color selectedBackgroundColor = new Color(1.12f, 1.06f, 0.96f, 1f);
        [SerializeField] private Color pressedBackgroundColor = new Color(0.86f, 0.78f, 0.64f, 1f);
        [SerializeField] private Color disabledBackgroundColor = new Color(0.50f, 0.48f, 0.45f, 0.55f);

        [SerializeField] private float submitPulseDuration = 0.08f;

        private Button _button;
        private Vector2 _initialPos;
        private bool _initialized;
        private bool _focused;
        private bool _hovered;
        private bool _pressed;
        private bool _lastInteractable = true;
        private Coroutine _pulseCoroutine;

        public MolimoButtonVisualState CurrentVisualState { get; private set; } = MolimoButtonVisualState.Normal;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (backgroundImage == null && _button != null)
            {
                backgroundImage = _button.targetGraphic as Image;
            }
            if (labelText == null)
            {
                labelText = GetComponentInChildren<TMP_Text>(true);
            }
            if (contentTarget != null)
            {
                _initialPos = contentTarget.anchoredPosition;
                _initialized = true;
            }
            _lastInteractable = _button == null || _button.interactable;
            SyncInteractableVisuals();
        }

        private void OnEnable()
        {
            _focused = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            _hovered = false;
            _pressed = false;
            _lastInteractable = _button == null || _button.interactable;
            ResetOffset();
            SyncInteractableVisuals();
        }

        private void OnDisable()
        {
            _focused = false;
            _hovered = false;
            _pressed = false;
            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }
            ResetOffset();
        }

        private void LateUpdate()
        {
            if (_button == null) return;
            if (_button.interactable != _lastInteractable)
            {
                _lastInteractable = _button.interactable;
                if (!_lastInteractable)
                {
                    _pressed = false;
                    _hovered = false;
                    _focused = false;
                    ResetOffset();
                }
                SyncInteractableVisuals();
            }
        }

        public void SetSilhouetteIcon(Image icon)
        {
            silhouetteIcon = icon;
            SyncInteractableVisuals();
        }

        public void ConfigureBackgroundTint(
            bool enabled,
            Color normalBg,
            Color hoverBg,
            Color selectedBg,
            Color pressedBg,
            Color disabledBg,
            Image customBackground = null,
            Image borderImage = null)
        {
            tintBackgroundImage = enabled;
            normalBackgroundColor = normalBg;
            hoverBackgroundColor = hoverBg;
            selectedBackgroundColor = selectedBg;
            pressedBackgroundColor = pressedBg;
            disabledBackgroundColor = disabledBg;
            if (customBackground != null) backgroundImage = customBackground;
            if (borderImage != null) accentBorderImage = borderImage;
            SyncInteractableVisuals();
        }

        public void ConfigureTextColors(Color normal, Color hover, Color selected, Color pressed, Color disabled)
        {
            normalTextColor = normal;
            hoverTextColor = hover;
            focusedTextColor = selected;
            pressedTextColor = pressed;
            disabledTextColor = disabled;
            SyncInteractableVisuals();
        }

        public void SyncInteractableVisuals()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_button == null) return;

            bool active = _button.interactable;
            MolimoButtonVisualState nextState;
            if (!active)
                nextState = MolimoButtonVisualState.Disabled;
            else if (_pressed)
                nextState = MolimoButtonVisualState.Pressed;
            else if (_focused)
                nextState = MolimoButtonVisualState.Selected;
            else if (_hovered)
                nextState = MolimoButtonVisualState.Hover;
            else
                nextState = MolimoButtonVisualState.Normal;

            CurrentVisualState = nextState;

            Color targetText = nextState switch
            {
                MolimoButtonVisualState.Disabled => disabledTextColor,
                MolimoButtonVisualState.Pressed => pressedTextColor,
                MolimoButtonVisualState.Selected => focusedTextColor,
                MolimoButtonVisualState.Hover => hoverTextColor,
                _ => normalTextColor
            };

            if (labelText != null) labelText.color = targetText;

            if (silhouetteIcon != null)
            {
                silhouetteIcon.color = nextState switch
                {
                    MolimoButtonVisualState.Disabled => new Color(disabledTextColor.r, disabledTextColor.g, disabledTextColor.b, 0.50f),
                    MolimoButtonVisualState.Pressed => pressedTextColor,
                    MolimoButtonVisualState.Selected => focusedTextColor,
                    MolimoButtonVisualState.Hover => hoverTextColor,
                    _ => new Color(0.788f, 0.620f, 0.298f, 0.90f)
                };
            }

            if (backgroundImage != null && tintBackgroundImage)
            {
                backgroundImage.color = nextState switch
                {
                    MolimoButtonVisualState.Disabled => disabledBackgroundColor,
                    MolimoButtonVisualState.Pressed => pressedBackgroundColor,
                    MolimoButtonVisualState.Selected => selectedBackgroundColor,
                    MolimoButtonVisualState.Hover => hoverBackgroundColor,
                    _ => normalBackgroundColor
                };
            }

            if (accentBorderImage != null)
            {
                accentBorderImage.color = nextState switch
                {
                    MolimoButtonVisualState.Disabled => new Color(0.32f, 0.27f, 0.21f, 0.45f),
                    MolimoButtonVisualState.Pressed => new Color(0.957f, 0.937f, 0.894f, 1f),
                    MolimoButtonVisualState.Selected => new Color(0.910f, 0.804f, 0.541f, 1f),
                    MolimoButtonVisualState.Hover => new Color(0.910f, 0.804f, 0.541f, 0.92f),
                    _ => new Color(0.478f, 0.369f, 0.231f, 0.72f)
                };
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            _focused = true;
            SyncInteractableVisuals();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _focused = false;
            _pressed = false;
            ResetOffset();
            SyncInteractableVisuals();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            if (_button != null && _button.interactable)
            {
                MolimoUIInputController.Instance?.NotifyPointerHover(gameObject);
            }
            SyncInteractableVisuals();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            ResetOffset();
            SyncInteractableVisuals();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (_button == null || !_button.interactable) return;

            _pressed = true;
            ApplyPressedOffset();
            SyncInteractableVisuals();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            ResetOffset();
            SyncInteractableVisuals();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            TriggerPulse();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                TriggerPulse();
            }
        }

        private void ApplyPressedOffset()
        {
            if (contentTarget == null) return;
            if (!_initialized)
            {
                _initialPos = contentTarget.anchoredPosition;
                _initialized = true;
            }
            contentTarget.anchoredPosition = _initialPos + new Vector2(0f, pressedOffsetY);
        }

        private void TriggerPulse()
        {
            if (_button == null || !_button.interactable || contentTarget == null) return;
            if (!_initialized)
            {
                _initialPos = contentTarget.anchoredPosition;
                _initialized = true;
            }

            if (gameObject.activeInHierarchy)
            {
                if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = StartCoroutine(PulseSubmitOffset());
            }
        }

        private IEnumerator PulseSubmitOffset()
        {
            _pressed = true;
            ApplyPressedOffset();
            SyncInteractableVisuals();
            yield return new WaitForSecondsRealtime(submitPulseDuration);
            _pressed = false;
            ResetOffset();
            SyncInteractableVisuals();
            _pulseCoroutine = null;
        }

        private void ResetOffset()
        {
            if (_initialized && contentTarget != null)
            {
                contentTarget.anchoredPosition = _initialPos;
            }
        }
    }
}
