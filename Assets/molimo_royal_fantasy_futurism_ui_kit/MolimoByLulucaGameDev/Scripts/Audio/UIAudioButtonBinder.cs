using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Componente acoplável a qualquer Button ou Selectable uGUI para disparar
    /// automaticamente os efeitos de Hover, Click, Disabled e Selected.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIAudioButtonBinder : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISelectHandler
    {
        [SerializeField] private UISoundId hoverSound = UISoundId.UI_Button_Hover;
        [SerializeField] private UISoundId clickSound = UISoundId.UI_Button_Click;
        [SerializeField] private UISoundId disabledSound = UISoundId.UI_Button_Disabled;
        [SerializeField] private UISoundId selectedSound = UISoundId.UI_Button_Selected;
        [SerializeField] private bool playOnKeyboardSelect = true;

        private Selectable _selectable;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_selectable == null || !_selectable.IsInteractable()) return;
            UIAudioManager.Instance?.Play(hoverSound);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_selectable == null) return;
            if (!_selectable.IsInteractable())
            {
                UIAudioManager.Instance?.Play(disabledSound);
                return;
            }
            UIAudioManager.Instance?.Play(clickSound);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!playOnKeyboardSelect) return;
            if (_selectable == null || !_selectable.IsInteractable()) return;
            UIAudioManager.Instance?.Play(selectedSound);
        }
    }
}
