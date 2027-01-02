using UnityEngine;

namespace MolimoByLulucaGameDev
{
    public sealed class UIKitGameplayOverlayBootstrap : MonoBehaviour
    {
        [SerializeField] private GameObject pauseMenuPrefab;
        [SerializeField] private RectTransform overlayParent;

        private void Awake()
        {
            EnsurePauseMenu();
        }

        private void EnsurePauseMenu()
        {
            if (pauseMenuPrefab == null) return;
            if (FindAnyObjectByType<UIKitPauseController>(FindObjectsInactive.Include) != null) return;

            Transform parent = overlayParent != null ? overlayParent : transform;
            GameObject instance = Instantiate(pauseMenuPrefab, parent, false);
            instance.name = "UIKit_PauseMenu";
            instance.SetActive(true);

            RectTransform rect = instance.GetComponent<RectTransform>();
            if (rect != null) rect.SetAsLastSibling();
        }
    }
}
