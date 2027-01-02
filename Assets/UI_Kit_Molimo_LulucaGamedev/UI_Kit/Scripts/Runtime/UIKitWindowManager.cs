using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Gestão centralizada da pilha de janelas/modais e foco para Gamepad/Teclado/Rato.
    /// Impede perda de seleção no Unity EventSystem ao alternar janelas ou fechar sub-janelas.
    /// </summary>
    public class UIKitWindowManager : MonoBehaviour
    {
        private sealed class WindowEntry
        {
            public UIKitWindowTransition window;
            public Selectable defaultFocus;
            public GameObject previousSelected;
        }

        private readonly List<WindowEntry> _stack = new List<WindowEntry>();

        public bool HasActiveLayers => _stack.Count > 0;

        public void PushWindow(UIKitWindowTransition window, Selectable defaultFocus = null, bool instant = false)
        {
            if (window == null) return;

            GameObject prev = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            for (int i = 0; i < _stack.Count; i++)
            {
                if (_stack[i].window == window)
                {
                    window.Open(instant);
                    FocusSelectable(defaultFocus);
                    return;
                }
            }

            _stack.Add(new WindowEntry
            {
                window = window,
                defaultFocus = defaultFocus,
                previousSelected = prev
            });

            window.Open(instant);
            FocusSelectable(defaultFocus);
        }

        public bool PopTopWindow(bool instant = false)
        {
            if (_stack.Count == 0) return false;

            int lastIdx = _stack.Count - 1;
            var top = _stack[lastIdx];
            _stack.RemoveAt(lastIdx);

            if (top.window != null)
                top.window.Close(instant);

            RestoreEntryFocus(top);
            return true;
        }

        public void ClearStack(bool instant = false)
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (_stack[i].window != null)
                    _stack[i].window.Close(instant);
            }
            _stack.Clear();
        }

        public static void FocusSelectable(Selectable target)
        {
            if (target == null || !target.gameObject.activeInHierarchy || !target.IsInteractable())
                return;
            if (EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        public static void EnsureSelectionIfGamepad(Selectable fallback)
        {
            if (EventSystem.current == null || Gamepad.current == null || fallback == null) return;
            var cur = EventSystem.current.currentSelectedGameObject;
            if (cur == null || !cur.activeInHierarchy)
                FocusSelectable(fallback);
        }

        private static void RestoreEntryFocus(WindowEntry closedEntry)
        {
            if (EventSystem.current == null) return;
            if (closedEntry.previousSelected != null && closedEntry.previousSelected.activeInHierarchy)
            {
                var sel = closedEntry.previousSelected.GetComponent<Selectable>();
                if (sel == null || sel.IsInteractable())
                {
                    EventSystem.current.SetSelectedGameObject(closedEntry.previousSelected);
                    return;
                }
            }
        }
    }
}
