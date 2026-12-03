using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Componente acoplável a qualquer Button ou Selectable uGUI para disparar
    /// os efeitos de Selected e Submit/Disabled via navegação por Gamepad.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIAudioButtonBinder : MonoBehaviour, ISelectHandler, ISubmitHandler
    {
        [SerializeField] private UISoundId clickSound = UISoundId.UI_Button_Click;
        [SerializeField] private UISoundId disabledSound = UISoundId.UI_Button_Disabled;
        [SerializeField] private UISoundId selectedSound = UISoundId.UI_Button_Selected;
        [SerializeField] private bool playOnGamepadSelect = true;

        private Selectable _selectable;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!playOnGamepadSelect) return;
            if (_selectable == null || !_selectable.IsInteractable()) return;
            UIAudioManager.Instance?.Play(selectedSound);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (_selectable == null) return;
            if (!_selectable.IsInteractable())
            {
                UIAudioManager.Instance?.Play(disabledSound);
                return;
            }
            UIAudioManager.Instance?.Play(clickSound);
        }
    }
}
