using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Aplica resposta tátil em degrau de pixel aos botões uGUI via submissão por Gamepad.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PixelButtonVisuals : MonoBehaviour, ISubmitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private RectTransform contentTarget;
        [SerializeField] private float pressedOffsetY = -4f;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Color normalTextColor = new Color(0.067f, 0.059f, 0.051f, 1f);
        [SerializeField] private Color disabledTextColor = new Color(0.478f, 0.431f, 0.357f, 1f);
        [SerializeField] private float submitPulseDuration = 0.09f;

        private Button _button;
        private Vector2 _initialPos;
        private bool _initialized;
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

        public void SyncInteractableVisuals()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (labelText == null || _button == null) return;

            labelText.color = _button.interactable ? normalTextColor : disabledTextColor;
        }

        public void OnSelect(BaseEventData eventData)
        {
            SyncInteractableVisuals();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            ResetOffset();
        }

        public void OnSubmit(BaseEventData eventData)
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
