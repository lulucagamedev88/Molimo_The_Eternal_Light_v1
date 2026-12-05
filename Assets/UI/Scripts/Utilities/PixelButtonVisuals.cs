using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Aplica visual minimalista futurista MOLIMO (silhueta acima do texto + resposta subtil)
    /// para Gamepad, Keyboard e Mouse sem bordas pesadas ou exageros visuais.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PixelButtonVisuals : MonoBehaviour, ISubmitHandler, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private RectTransform contentTarget;
        [SerializeField] private float pressedOffsetY = -2f;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Image silhouetteIcon;
        [SerializeField] private Color normalTextColor = new Color(0.957f, 0.937f, 0.894f, 1f);    // RoyalIvory
        [SerializeField] private Color focusedTextColor = new Color(0.910f, 0.804f, 0.541f, 1f);   // ChampagneGold
        [SerializeField] private Color disabledTextColor = new Color(0.478f, 0.431f, 0.357f, 1f);
        [SerializeField] private float submitPulseDuration = 0.08f;

        private Button _button;
        private Vector2 _initialPos;
        private bool _initialized;
        private bool _focused;
        private bool _hovered;
        private Coroutine _pulseCoroutine;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (contentTarget != null)
            {
                _initialPos = contentTarget.anchoredPosition;
                _initialized = true;
            }
            SyncInteractableVisuals();
        }

        private void OnEnable()
        {
            _focused = false;
            _hovered = false;
            ResetOffset();
            SyncInteractableVisuals();
        }

        private void OnDisable()
        {
            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }
            ResetOffset();
        }

        public void SetSilhouetteIcon(Image icon)
        {
            silhouetteIcon = icon;
            SyncInteractableVisuals();
        }

        public void SyncInteractableVisuals()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_button == null) return;

            bool active = _button.interactable;
            Color targetColor = !active
                ? disabledTextColor
                : ((_focused || _hovered) ? focusedTextColor : normalTextColor);

            if (labelText != null) labelText.color = targetColor;
            if (silhouetteIcon != null)
            {
                silhouetteIcon.color = !active
                    ? new Color(disabledTextColor.r, disabledTextColor.g, disabledTextColor.b, 0.55f)
                    : ((_focused || _hovered) ? focusedTextColor : new Color(0.788f, 0.620f, 0.298f, 0.90f));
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
            ResetOffset();
            SyncInteractableVisuals();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            SyncInteractableVisuals();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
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
            contentTarget.anchoredPosition = _initialPos + new Vector2(0f, pressedOffsetY);
            yield return new WaitForSecondsRealtime(submitPulseDuration);
            ResetOffset();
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
