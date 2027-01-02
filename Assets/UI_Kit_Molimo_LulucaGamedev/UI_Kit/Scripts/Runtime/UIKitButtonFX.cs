using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Micro-animações de botão (hover, press, focus, active/selected, scale lerp) + Sound Kit integrado.
    /// Zero dirtying ocioso: para de escrever cores/escala assim que converge.
    /// Espelha exatamente a inversão Champanhe (#DFCFA6 / #0D0B09) e Rubi (#8C2D2D) do GameView.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIKitButtonFX : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [Header("Referências Visuais (Opcional)")]
        public Graphic targetBackground;
        public Graphic targetBorder;
        public Graphic targetLabel;
        public Graphic[] extraLabels;

        [Header("Cores Normais")]
        public Color normalBg = new Color(0.078f, 0.067f, 0.055f, 0.96f);
        public Color hoverBg = new Color(0.875f, 0.812f, 0.651f, 1.0f);   // #DFCFA6
        public Color pressedBg = new Color(0.925f, 0.871f, 0.725f, 1.0f);
        public Color normalBorder = new Color(0.784f, 0.635f, 0.353f, 0.68f);
        public Color hoverBorder = new Color(0.937f, 0.890f, 0.784f, 1.0f); // #EFE3C8
        public Color normalLabel = new Color(0.937f, 0.890f, 0.784f, 1.0f); // #EFE3C8
        public Color hoverLabel = new Color(0.051f, 0.043f, 0.035f, 1.0f);  // #0D0B09

        [Header("Estado Persistente (Aba / Slot Selecionado)")]
        public bool isSelectedState;
        public Color activeBg = new Color(0.875f, 0.812f, 0.651f, 1.0f);
        public Color activeBorder = new Color(0.937f, 0.890f, 0.784f, 1.0f);
        public Color activeLabel = new Color(0.051f, 0.043f, 0.035f, 1.0f);

        [Header("Animação")]
        public bool animateScale = true;
        public float hoverScale = 1.02f;
        public float pressedScale = 0.975f;
        public float animSpeed = 16f;

        [Header("Sound Kit")]
        public bool playSounds = true;
        public UIKitSoundId hoverSound = UIKitSoundId.Hover;
        public UIKitSoundId clickSound = UIKitSoundId.Click;

        private Button _button;
        private bool _hovered;
        private bool _focused;
        private bool _pressed;
        private bool _dirty = true;
        private Vector3 _baseScale = Vector3.one;
        private bool _baseScaleCaptured;

        private void Awake()
        {
            _button = GetComponent<Button>();
            CaptureBaseScale();
            if (_button != null)
                _button.onClick.AddListener(HandleClickSound);
        }

        private void OnEnable()
        {
            CaptureBaseScale();
            _hovered = false;
            _focused = false;
            _pressed = false;
            ApplyInstant();
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(HandleClickSound);
        }

        private void CaptureBaseScale()
        {
            if (!_baseScaleCaptured)
            {
                _baseScale = transform.localScale;
                _baseScaleCaptured = true;
            }
        }

        private void Update()
        {
            if (!_dirty && (_button == null || _button.IsInteractable() == _lastInteractable))
                return;

            bool interactable = _button == null || _button.IsInteractable();
            _lastInteractable = interactable;

            GetTargetState(interactable, out Color bg, out Color bd, out Color lb, out float sc);

            float t = 1f - Mathf.Exp(-animSpeed * Time.unscaledDeltaTime);
            bool stillMoving = false;

            if (targetBackground != null)
            {
                Color next = Color.Lerp(targetBackground.color, bg, t);
                if (ColorDiff(next, bg) > 0.002f) stillMoving = true;
                else next = bg;
                targetBackground.color = next;
            }
            if (targetBorder != null)
            {
                Color next = Color.Lerp(targetBorder.color, bd, t);
                if (ColorDiff(next, bd) > 0.002f) stillMoving = true;
                else next = bd;
                targetBorder.color = next;
            }
            if (targetLabel != null)
            {
                Color next = Color.Lerp(targetLabel.color, lb, t);
                if (ColorDiff(next, lb) > 0.002f) stillMoving = true;
                else next = lb;
                targetLabel.color = next;
            }
            if (extraLabels != null)
            {
                for (int i = 0; i < extraLabels.Length; i++)
                {
                    var el = extraLabels[i];
                    if (el == null) continue;
                    Color next = Color.Lerp(el.color, lb, t);
                    if (ColorDiff(next, lb) > 0.002f) stillMoving = true;
                    else next = lb;
                    el.color = next;
                }
            }
            if (animateScale)
            {
                Vector3 goal = _baseScale * sc;
                Vector3 next = Vector3.Lerp(transform.localScale, goal, t);
                if ((next - goal).sqrMagnitude > 0.000004f) stillMoving = true;
                else next = goal;
                transform.localScale = next;
            }

            _dirty = stillMoving;
        }

        private bool _lastInteractable = true;

        private void GetTargetState(bool interactable, out Color bg, out Color bd, out Color lb, out float sc)
        {
            bg = normalBg;
            bd = normalBorder;
            lb = normalLabel;
            sc = 1f;

            if (!interactable)
            {
                bg.a *= 0.42f;
                bd.a *= 0.35f;
                lb.a *= 0.45f;
            }
            else if (_pressed)
            {
                bg = pressedBg;
                bd = hoverBorder;
                lb = hoverLabel;
                sc = pressedScale;
            }
            else if (_hovered || _focused)
            {
                bg = hoverBg;
                bd = hoverBorder;
                lb = hoverLabel;
                sc = hoverScale;
            }
            else if (isSelectedState)
            {
                bg = activeBg;
                bd = activeBorder;
                lb = activeLabel;
            }
        }

        private static float ColorDiff(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a);
        }

        private void ApplyInstant()
        {
            bool interactable = _button == null || _button.IsInteractable();
            _lastInteractable = interactable;
            GetTargetState(interactable, out Color bg, out Color bd, out Color lb, out float sc);

            if (targetBackground != null) targetBackground.color = bg;
            if (targetBorder != null) targetBorder.color = bd;
            if (targetLabel != null) targetLabel.color = lb;
            if (extraLabels != null)
            {
                for (int i = 0; i < extraLabels.Length; i++)
                {
                    if (extraLabels[i] != null) extraLabels[i].color = lb;
                }
            }
            if (animateScale) transform.localScale = _baseScale * sc;
            _dirty = false;
        }

        public void ApplyImmediate() => ApplyInstant();

        private void HandleClickSound()
        {
            if (!playSounds) return;
            UIKitAudioManager.PlaySafe(clickSound);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _dirty = true;
            if (playSounds && (_button == null || _button.IsInteractable()))
                UIKitAudioManager.PlaySafe(hoverSound);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            _dirty = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.IsInteractable())
            {
                if (playSounds) UIKitAudioManager.PlaySafe(UIKitSoundId.Disabled);
                return;
            }
            _pressed = true;
            _dirty = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            _dirty = true;
        }

        public void OnSelect(BaseEventData eventData)
        {
            _focused = true;
            _dirty = true;
            if (playSounds && (_button == null || _button.IsInteractable()))
                UIKitAudioManager.PlaySafe(UIKitSoundId.Select);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _focused = false;
            _pressed = false;
            _dirty = true;
        }

        public void SetSelected(bool selected)
        {
            if (isSelectedState == selected) return;
            isSelectedState = selected;
            _dirty = true;
        }

        public void SetActiveColors(Color bg, Color border, Color label)
        {
            activeBg = bg;
            activeBorder = border;
            activeLabel = label;
            _dirty = true;
        }

        public void SetNormalBorder(Color border)
        {
            normalBorder = border;
            _dirty = true;
        }

        public void SetColors(Color bgNormal, Color bgHover, Color borderNormal, Color borderHover, Color textNormal, Color textHover)
        {
            normalBg = bgNormal;
            hoverBg = bgHover;
            pressedBg = Color.Lerp(bgHover, UIKitPalette.Gold, 0.16f);
            normalBorder = borderNormal;
            hoverBorder = borderHover;
            normalLabel = textNormal;
            hoverLabel = textHover;
            ApplyInstant();
        }
    }
}
