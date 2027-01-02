using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MolimoByLulucaGameDev
{
    /// <summary>
    /// Abre e fecha diretamente a janela Inventário durante a gameplay via Input System (UI/InventoryToggle: <Gamepad>/select / botão Center Esquerdo).
    /// - Pressionar View/Select abre o Inventário e pausa a gameplay (Time.timeScale = 0f + IsGameplayPaused = true).
    /// - Pressionar novamente fecha o Inventário e retoma a gameplay normalmente.
    /// - Bloqueado enquanto o Pause Menu estiver aberto.
    /// - Mantém integralmente o prefab visual original UIKit_Inventory.prefab sem alterações estéticas.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIKitInventoryToggle : MonoBehaviour
    {
        [Header("Unity 6.5 Input System")]
        public InputActionAsset inputActions;
        public string actionPath = "UI/InventoryToggle";

        [Header("Prefab do Inventário (Design Original)")]
        public GameObject inventoryPrefab;
        public int overlaySortingOrder = 51;

        [Header("Transição")]
        public bool useInstantTransition = false;

        private InputAction _inventoryToggleAction;
        private bool _ownsActionEnable;
        private GameObject _overlayCanvasGo;
        private GameObject _inventoryInstance;
        private UIKitWindowTransition _inventoryTransition;
        private float _previousTimeScale = 1f;
        private GameObject _preInventorySelected;
        private bool _isOpenAsOverlay;
        private int _lastToggleFrame = -1;

        public bool IsInventoryOverlayOpen => _isOpenAsOverlay;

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
                _inventoryInstance = null;
                _inventoryTransition = null;
            }
        }

        private void Update()
        {
            if (_inventoryToggleAction == null)
            {
                BindInputAction();
            }
            else if (!_inventoryToggleAction.enabled)
            {
                _inventoryToggleAction.Enable();
                _ownsActionEnable = true;
            }

            if (_lastToggleFrame == Time.frameCount) return;

            var gp = Gamepad.current;
            var kb = Keyboard.current;
            bool selectPressed = gp != null && gp.selectButton.wasPressedThisFrame;
            bool iKey = kb != null && kb.iKey.wasPressedThisFrame;
            if (selectPressed || iKey)
            {
                _lastToggleFrame = Time.frameCount;
                ToggleInventory();
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_isOpenAsOverlay)
            {
                ForceResetOverlayState(restoreTimeScale: false);
            }
            UnbindInputAction();
            BindInputAction();
        }

        private void BindInputAction()
        {
            var asset = ResolveInputActionAsset();
            if (asset == null) return;

            _inventoryToggleAction = asset.FindAction(actionPath, throwIfNotFound: false);
            if (_inventoryToggleAction == null) return;

            _inventoryToggleAction.performed -= HandleInventoryTogglePerformed;
            _inventoryToggleAction.performed += HandleInventoryTogglePerformed;
            if (!_inventoryToggleAction.enabled)
            {
                _inventoryToggleAction.Enable();
                _ownsActionEnable = true;
            }
        }

        private void UnbindInputAction()
        {
            if (_inventoryToggleAction != null)
            {
                _inventoryToggleAction.performed -= HandleInventoryTogglePerformed;
                if (_ownsActionEnable)
                {
                    _inventoryToggleAction.Disable();
                    _ownsActionEnable = false;
                }
                _inventoryToggleAction = null;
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

        private void HandleInventoryTogglePerformed(InputAction.CallbackContext ctx)
        {
            if (!ctx.performed) return;
            if (_lastToggleFrame == Time.frameCount) return;
            _lastToggleFrame = Time.frameCount;
            ToggleInventory();
        }

        public void ToggleInventory()
        {
            var session = UIKitSession.Instance;

            // Nunca abre/fecha através do Pause Menu
            if (IsPauseMenuActive(session)) return;

            string activeScene = SceneManager.GetActiveScene().name;

            // Se a cena UIKit_Inventory estiver aberta de forma isolada, View/Select fecha e regressa ao HUD
            if (!_isOpenAsOverlay && session != null && activeScene == session.inventorySceneName)
            {
                UIKitAudioManager.PlaySafe(UIKitSoundId.WindowClose);
                session.LoadSceneIfAvailable(session.hudSceneName);
                return;
            }

            if (_isOpenAsOverlay)
            {
                CloseInventory();
            }
            else if (IsHudScene(activeScene, session))
            {
                OpenInventory();
            }
        }

        public void OpenInventory()
        {
            if (_isOpenAsOverlay) return;

            var session = UIKitSession.Instance;
            if (IsPauseMenuActive(session)) return;
            if (!IsHudScene(SceneManager.GetActiveScene().name, session)) return;
            if (session != null && session.IsExternalModalOpen) return;

            EnsureOverlayInstance();
            if (_inventoryInstance == null)
            {
                if (session != null)
                    session.LoadSceneIfAvailable(session.inventorySceneName);
                return;
            }

            _preInventorySelected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            _previousTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            _isOpenAsOverlay = true;
            if (session != null)
            {
                session.IsInventoryOpen = true;
                session.IsExternalModalOpen = true;
                session.SyncGameplayPauseState();
            }

            _overlayCanvasGo.SetActive(true);
            _inventoryInstance.SetActive(true);
            if (_inventoryTransition != null)
                _inventoryTransition.Open(useInstantTransition);

            FocusDefaultInventoryControl();
            UIKitAudioManager.PlaySafe(UIKitSoundId.WindowOpen);
        }

        public void CloseInventory()
        {
            if (!_isOpenAsOverlay) return;

            UIKitAudioManager.PlaySafe(UIKitSoundId.WindowClose);
            ForceResetOverlayState(restoreTimeScale: true);

            if (EventSystem.current != null && _preInventorySelected != null && _preInventorySelected.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(_preInventorySelected);
            }
            _preInventorySelected = null;
        }

        private void ForceResetOverlayState(bool restoreTimeScale)
        {
            _isOpenAsOverlay = false;

            if (_inventoryTransition != null)
                _inventoryTransition.Close(instant: true);
            else if (_inventoryInstance != null)
                _inventoryInstance.SetActive(false);

            if (_overlayCanvasGo != null)
                _overlayCanvasGo.SetActive(false);

            var session = UIKitSession.Instance;
            bool pauseStillOpen = session != null && (session.IsPauseMenuOpen || session.IsWorldMapOpen);
            if (session != null)
            {
                session.IsInventoryOpen = false;
                session.IsExternalModalOpen = session.IsWorldMapOpen;
                session.SyncGameplayPauseState();
            }

            if (restoreTimeScale && !pauseStillOpen)
            {
                Time.timeScale = _previousTimeScale > 0.01f ? _previousTimeScale : 1f;
            }
        }

        private void EnsureOverlayInstance()
        {
            if (_inventoryInstance != null && _overlayCanvasGo != null) return;
            if (inventoryPrefab == null) return;

            if (_overlayCanvasGo == null)
            {
                _overlayCanvasGo = new GameObject("UIKit_InventoryOverlay_Canvas");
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

            _inventoryInstance = Instantiate(inventoryPrefab, _overlayCanvasGo.transform, false);
            _inventoryInstance.name = "UIKit_Inventory";

            if (UIKitSession.Instance != null && UIKitSession.Instance.catalog != null)
                UIKitFontManager.ApplyCatalogFontsToScene(UIKitSession.Instance.catalog);

            _inventoryTransition = _inventoryInstance.GetComponent<UIKitWindowTransition>();
            if (_inventoryTransition == null)
            {
                var cg = _inventoryInstance.GetComponent<CanvasGroup>();
                if (cg == null) cg = _inventoryInstance.AddComponent<CanvasGroup>();
                _inventoryTransition = _inventoryInstance.AddComponent<UIKitWindowTransition>();
                _inventoryTransition.startOpen = false;
                _inventoryTransition.playAudio = false;
            }

            _overlayCanvasGo.SetActive(false);
        }

        private void FocusDefaultInventoryControl()
        {
            if (_inventoryInstance == null) return;
            var invCtrl = _inventoryInstance.GetComponentInChildren<UIKitInventoryController>(true);
            if (invCtrl != null && invCtrl.slotButtons != null && invCtrl.slotButtons.Count > 0 && invCtrl.slotButtons[0] != null)
            {
                UIKitWindowManager.FocusSelectable(invCtrl.slotButtons[0]);
                return;
            }
            var firstBtn = _inventoryInstance.GetComponentInChildren<Button>(false);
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
