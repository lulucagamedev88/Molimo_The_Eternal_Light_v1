using System;
using System.Collections.Generic;
using UnityEngine;

namespace MolimoByLulucaGameDev
{
    public enum MolimoInputState
    {
        MainMenu = 0,
        PlayerRegistration = 1,
        Loading = 2,
        Gameplay = 3,
        Inventory = 4,
        Map = 5,
        Shop = 6,
        Dialogue = 7,
        Pause = 8,
        SaveSlots = 9,
        Settings = 10,
        Cutscene = 11
    }

    public enum MolimoActiveInputMode
    {
        Gamepad = 0,
        Keyboard = 1,
        Mouse = 2
    }

    /// <summary>
    /// Gestor de estados de entrada baseado em máquina de estados finita.
    /// Garante que apenas um Action Map esteja ativo em cada momento e previne
    /// disparos duplicados na mesma frame durante transições entre menus e gameplay.
    /// </summary>
    public class MolimoInputStateManager : MonoBehaviour
    {
        public const string MapGameplay = "Gameplay";
        public const string MapUI = "UI";
        public const string MapDialogue = "Dialogue";
        public const string MapPlayerRegistration = "PlayerRegistration";

        [Header("Estado Inicial")]
        [SerializeField] private MolimoInputState initialState = MolimoInputState.MainMenu;

        private MolimoInputState _currentState;
        private MolimoInputState _previousState;
        private readonly Stack<MolimoInputState> _stateHistory = new Stack<MolimoInputState>();
        private int _transitionGuardFrame = -1;

        public MolimoInputState CurrentState => _currentState;
        public MolimoInputState PreviousState => _previousState;
        public bool IsTransitionGuarded => Time.frameCount <= _transitionGuardFrame;

        public event Action<MolimoInputState, MolimoInputState> OnInputStateChanged;

        private void Awake()
        {
            _currentState = initialState;
            _previousState = initialState;
        }

        public static string ResolveActionMapForState(MolimoInputState state)
        {
            return state switch
            {
                MolimoInputState.Gameplay => MapGameplay,
                MolimoInputState.Dialogue => MapDialogue,
                MolimoInputState.PlayerRegistration => MapPlayerRegistration,
                MolimoInputState.Loading => null,
                _ => MapUI
            };
        }

        public static bool IsGameplayState(MolimoInputState state)
        {
            return state == MolimoInputState.Gameplay;
        }

        public static bool IsUIState(MolimoInputState state)
        {
            return state == MolimoInputState.MainMenu ||
                   state == MolimoInputState.SaveSlots ||
                   state == MolimoInputState.Settings ||
                   state == MolimoInputState.Inventory ||
                   state == MolimoInputState.Map ||
                   state == MolimoInputState.Shop ||
                   state == MolimoInputState.Pause ||
                   state == MolimoInputState.Cutscene;
        }

        public void SetState(MolimoInputState nextState, bool guardThisFrame = true)
        {
            if (_currentState == nextState) return;

            _previousState = _currentState;
            _currentState = nextState;

            if (guardThisFrame)
            {
                _transitionGuardFrame = Time.frameCount;
            }

            OnInputStateChanged?.Invoke(_previousState, _currentState);
        }

        public void PushState(MolimoInputState nextState)
        {
            if (_currentState == nextState) return;
            _stateHistory.Push(_currentState);
            SetState(nextState);
        }

        public void PopState(MolimoInputState fallbackState = MolimoInputState.Gameplay)
        {
            MolimoInputState target = _stateHistory.Count > 0 ? _stateHistory.Pop() : fallbackState;
            SetState(target);
        }

        public void ClearHistory()
        {
            _stateHistory.Clear();
        }
    }
}
