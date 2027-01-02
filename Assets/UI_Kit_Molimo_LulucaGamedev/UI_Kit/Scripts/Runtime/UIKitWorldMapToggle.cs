using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Abre e fecha diretamente a janela World Map durante a gameplay via Input System (UI/MapToggle: <Gamepad>/dpad/up).
    /// - Pressionar D-Pad ↑ abre o World Map e pausa a gameplay (Time.timeScale = 0f + IsGameplayPaused = true).
    /// - Pressionar D-Pad ↑ novamente fecha o World Map e retoma a gameplay normalmente.
    /// - Bloqueado enquanto o Pause Menu estiver aberto (nunca abre o mapa através do Pause Menu).
    /// - Mantém integralmente o prefab visual original UIKit_WorldMap.prefab sem alterações estéticas.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIKitWorldMapToggle : MonoBehaviour
    {
        [Header("Unity 6.5 Input System")]
        public InputActionAsset inputActions;
        public string actionPath = "UI/MapToggle";

        [Header("Prefab do World Map (Design Original)")]
        public GameObject worldMapPrefab;
        public int overlaySortingOrder = 50;

        [Header("Transição")]
        public bool useInstantTransition = false;

        private InputAction _mapToggleAction;
        private bool _ownsActionEnable;
        private GameObject _overlayCanvasGo;
        private GameObject _mapInstance;
        private UIKitWindowTransition _mapTransition;
        private float _previousTimeScale = 1f;
        private GameObject _preMapSelected;
        private bool _isOpenAsOverlay;
        private int _lastToggleFrame = -1;

        public bool IsWorldMapOverlayOpen => _isOpenAsOverlay;

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            BindInputAction();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnbindInputAction();
        }

        private void OnDestroy()
        {
            UnbindInputAction();
            if (_isOpenAsOverlay)
            {
                ForceResetOverlayState(restoreTimeScale: true);
            }
            if (_overlayCanvasGo != null)
            {
                Destroy(_overlayCanvasGo);
                _overlayCanvasGo = null;
                _mapInstance = null;
                _mapTransition = null;
            }
        }

        private void Update()
        {
            if (_mapToggleAction == null)
            {
                BindInputAction();
            }
            else if (!_mapToggleAction.enabled)
            {
                _mapToggleAction.Enable();
                _ownsActionEnable = true;
            }

            if (_lastToggleFrame == Time.frameCount) return;

            var gp = Gamepad.current;
            var kb = Keyboard.current;
            bool dpadUp = gp != null && gp.dpad.up.wasPressedThisFrame;
            bool mKey = kb != null && kb.mKey.wasPressedThisFrame;
            if (dpadUp || mKey)
            {
                _lastToggleFrame = Time.frameCount;
                ToggleWorldMap();
                return;
            }

            bool cancelPressed = (gp != null && gp.buttonEast.wasPressedThisFrame) || (kb != null && kb.escapeKey.wasPressedThisFrame);
            if (cancelPressed)
            {
                var session = UIKitSession.Instance;
                if (!IsPauseMenuActive(session))
                {
                    if (_isOpenAsOverlay)
                    {
                        _lastToggleFrame = Time.frameCount;
                        CloseWorldMap();
                        return;
                    }
                    string activeScene = SceneManager.GetActiveScene().name;
                    if (session != null && activeScene == session.worldMapSceneName)
                    {
                        _lastToggleFrame = Time.frameCount;
                        UIKitAudioManager.PlaySafe(UIKitSoundId.WindowClose);
                        session.LoadSceneIfAvailable(session.hudSceneName);
                        return;
                    }
                }
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_isOpenAsOverlay)
            {
                ForceResetOverlayState(restoreTimeScale: false);
            }
            // Re-associa caso a nova cena forneça o InputActionAsset via EventSystem
            UnbindInputAction();
            BindInputAction();
        }

        private void BindInputAction()
        {
            var asset = ResolveInputActionAsset();
            if (asset == null) return;

            _mapToggleAction = asset.FindAction(actionPath, throwIfNotFound: false);
            if (_mapToggleAction == null) return;

            _mapToggleAction.performed -= HandleMapTogglePerformed;
            _mapToggleAction.performed += HandleMapTogglePerformed;
            if (!_mapToggleAction.enabled)
            {
                _mapToggleAction.Enable();
                _ownsActionEnable = true;
            }
        }

        private void UnbindInputAction()
        {
            if (_mapToggleAction != null)
            {
                _mapToggleAction.performed -= HandleMapTogglePerformed;
                if (_ownsActionEnable)
                {
                    _mapToggleAction.Disable();
                    _ownsActionEnable = false;
                }
                _mapToggleAction = null;
            }
        }

        private InputActionAsset ResolveInputActionAsset()
        {
            if (inputActions != null) return inputActions;

            var modules = FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None);
            for (int i = 0; i < modules.Length; i++)
            {
                if (modules[i] != null && modules[i].actionsAsset != null)
                    return modules[i].actionsAsset;
            }
            return InputSystem.actions;
        }

        private void HandleMapTogglePerformed(InputAction.CallbackContext ctx)
        {
            if (!ctx.performed) return;
            if (_lastToggleFrame == Time.frameCount) return;
            _lastToggleFrame = Time.frameCount;
            ToggleWorldMap();
        }

        public void ToggleWorldMap()
        {
            var session = UIKitSession.Instance;

            // Nunca abre/fecha através do Pause Menu
            if (IsPauseMenuActive(session)) return;

            string activeScene = SceneManager.GetActiveScene().name;

            // Se a cena UIKit_WorldMap estiver aberta de forma isolada, D-Pad ↑ fecha e regressa ao HUD
            if (!_isOpenAsOverlay && session != null && activeScene == session.worldMapSceneName)
            {
                UIKitAudioManager.PlaySafe(UIKitSoundId.WindowClose);
                session.LoadSceneIfAvailable(session.hudSceneName);
                return;
            }

            if (_isOpenAsOverlay)
            {
                CloseWorldMap();
            }
            else if (IsHudScene(activeScene, session))
            {
                OpenWorldMap();
            }
        }

        public void OpenWorldMap()
        {
            if (_isOpenAsOverlay) return;

            var session = UIKitSession.Instance;
            if (IsPauseMenuActive(session)) return;
            if (!IsHudScene(SceneManager.GetActiveScene().name, session)) return;
            if (session != null && session.IsExternalModalOpen) return;

            EnsureOverlayInstance();
            if (_mapInstance == null)
            {
                // Fallback caso o prefab não esteja associado: abre a cena dedicada do mapa
                if (session != null)
                    session.LoadSceneIfAvailable(session.worldMapSceneName);
                return;
            }

            _preMapSelected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            _previousTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            _isOpenAsOverlay = true;
            if (session != null)
            {
                session.IsWorldMapOpen = true;
                session.IsExternalModalOpen = true;
                session.SyncGameplayPauseState();
            }

            _overlayCanvasGo.SetActive(true);
            _mapInstance.SetActive(true);
            if (_mapTransition != null)
                _mapTransition.Open(useInstantTransition);

            FocusDefaultMapControl();
            UIKitAudioManager.PlaySafe(UIKitSoundId.WindowOpen);
        }

        public void CloseWorldMap()
        {
            if (!_isOpenAsOverlay) return;

            if (UIKitSession.Instance != null)
                UIKitSession.Instance.LastOverlayClosedFrame = Time.frameCount;

            UIKitAudioManager.PlaySafe(UIKitSoundId.WindowClose);
            ForceResetOverlayState(restoreTimeScale: true);

            if (EventSystem.current != null && _preMapSelected != null && _preMapSelected.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(_preMapSelected);
            }
            _preMapSelected = null;
        }

        private void ForceResetOverlayState(bool restoreTimeScale)
        {
            _isOpenAsOverlay = false;

            if (_mapTransition != null)
                _mapTransition.Close(instant: true);
            else if (_mapInstance != null)
                _mapInstance.SetActive(false);

            if (_overlayCanvasGo != null)
                _overlayCanvasGo.SetActive(false);

            var session = UIKitSession.Instance;
            bool pauseStillOpen = session != null && (session.IsPauseMenuOpen || session.IsInventoryOpen);
            if (session != null)
            {
                session.IsWorldMapOpen = false;
                session.IsExternalModalOpen = session.IsInventoryOpen;
                session.SyncGameplayPauseState();
            }

            if (restoreTimeScale && !pauseStillOpen)
            {
                Time.timeScale = _previousTimeScale > 0.01f ? _previousTimeScale : 1f;
            }
        }

        private void EnsureOverlayInstance()
        {
            if (_mapInstance != null && _overlayCanvasGo != null) return;
            if (worldMapPrefab == null) return;

            if (_overlayCanvasGo == null)
            {
                _overlayCanvasGo = new GameObject("UIKit_WorldMapOverlay_Canvas");
                var canvas = _overlayCanvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = overlaySortingOrder;

                var scaler = _overlayCanvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                _overlayCanvasGo.AddComponent<GraphicRaycaster>();
                DontDestroyOnLoad(_overlayCanvasGo);
            }

            _mapInstance = Instantiate(worldMapPrefab, _overlayCanvasGo.transform, false);
            _mapInstance.name = "UIKit_WorldMap";

            if (UIKitSession.Instance != null && UIKitSession.Instance.catalog != null)
                UIKitFontManager.ApplyCatalogFontsToScene(UIKitSession.Instance.catalog);

            _mapTransition = _mapInstance.GetComponent<UIKitWindowTransition>();
            if (_mapTransition == null)
            {
                var cg = _mapInstance.GetComponent<CanvasGroup>();
                if (cg == null) cg = _mapInstance.AddComponent<CanvasGroup>();
                _mapTransition = _mapInstance.AddComponent<UIKitWindowTransition>();
                _mapTransition.startOpen = false;
                _mapTransition.playAudio = false;
            }

            _overlayCanvasGo.SetActive(false);
        }

        private void FocusDefaultMapControl()
        {
            if (_mapInstance == null) return;
            var mapCtrl = _mapInstance.GetComponentInChildren<UIKitWorldMapController>(true);
            if (mapCtrl != null && mapCtrl.nodeButtons != null && mapCtrl.nodeButtons.Count > 0 && mapCtrl.nodeButtons[0] != null)
            {
                UIKitWindowManager.FocusSelectable(mapCtrl.nodeButtons[0]);
                return;
            }
            var firstBtn = _mapInstance.GetComponentInChildren<Button>(false);
            if (firstBtn != null)
                UIKitWindowManager.FocusSelectable(firstBtn);
        }

        private static bool IsPauseMenuActive(UIKitSession session)
        {
            if (session != null && session.IsPauseMenuOpen) return true;
            var pauseCtrl = FindFirstObjectByType<UIKitPauseController>();
            return pauseCtrl != null && pauseCtrl.IsPaused;
        }

        private static bool IsHudScene(string sceneName, UIKitSession session)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            string hud = session != null && !string.IsNullOrEmpty(session.hudSceneName) ? session.hudSceneName : "UIKit_HUD";
            return sceneName == hud || (session != null && session.IsGameplayLoaded);
        }
    }
}
