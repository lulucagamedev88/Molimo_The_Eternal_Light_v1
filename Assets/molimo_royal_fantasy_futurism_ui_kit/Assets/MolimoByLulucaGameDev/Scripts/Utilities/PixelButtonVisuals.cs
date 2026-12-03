using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Aplica resposta tátil em degrau de pixel (deslocamento vertical de 2px) aos botões uGUI.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PixelButtonVisuals : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform contentTarget;
        [SerializeField] private float pressedOffsetY = -4f;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Color normalTextColor = new Color(0.067f, 0.059f, 0.051f, 1f);
        [SerializeField] private Color disabledTextColor = new Color(0.478f, 0.431f, 0.357f, 1f);

        private Button _button;
        private Vector2 _initialPos;
        private bool _initialized;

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
            ResetOffset();
            SyncInteractableVisuals();
        }

        public void SyncInteractableVisuals()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (labelText == null || _button == null) return;

            labelText.color = _button.interactable ? normalTextColor : disabledTextColor;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button == null || !_button.interactable || contentTarget == null) return;
            if (!_initialized)
            {
                _initialPos = contentTarget.anchoredPosition;
                _initialized = true;
            }
            contentTarget.anchoredPosition = _initialPos + new Vector2(0f, pressedOffsetY);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetOffset();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ResetOffset();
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
