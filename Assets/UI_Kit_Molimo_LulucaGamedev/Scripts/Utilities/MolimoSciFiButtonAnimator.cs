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
    /// Controlador Sci-Fi para botões com recorte retangular assimétrico oficial
    /// (superior esquerdo e inferior direito cortados a 9px; restantes retos):
    /// - Varrimento luminoso diagonal (-115% -> +115%, 420ms ease-out cúbico).
    /// - Textura sutil de scanline.
    /// - Barra vertical de lock à esquerda com retração suave ao deselecionar.
    /// - Deslocamento horizontal sutil do texto (+6px) e chevron indicador.
    /// Compatível com Gamepad, Teclado e Rato sem conflitos.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class MolimoSciFiButtonAnimator : MonoBehaviour,
        ISubmitHandler,
        ISelectHandler,
        IDeselectHandler,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler
    {
        [Header("Referências Sci-Fi")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image sweepLayer;
        [SerializeField] private Image scanlineLayer;
        [SerializeField] private RectTransform leftLockRail;
        [SerializeField] private RectTransform labelTarget;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private Image chevronIcon;

        [Header("Sprites (Recorte TL + BR 9px)")]
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite hoverSprite;
        [SerializeField] private Sprite selectedSprite;
        [SerializeField] private Sprite pressedSprite;
        [SerializeField] private Sprite disabledSprite;

        [Header("Cores")]
        [SerializeField] private Color normalTextColor = new Color(0.898f, 0.843f, 0.737f, 1f);
        [SerializeField] private Color activeTextColor = new Color(0.067f, 0.055f, 0.043f, 1f);
        [SerializeField] private Color disabledTextColor = new Color(0.353f, 0.298f, 0.239f, 1f);
        [SerializeField] private float labelNudgeX = 6f;
        [SerializeField] private float transitionDuration = 0.20f;
        [SerializeField] private float sweepDuration = 0.42f;
        [SerializeField] private float sweepTravel = 260f;

        private Button _button;
        private Vector2 _labelInitialPos;
        private bool _focused;
        private bool _hovered;
        private bool _pressed;
        private bool _initialized;
        private bool _lastInteractable = true;
        private Coroutine _stateRoutine;
        private Coroutine _sweepRoutine;

        public MolimoButtonVisualState CurrentVisualState { get; private set; } = MolimoButtonVisualState.Normal;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (backgroundImage == null && _button != null) backgroundImage = _button.targetGraphic as Image;
            if (backgroundImage != null && normalSprite != null) backgroundImage.type = Image.Type.Sliced;
            if (labelText == null) labelText = GetComponentInChildren<TMP_Text>(true);
            if (labelTarget == null && labelText != null) labelTarget = labelText.rectTransform;
            if (labelTarget != null)
            {
                _labelInitialPos = labelTarget.anchoredPosition;
                _initialized = true;
            }
            _lastInteractable = _button == null || _button.interactable;
            ApplyStateImmediate(GetTargetState());
        }

        private void OnEnable()
        {
            _focused = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            _hovered = false;
            _pressed = false;
            _lastInteractable = _button == null || _button.interactable;
            ApplyStateImmediate(GetTargetState());
        }

        private void LateUpdate()
        {
            if (_button == null) return;
            if (_button.interactable != _lastInteractable)
            {
                _lastInteractable = _button.interactable;
                if (!_lastInteractable)
                {
                    _focused = false;
                    _hovered = false;
                    _pressed = false;
                }
                SyncInteractableVisuals();
            }
        }

        public void SyncInteractableVisuals()
        {
            MolimoButtonVisualState next = GetTargetState();
            bool becameActive = IsActiveState(next) && !IsActiveState(CurrentVisualState);
            CurrentVisualState = next;

            ApplySpriteAndText(next);

            if (!gameObject.activeInHierarchy)
            {
                ApplyStateImmediate(next);
                return;
            }

            if (_stateRoutine != null) StopCoroutine(_stateRoutine);
            _stateRoutine = StartCoroutine(AnimateState(IsActiveState(next)));

            if (becameActive && sweepLayer != null)
            {
                if (_sweepRoutine != null) StopCoroutine(_sweepRoutine);
                _sweepRoutine = StartCoroutine(AnimateSweep());
            }
        }

        public void OnSelect(BaseEventData eventData) { _focused = true; SyncInteractableVisuals(); }
        public void OnDeselect(BaseEventData eventData) { _focused = false; _pressed = false; SyncInteractableVisuals(); }
        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            if (_button != null && _button.interactable) MolimoUIInputController.Instance?.NotifyPointerHover(gameObject);
            SyncInteractableVisuals();
        }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; _pressed = false; SyncInteractableVisuals(); }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || _button == null || !_button.interactable) return;
            _pressed = true;
            SyncInteractableVisuals();
        }
        public void OnPointerUp(PointerEventData eventData) { if (_pressed) { _pressed = false; SyncInteractableVisuals(); } }
        public void OnSubmit(BaseEventData eventData) { if (sweepLayer != null && gameObject.activeInHierarchy) StartCoroutine(AnimateSweep()); }
        public void OnPointerClick(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left && sweepLayer != null && gameObject.activeInHierarchy) StartCoroutine(AnimateSweep()); }

        private MolimoButtonVisualState GetTargetState()
        {
            if (_button != null && !_button.interactable) return MolimoButtonVisualState.Disabled;
            if (_pressed) return MolimoButtonVisualState.Pressed;
            if (_focused) return MolimoButtonVisualState.Selected;
            if (_hovered) return MolimoButtonVisualState.Hover;
            return MolimoButtonVisualState.Normal;
        }

        private static bool IsActiveState(MolimoButtonVisualState s) =>
            s == MolimoButtonVisualState.Hover || s == MolimoButtonVisualState.Selected || s == MolimoButtonVisualState.Pressed;

        private void ApplySpriteAndText(MolimoButtonVisualState state)
        {
            if (backgroundImage != null)
            {
                Sprite target = state switch
                {
                    MolimoButtonVisualState.Disabled => disabledSprite != null ? disabledSprite : normalSprite,
                    MolimoButtonVisualState.Pressed => pressedSprite != null ? pressedSprite : selectedSprite,
                    MolimoButtonVisualState.Selected => selectedSprite != null ? selectedSprite : hoverSprite,
                    MolimoButtonVisualState.Hover => hoverSprite != null ? hoverSprite : selectedSprite,
                    _ => normalSprite
                };
                if (target != null) backgroundImage.sprite = target;
            }
            if (labelText != null)
            {
                labelText.color = state switch
                {
                    MolimoButtonVisualState.Disabled => disabledTextColor,
                    MolimoButtonVisualState.Selected => activeTextColor,
                    MolimoButtonVisualState.Pressed => activeTextColor,
                    MolimoButtonVisualState.Hover => activeTextColor,
                    _ => normalTextColor
                };
            }
        }

        private void ApplyStateImmediate(MolimoButtonVisualState state)
        {
            CurrentVisualState = state;
            ApplySpriteAndText(state);
            float active01 = IsActiveState(state) ? 1f : 0f;
            if (leftLockRail != null) leftLockRail.localScale = new Vector3(1f, active01, 1f);
            if (scanlineLayer != null)
            {
                Color c = scanlineLayer.color; c.a = active01; scanlineLayer.color = c;
            }
            if (chevronIcon != null)
            {
                Color c = chevronIcon.color; c.a = active01 * 0.92f; chevronIcon.color = c;
            }
            if (_initialized && labelTarget != null)
            {
                labelTarget.anchoredPosition = _labelInitialPos + new Vector2(labelNudgeX * active01, 0f);
            }
            if (sweepLayer != null)
            {
                Color c = sweepLayer.color; c.a = 0f; sweepLayer.color = c;
                sweepLayer.rectTransform.anchoredPosition = new Vector2(-sweepTravel, 0f);
            }
        }

        private IEnumerator AnimateState(bool active)
        {
            float target = active ? 1f : 0f;
            float startRail = leftLockRail != null ? leftLockRail.localScale.y : target;
            float startScan = scanlineLayer != null ? scanlineLayer.color.a : target;
            float startX = _initialized && labelTarget != null ? labelTarget.anchoredPosition.x : 0f;
            float endX = _labelInitialPos.x + (active ? labelNudgeX : 0f);

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, transitionDuration));
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                if (leftLockRail != null) leftLockRail.localScale = new Vector3(1f, Mathf.Lerp(startRail, target, eased), 1f);
                if (scanlineLayer != null)
                {
                    Color c = scanlineLayer.color; c.a = Mathf.Lerp(startScan, target, eased); scanlineLayer.color = c;
                }
                if (chevronIcon != null)
                {
                    Color c = chevronIcon.color; c.a = Mathf.Lerp(startScan, target, eased) * 0.92f; chevronIcon.color = c;
                }
                if (_initialized && labelTarget != null)
                {
                    labelTarget.anchoredPosition = new Vector2(Mathf.Lerp(startX, endX, eased), _labelInitialPos.y);
                }
                yield return null;
            }
            ApplyStateImmediate(CurrentVisualState);
            _stateRoutine = null;
        }

        private IEnumerator AnimateSweep()
        {
            RectTransform rt = sweepLayer.rectTransform;
            float elapsed = 0f;
            while (elapsed < sweepDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, sweepDuration));
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                rt.anchoredPosition = new Vector2(Mathf.Lerp(-sweepTravel, sweepTravel, eased), 0f);
                Color c = sweepLayer.color;
                c.a = t < 0.25f ? Mathf.Lerp(0f, 0.92f, t / 0.25f) : Mathf.Lerp(0.92f, 0f, (t - 0.25f) / 0.75f);
                sweepLayer.color = c;
                yield return null;
            }
            Color end = sweepLayer.color; end.a = 0f; sweepLayer.color = end;
            _sweepRoutine = null;
        }
    }
}
