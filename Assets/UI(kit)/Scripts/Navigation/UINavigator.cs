using UnityEngine;
using UnityEngine.EventSystems;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Navegador centralizado para fluxo entre Scenes e seleção automática de foco no EventSystem.
    /// Garante conformidade com o fluxo MainMenu -> PlayerRegistration -> Cutscene -> GameplayUI.
    /// </summary>
    [DisallowMultipleComponent]
    public class UINavigator : MonoBehaviour
    {
        [Header("Controlo de Foco Inicial")]
        [SerializeField] private GameObject initialSelectedObject;
        [SerializeField] private bool selectOnEnable = true;

        private void OnEnable()
        {
            if (selectOnEnable && initialSelectedObject != null)
            {
                SetFocus(initialSelectedObject);
            }
        }

        /// <summary>
        /// Define o objeto UI ativo no EventSystem atual para navegação exclusiva por Gamepad.
        /// Se o alvo for um contentor raiz, seleciona automaticamente o primeiro Selectable interativo.
        /// </summary>
        public void SetFocus(GameObject target)
        {
            if (target == null) return;
            if (MolimoUIInputController.Instance != null)
            {
                MolimoUIInputController.Instance.SetFocus(target, target);
                return;
            }

            if (EventSystem.current == null) return;
            GameObject resolved = MolimoUIInputController.ResolveFirstSelectable(target);
            if (resolved == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(resolved);
        }

        /// <summary>
        /// Abre o ecrã de registo do jogador (início de New Game).
        /// </summary>
        public void GoToPlayerRegistration()
        {
            GameSessionManager.EnsureExists().OpenPlayerRegistrationAsync();
        }

        /// <summary>
        /// Regressa ao Menu Principal.
        /// </summary>
        public void GoToMainMenu()
        {
            GameSessionManager.EnsureExists().ReturnToMainMenuAsync();
        }

        /// <summary>
        /// Continua a sessão existente através da transição The Veins para Gameplay.
        /// </summary>
        public void ContinueGame()
        {
            GameSessionManager.EnsureExists().ContinueExistingGameAsync();
        }
    }
}
