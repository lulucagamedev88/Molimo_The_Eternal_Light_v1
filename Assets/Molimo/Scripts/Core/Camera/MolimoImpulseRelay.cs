using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;

namespace MolimoByLulucaGameDev
{
    [AddComponentMenu("Molimo/Camera/Molimo Impulse Relay")]
    public class MolimoImpulseRelay : MonoBehaviour
    {
        [Tooltip("Garante que qualquer CinemachineCamera em qualquer cena carregada ouve os impulsos gerados em todas as cenas (Core, Levels, Prologue).")]
        [SerializeField] private bool listenOnAllVcams = true;

        [Tooltip("Desliga o Impulse Listener padrão das vcams, porque o listener global já aplica o sinal (evita shake duplicado).")]
        [SerializeField] private bool muteBuiltinListeners = true;

        private static MolimoImpulseRelay instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<MolimoImpulseRelay>() != null) return;

            var go = new GameObject("Molimo Impulse Relay");
            go.AddComponent<MolimoImpulseRelay>();
        }

        private void Awake()
        {
            if (!Application.isPlaying) return;

            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            Install();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install();

        private void Install()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                foreach (GameObject root in scene.GetRootGameObjects())
                    InstallInHierarchy(root.transform);
            }
        }

        private void InstallInHierarchy(Transform root)
        {
            CinemachineVirtualCameraBase[] vcams = root.GetComponentsInChildren<CinemachineVirtualCameraBase>(true);
            foreach (CinemachineVirtualCameraBase vcam in vcams)
            {
                if (vcam == null) continue;

                if (listenOnAllVcams && vcam.GetComponent<MolimoGlobalImpulseListener>() == null)
                    vcam.gameObject.AddComponent<MolimoGlobalImpulseListener>();

                if (muteBuiltinListeners)
                {
                    CinemachineImpulseListener builtin = vcam.GetComponent<CinemachineImpulseListener>();
                    if (builtin != null && builtin.enabled)
                    {
                        builtin.enabled = false;
                        Debug.Log($"[MolimoImpulseRelay] Impulse Listener padrão desligado em '{vcam.name}' (substituído pelo listener global).", vcam);
                    }
                }
            }
        }
    }
}
