using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Componente acoplável a qualquer Button ou Selectable uGUI para disparar
    /// UI_Select em foco/hover (Gamepad, Keyboard e Mouse) e UI_Enter / UI_Exit em ativação,
    /// sem duplicar som quando submit e click acontecem na mesma ação.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIAudioButtonBinder : MonoBehaviour, ISelectHandler, IPointerEnterHandler, ISubmitHandler, IPointerClickHandler
    {
        [SerializeField] private UISoundId selectSound = UISoundId.UI_Select;
        [SerializeField] private UISoundId actionSound = UISoundId.UI_Enter;
        [SerializeField] private bool playOnSelect = true;
        [SerializeField] private bool playOnPointerHover = true;

        private Selectable _selectable;
        private int _lastActionFrame = -1;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        public void ConfigureActionSound(UISoundId id)
        {
            actionSound = id;
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!playOnSelect || _selectable == null || !_selectable.IsInteractable()) return;
            UIAudioManager.Instance?.Play(selectSound);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!playOnPointerHover || _selectable == null || !_selectable.IsInteractable()) return;
            UIAudioManager.Instance?.Play(selectSound);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            TriggerActionSound();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                TriggerActionSound();
            }
        }

        private void TriggerActionSound()
        {
            if (Time.frameCount == _lastActionFrame) return;
            if (_selectable == null || !_selectable.IsInteractable()) return;
            _lastActionFrame = Time.frameCount;
            UIAudioManager.Instance?.Play(actionSound);
        }
    }
}
